namespace Luma.Activities;

using Apex.TypedIds;
using Common;
using Data;
using Elsa.Workflows;
using Elsa.Workflows.Models;
using Entities;
using Microsoft.EntityFrameworkCore;

public class ResolveRecipient : CodeActivity<ResolvedRecipient>
{
    public Input<TypeId<Participant>> ParticipantId { get; init; } = null!;

    protected override async ValueTask ExecuteAsync(
        ActivityExecutionContext context)
    {
        var db = context.GetRequiredService<LumaDbContext>();
        var recipientId = context.Get(this.ParticipantId);
        
        var participant = await db.Participants
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == recipientId,
                context.CancellationToken);

        if (participant is null)
        {
            throw new InvalidOperationException(
                $"Recipient {recipientId} was not found.");
        }

        if (participant.Kind != ParticipantKind.AI)
        {
            throw new InvalidOperationException(
                $"Recipient {participant.Name} is not an AI. "+
                "Only AI participants can reply automatically.");
        }

        if (string.IsNullOrWhiteSpace(participant.Model))
        {
            throw new InvalidOperationException(
                $"AI recipient {participant.Name} has no configured model.");
        }
        
        var recipient = new ResolvedRecipient(
            participant.Id,
            participant.Name,
            participant.Model);
        
        context.Set(this.Result, recipient);
    }
}