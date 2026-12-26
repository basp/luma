namespace Luma.Activities;

using System.Net;
using Apex.TypedIds;
using Data;
using Elsa.Workflows;
using Elsa.Workflows.Models;
using Entities;
using Microsoft.EntityFrameworkCore;

public class SaveReply : CodeActivity<TypeId<Message>>
{
    public Input<TypeId<Message>> MessageId { get; init; } = null!;

    public Input<string> Text { get; init; } = null!;

    protected override async ValueTask ExecuteAsync(
        ActivityExecutionContext context)
    {
        var id = context.Get(this.MessageId);
        var text = context.Get(this.Text);

        if (string.IsNullOrWhiteSpace(text))
        {
            throw new InvalidOperationException($"Empty reply to {id}.");
        }

        var db = context.GetRequiredService<LumaDbContext>();
        var token = context.CancellationToken;
        await using var tx = 
            await db.Database.BeginTransactionAsync(token);
        
        var incoming = await db.Messages
            .AsNoTracking()
            .Include(x => x.Sender)
            .SingleAsync(x => x.Id == id, token)
            ?? throw new InvalidOperationException($"Message {id} was not found.");

        var updated = await db.Messages
            .Where(x =>
                x.Id == id
                && x.Status == ProcessingStatus.Processing)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(
                    x => x.Status, 
                    ProcessingStatus.Completed), 
                token);

        if (updated != 1)
        {
            throw new InvalidOperationException(
                $"Expected message {id} to be Processing.");
        }

        var answer = new Message
        {
            ConversationId = incoming.ConversationId,
            SenderId = incoming.RecipientId,
            RecipientId = incoming.SenderId,
            ReplyToId = incoming.Id,
            Body = text,
            Status = Message.InitialStatus(incoming.Sender.Kind),
            CreatedAt = DateTime.UtcNow,
        };
        
        await db.Messages.AddAsync(answer, token);
        await db.SaveChangesAsync(token);
        await tx.CommitAsync(token);
        context.Set(this.Result, answer.Id);
    }
}