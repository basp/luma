namespace Luma.Activities;

using Common;
using Data;
using Elsa.Workflows;
using Elsa.Workflows.Models;
using Microsoft.EntityFrameworkCore;

public class LoadConversationHistory : CodeActivity<HistoryEntry[]>
{
    public Input<IncomingMessage> Incoming { get; init; } = null!;

    protected override async ValueTask ExecuteAsync(
        ActivityExecutionContext context)
    {
        var db = context.GetRequiredService<LumaDbContext>();
        var incoming = context.Get(this.Incoming)
            ?? throw new InvalidOperationException("Load the message first.");
        
        var query = db.Messages
            .AsNoTracking()
            .Where(x => x.ConversationId == incoming.ConversationId)
            .OrderBy(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Select(x => new HistoryEntry(
                x.Id,
                x.CreatedAt,
                x.SenderId,
                x.RecipientId,
                x.Sender.Name,
                x.Body));

        var entries = new List<HistoryEntry>();
        var enumerable = query
            .AsAsyncEnumerable()
            .WithCancellation(context.CancellationToken);
        await foreach (var entry in enumerable)
        {
            entries.Add(entry);

            if (entry.MessageId != incoming.Id)
            {
                continue;
            }
            
            context.Set(this.Result, [.. entries]);
            return;
        }
        
        throw new InvalidOperationException(
            $"Message {incoming.Id} was not found in conversation "+
            $"{incoming.ConversationId}");
    }
}