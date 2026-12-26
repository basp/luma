namespace Luma.Activities;

using Common;
using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Models;
using Microsoft.Extensions.AI;

public class BuildPrompt : CodeActivity<ChatMessage[]>
{
    public Input<IncomingMessage> Incoming { get; init; } = null!;

    public Input<ResolvedRecipient> Recipient { get; init; } = null!;
    
    public Input<HistoryEntry[]> History { get; init; } = null!;

    protected override void Execute(
        ActivityExecutionContext context)
    {
        var incoming = context.Get(this.Incoming)
            ?? throw new InvalidOperationException("Load the message first.");
        var recipient = context.Get(this.Recipient)
            ?? throw new InvalidOperationException("Resolve the recipient first.");
        var history = context.Get(this.History)
            ?? throw new InvalidOperationException("Load the history first.");

        if (recipient.Id != incoming.RecipientId
            || recipient.Id == incoming.SenderId)
        {
            throw new InvalidOperationException(
                "Expected a message from another participant.");
        }

        if (history.Length == 0
            || history[^1].MessageId != incoming.Id
            || history[^1].SenderId != incoming.SenderId)
        {
            throw new InvalidOperationException(
                "Expected history ending with the incoming message.");
        }
        
        var messages = new ChatMessage[history.Length];
        var includeContext = true;
        for (var i = 0; i < history.Length; i++)
        {
            var entry = history[i];
            var fromCharacter =
                entry.SenderId == recipient.Id
                && entry.RecipientId == incoming.SenderId;
            var toCharacter =
                entry.SenderId == incoming.SenderId
                && entry.RecipientId == recipient.Id;
            
            if (!fromCharacter && !toCharacter)
            {
                throw new InvalidOperationException(
                    "Expected history to contain only messages between the participants.");
            }
            
            var role = fromCharacter 
                ? ChatRole.Assistant
                : ChatRole.User;

            var text = entry.Body;

            if (toCharacter && includeContext)
            {
                text = $"""
                        Subject: {incoming.Subject}
                        Reply as {recipient.Name} to {history[^1].SenderName}.
                        Write only the body of your next reply.

                        {entry.Body} 
                        """;
                includeContext = false;
            }
            
            messages[i] = new ChatMessage(role, text);
        }

        context.Set(this.Result, messages);
    }
}