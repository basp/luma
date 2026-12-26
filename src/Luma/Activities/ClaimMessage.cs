namespace Luma.Activities;

using Common;
using Data;
using Elsa.Workflows;
using Elsa.Workflows.Models;
using Entities;
using Microsoft.EntityFrameworkCore;

public class ClaimMessage : CodeActivity
{
    public const string Claimed = nameof(Claimed);

    public Input<IncomingMessage> Incoming { get; init; } = null!;
    
    protected override async ValueTask ExecuteAsync(
        ActivityExecutionContext context)
    {
        var incoming = 
            context.Get(this.Incoming)
            ?? throw new InvalidOperationException("Load the message first");

        if (string.IsNullOrWhiteSpace(incoming.Body))
        {
            throw new InvalidOperationException(
                $"Message {incoming.Id} has no text to answer.");
        }
        
        var db = context.GetRequiredService<LumaDbContext>();
        var message = db.Messages
            .Where(x => x.Id == incoming.Id);
        var changed = await message
            .Where(x => x.Status == ProcessingStatus.Pending)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(x => x.Status, ProcessingStatus.Processing),
                context.CancellationToken);

        if (changed != 1)
        {
            var status = await message
                .Select(x => (ProcessingStatus?)x.Status)
                .SingleOrDefaultAsync(context.CancellationToken);

            var reason = status switch
            {
                ProcessingStatus.Processing => "already being processed",
                ProcessingStatus.Completed => "already handled",
                ProcessingStatus.Failed => "failed; review before retrying",
                null => "no longer present",
                _ => "not claimed",
            };
            
            throw new InvalidOperationException($"Message {incoming.Id}: {reason}");
        }

        context.WorkflowExecutionContext.Output[ClaimMessage.Claimed] = true;
    }
}