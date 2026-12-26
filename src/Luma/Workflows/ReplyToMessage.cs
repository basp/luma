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
    public const string ReplyMessageId = nameof(ReplyMessageId);

    protected override void Build(IWorkflowBuilder builder)
    {
        builder.WithInput<TypeId<Message>>(ReplyToMessage.IncomingMessageId);
        builder.WithOutput<ResolvedRecipient>(ReplyToMessage.RecipientPreview);
        builder.WithOutput<TypeId<Message>>(ReplyToMessage.ReplyMessageId);

        var incomingMessage = new Variable<IncomingMessage>();
        var recipient = new Variable<ResolvedRecipient>();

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

        var publishPreview = new Inline(context =>
        {
            var preview = 
                recipient.Get(context.ExpressionExecutionContext)
                ?? throw new InvalidOperationException(
                    "Resolve the recipient first.");

            context.WorkflowExecutionContext.Output[ReplyToMessage.RecipientPreview] = preview;
        });

        builder.Root = new Sequence
        {
            Variables =
            {
                incomingMessage, 
                recipient,
            },
            Activities =
            {
                loadMessage,
                resolveRecipient, 
                publishPreview, 
            },
        };
    }
}