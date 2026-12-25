namespace Luma.Commands.Conversations;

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
        base("get", "Get a conversation")
    {
        var idArg = new Argument<TypeId<Conversation>>("id")
        {
            CustomParser = result =>
                TypeId.Parse<Conversation>(result.Tokens[0].Value),
        };

        this.Add(idArg);
        
        this.SetAction(async parseResult =>
        {
            var id = parseResult.GetValue(idArg);
            
            using var scope = host.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<LumaDbContext>();

            var conversation = await db
                .Conversations
                .FirstOrDefaultAsync(x => x.Id == id);
            
            if (conversation is null)
            {
                Console.WriteLine($"Conversation {id} not found");
                return 1;
            }
            
            Console.WriteLine($"ID      : {id}");
            Console.WriteLine($"SUBJECT : {conversation.Subject}");
            Console.WriteLine($"CREATED : {conversation.CreatedAt}");
            
            return 0;
        });
    }
}