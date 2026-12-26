namespace Luma.Commands.Messages;

using System.CommandLine;
using Apex.TypedIds;
using Data;
using Entities;
using JetBrains.Annotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

[UsedImplicitly]
public class Create : Command
{
    public Create(IHost host) :
        base("create", "Create a new message")
    {
        var conversationArg = new Argument<TypeId<Conversation>>("conversation")
        {
            CustomParser = result =>
                TypeId.Parse<Conversation>(result.Tokens[0].Value),
        };

        var fromArg = new Argument<TypeId<Participant>>("from")
        {
            CustomParser = result =>
                TypeId.Parse<Participant>(result.Tokens[0].Value),
        };

        var toArg = new Argument<TypeId<Participant>>("to")
        {
            CustomParser = result =>
                TypeId.Parse<Participant>(result.Tokens[0].Value),
        };

        var replyToOpt = new Option<TypeId<Message>?>("--reply-to")
        {
            CustomParser = result =>
                TypeId.Parse<Message>(result.Tokens[0].Value),
        };

        var bodyOpt = new Option<string>("--body")
        {
            Description = "The body of the message",
        };

        this.Add(conversationArg);
        this.Add(fromArg);
        this.Add(toArg);
        this.Add(replyToOpt);
        this.Add(bodyOpt);

        this.SetAction(async (parseResult, ct) =>
        {
            var convoId = parseResult.GetRequiredValue(conversationArg);
            var fromId = parseResult.GetRequiredValue(fromArg);
            var toId = parseResult.GetRequiredValue(toArg);
            var replyToId = parseResult.GetValue(replyToOpt);
            var body = parseResult.GetValue(bodyOpt);

            using var scope = host.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<LumaDbContext>();

            if (replyToId is not null)
            {
                var replyTo = await db.Messages
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        m => m.Id == replyToId, 
                        ct);

                if (replyTo is null)
                {
                    Console.Error.WriteLine($"Reply to message {replyToId} not found.");
                    return 1;
                }

                if (replyTo.ConversationId != convoId)
                {
                    Console.Error.WriteLine($"Replying to the wrong conversation.");
                    return 1;
                }
            }

            var recipient = await db.Participants
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    x => x.Id == toId, 
                    ct);
            
            if (recipient is null)
            {
                Console.Error.WriteLine($"Recipient {toId} not found.");
                return 1;
            }
            
            var message = new Message
            {
                ConversationId = convoId,
                SenderId = fromId,
                RecipientId = toId,
                ReplyToId = replyToId,
                Body = body ?? string.Empty,
                Status = Message.InitialStatus(recipient.Kind),
                CreatedAt = DateTime.UtcNow,
            };

            await db.Messages.AddAsync(message);
            await db.SaveChangesAsync();

            Console.WriteLine($"Created {nameof(Message)} {message.Id}");
            return 0;
        });
    }
}