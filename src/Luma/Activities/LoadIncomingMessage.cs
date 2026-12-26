namespace Luma.Activities;

using Apex.TypedIds;
using Common;
using Data;
using Elsa.Workflows;
using Elsa.Workflows.Models;
using Entities;
using Microsoft.EntityFrameworkCore;

public class LoadIncomingMessage : CodeActivity<IncomingMessage>
{
    public Input<TypeId<Message>> MessageId { get; init; } = null!;

    protected override async ValueTask ExecuteAsync(
        ActivityExecutionContext context)
    {
        var db = context.GetRequiredService<LumaDbContext>();
        var messageId = context.Get(this.MessageId);
        var message = await db.Messages
            .Include(x => x.Conversation)
            .AsNoTracking()
            .Where(m => m.Id == messageId)
            .Select(x => new IncomingMessage(
                x.Id,
                x.ConversationId,
                x.SenderId,
                x.RecipientId,
                x.Conversation.Subject,
                x.Body,
                x.CreatedAt))
            .SingleOrDefaultAsync(context.CancellationToken);

        if (message is null)
        {
            throw new InvalidOperationException(
                $"Message {messageId} was not found.");
        }

        context.Set(this.Result, message);
    }
}