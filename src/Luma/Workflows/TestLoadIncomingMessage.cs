namespace Luma.Workflows;

using Activities;
using Apex.TypedIds;
using Common;
using Elsa.Workflows;
using Elsa.Workflows.Activities;
using Elsa.Workflows.Memory;
using Elsa.Workflows.Models;
using Entities;

public class TestLoadIncomingMessage(TypeId<Message> messageId) :
    WorkflowBase
{
    protected override void Build(IWorkflowBuilder builder)
    {
        var incomingMessage = new Variable<IncomingMessage>();
        var recipient = new Variable<ResolvedRecipient>();
        
        var loadMessage = new LoadIncomingMessage
        {
            MessageId = new Input<TypeId<Message>>(messageId),
            Result = new Output<IncomingMessage>(incomingMessage),
        };
        
        var resolveRecipient = new ResolveRecipient
        {
            ParticipantId = new Input<TypeId<Participant>>(context => 
                incomingMessage.Get(context)?.RecipientId
                ?? throw new InvalidOperationException(
                    "Load the message first.")),
            Result = new Output<ResolvedRecipient>(recipient),
        };
        
        builder.Root = new Sequence
        {
            Variables =
            {
                incomingMessage,
                recipient,
            },
            Activities =
            {
                new WriteLine("=== Loading message ==="),
                loadMessage,
                new WriteLine(context =>
                    $"SUBJECT  : {incomingMessage.Get(context)?.Subject}"),
                new WriteLine(context =>
                    $"BODY     : {incomingMessage.Get(context)?.Body}"),
                resolveRecipient,
                new WriteLine(context =>
                    $"REPLY AS : {recipient.Get(context)?.Name}"),
                new WriteLine(context =>
                    $"MODEL    : {recipient.Get(context)?.Model}"),
                new WriteLine("=== Finished ==="),
            },
        };
    }
}
