namespace Luma.Workflows;

using Activities;
using Apex.TypedIds;
using Common;
using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Activities;
using Elsa.Workflows.Memory;
using Elsa.Workflows.Models;
using Entities;

public class ReplyToMessage : WorkflowBase
{
    public const string IncomingMessageId = nameof(IncomingMessageId);
    public const string RecipientPreview = nameof(RecipientPreview);
    public const string HistoryPreview = nameof(HistoryPreview);
    public const string ReplyMessageId = nameof(ReplyMessageId);
    
    protected override void Build(IWorkflowBuilder builder)
    {
        builder.WithInput<TypeId<Message>>(ReplyToMessage.IncomingMessageId);
        builder.WithOutput<ResolvedRecipient>(ReplyToMessage.RecipientPreview);
        builder.WithOutput<TypeId<Message>>(ReplyToMessage.ReplyMessageId);
        builder.WithOutput<HistoryEntry[]>(ReplyToMessage.HistoryPreview);
        
        var incomingMessage = new Variable<IncomingMessage>();
        var recipient = new Variable<ResolvedRecipient>();
        var history = new Variable<HistoryEntry[]>();

        var loadMessage = new LoadIncomingMessage
        {
            MessageId = new Input<TypeId<Message>>(context =>
            {
                var inputs = context.GetWorkflowExecutionContext().Input;
                if (!inputs.TryGetValue(IncomingMessageId, out var value)
                    || value is not TypeId<Message> id)
                {
                    throw new InvalidOperationException(
                        "Supply IncomingMessageId as a TypeId<Message>.");
                }

                return id;
            }),
            Result = new Output<IncomingMessage>(incomingMessage),
        };

        var resolveRecipient = new ResolveRecipient
        {
            ParticipantId = new Input<TypeId<Participant>>(context =>
            {
                var id =
                    incomingMessage.Get(context)?.RecipientId
                    ?? throw new InvalidOperationException(
                        "Load the message first.");

                return id;
            }),
            Result = new Output<ResolvedRecipient>(recipient),
        };

        var loadHistory = new LoadConversationHistory
        {
            Incoming = new Input<IncomingMessage>(context =>
            {
                var message = incomingMessage.Get(context)
                    ?? throw new InvalidOperationException(
                        "Load the message first.");

                return message;
            }),
            Result = new Output<HistoryEntry[]>(history),
        };

        var publishPreview = new Inline(context =>
        {
            var expression = context.ExpressionExecutionContext;
            var preview = recipient.Get(expression)
                ?? throw new InvalidOperationException(
                    "Resolve the recipient first.");
            var entries = history.Get(expression)
                ?? throw new InvalidOperationException(
                    "Load the history first.");
            
            var output = context.WorkflowExecutionContext.Output;
            output[ReplyToMessage.RecipientPreview] = preview;
            output[ReplyToMessage.HistoryPreview] = entries;
        });

        builder.Root = new Sequence
        {
            Variables =
            {
                incomingMessage, 
                recipient,
                history,
            },
            Activities =
            {
                loadMessage,
                resolveRecipient,
                loadHistory,
                publishPreview, 
            },
        };
    }
}