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
using Microsoft.Extensions.AI;

public class ReplyToMessage : WorkflowBase
{
    public const string IncomingMessageId = nameof(IncomingMessageId);
    // public const string RecipientPreview = nameof(RecipientPreview);
    // public const string HistoryPreview = nameof(HistoryPreview);
    public const string ReplyMessageId = nameof(ReplyMessageId);
    // public const string PromptPreview = nameof(PromptPreview);
    // public const string ReplyPreview = nameof(ReplyPreview);

    protected override void Build(IWorkflowBuilder builder)
    {
        builder.WithInput<TypeId<Message>>(ReplyToMessage.IncomingMessageId);
        builder.WithOutput<bool>(ClaimMessage.Claimed);
        builder.WithOutput<TypeId<Message>>(ReplyToMessage.ReplyMessageId);

        var incomingMessage = new Variable<IncomingMessage>();
        var recipient = new Variable<ResolvedRecipient>();
        var history = new Variable<HistoryEntry[]>();
        var prompt = new Variable<ChatMessage[]>();
        var reply = new Variable<GeneratedReply>();
        var savedId = new Variable<TypeId<Message>>();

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

        var claimMessage = new ClaimMessage
        {
            Incoming = new Input<IncomingMessage>(context =>
            {
                var value = incomingMessage.Get(context)
                            ?? throw new InvalidOperationException(
                                "Load the message first.");

                return value;
            }),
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

        var buildPrompt = new BuildPrompt
        {
            Incoming = new Input<IncomingMessage>(context =>
            {
                var value = incomingMessage.Get(context)
                            ?? throw new InvalidOperationException(
                                "Load the message first.");

                return value;
            }),
            Recipient = new Input<ResolvedRecipient>(context =>
            {
                var value = recipient.Get(context)
                            ?? throw new InvalidOperationException(
                                "Resolve the recipient first.");

                return value;
            }),
            History = new Input<HistoryEntry[]>(context =>
            {
                var value = history.Get(context)
                            ?? throw new InvalidOperationException(
                                "Load the history first.");

                return value;
            }),
            Result = new Output<ChatMessage[]>(prompt),
        };

        var generateReply = new GenerateReply
        {
            Prompt = new Input<ChatMessage[]>(context =>
            {
                var value =
                    prompt.Get(context)
                    ?? throw new InvalidOperationException(
                        "Build the prompt first.");

                return value;
            }),
            Model = new Input<string>(context =>
            {
                var value = recipient.Get(context)?.Model
                            ?? throw new InvalidOperationException(
                                "Resolve the recipient first.");

                return value;
            }),
            Result = new Output<GeneratedReply>(reply),
        };

        var saveReply = new SaveReply
        {
            MessageId = new Input<TypeId<Message>>(context =>
            {
                var value =
                    incomingMessage.Get(context)?.Id
                    ?? throw new InvalidOperationException(
                        "Resolve the incoming message first.");

                return value;
            }),
            Text = new Input<string>(context =>
            {
                var value =
                    reply.Get(context)?.Text
                    ?? throw new InvalidOperationException(
                        "Generate the reply first.");

                return value;
            }),
            Result = new Output<TypeId<Message>>(savedId),
        };

        var publishReplyId = new Inline(context =>
        {
            context.WorkflowExecutionContext.Output[ReplyToMessage.ReplyMessageId] = 
                savedId.Get(context.ExpressionExecutionContext);
        });

        builder.Root = new Sequence
        {
            Variables =
            {
                incomingMessage,
                recipient,
                history,
                prompt,
                reply,
                savedId,
            },
            Activities =
            {
                loadMessage,
                resolveRecipient,
                claimMessage,
                loadHistory,
                buildPrompt,
                generateReply,
                saveReply,
                publishReplyId,
            },
        };
    }
}