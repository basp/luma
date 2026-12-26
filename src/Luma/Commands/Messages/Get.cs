namespace Luma.Commands.Messages;

using System.CommandLine;
using Apex.TypedIds;
using Data;
using Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

public class Get : Command
{
    public Get(IHost host) :
        base("get", "Retrieve a message")
    {
        var messageArg = new Argument<TypeId<Message>>("message")
        {
            CustomParser = result =>
                TypeId.Parse<Message>(result.Tokens[0].Value),
        };
        
        this.Add(messageArg);
        
        this.SetAction(async parseResult =>
        {
            var id = parseResult.GetRequiredValue(messageArg);
            
            using var scope = host.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<LumaDbContext>();
            
            var message = await db.Messages
                .Include(x => x.Recipient)
                .Include(x => x.Sender)
                .Include(x => x.Conversation)
                .Include(x => x.ReplyTo)
                .FirstOrDefaultAsync(x => x.Id == id);
            
            if (message is null)
            {
                Console.WriteLine($"{nameof(Message)} {id} not found.");
                return 1;
            }
            
            Console.WriteLine($"ID         : {message.Id}");
            Console.WriteLine($"STATUS     : {message.Status}");
            Console.WriteLine($"SUBJECT    : {message.Conversation.Subject}");
            Console.WriteLine($"RECIPIENT  : {message.Recipient.Name} <{message.Recipient.Address}>");
            Console.WriteLine($"SENDER     : {message.Sender.Name} <{message.Sender.Address}>");
            Console.WriteLine($"CREATED    : {message.CreatedAt}");
            Console.WriteLine($"REPLY-TO   : {message.ReplyTo?.Id}");
            Console.WriteLine("---");
            Console.WriteLine(message.Body);
            Console.WriteLine("---");

            return 0;
        });
    }
}