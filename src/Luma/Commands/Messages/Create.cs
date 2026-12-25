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
        
        this.SetAction(async parseResult =>
        {
            var convo = parseResult.GetRequiredValue(conversationArg);
            var from = parseResult.GetRequiredValue(fromArg);
            var to = parseResult.GetRequiredValue(toArg);
            var replyToId = parseResult.GetValue(replyToOpt);
            var body = parseResult.GetValue(bodyOpt);
            
            using var scope = host.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<LumaDbContext>();

            if (replyToId is not null)
            {
                var replyTo = db.Messages
                    .AsNoTracking()
                    .FirstOrDefault(m => m.Id == replyToId);

                if (replyTo is null)
                {
                    Console.WriteLine($"Reply to message {replyToId} not found.");
                    return;
                }
            }
            
            var message = new Message
            {
                ConversationId = convo,
                SenderId = from,
                RecipientId = to,
                ReplyToId = replyToId,
                Body = body ?? string.Empty,
                Status = ProcessingStatus.Pending,
                CreatedAt = DateTimeOffset.UtcNow,
            };
            
            await db.Messages.AddAsync(message);
            await db.SaveChangesAsync();
            
            Console.WriteLine($"Created {nameof(Message)} {message.Id}");
        });
    }
}