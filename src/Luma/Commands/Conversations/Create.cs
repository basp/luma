namespace Luma.Commands.Conversations;

using System.CommandLine;
using Data;
using Entities;
using JetBrains.Annotations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

[UsedImplicitly]
public class Create : Command
{
    public Create(IHost host)
        : base("create", "Create a new conversation")
    {
        var subjectArg = new Argument<string>("subject");

        this.Add(subjectArg);
        
        this.SetAction(async parseResult =>
        {
            var subject = parseResult.GetRequiredValue(subjectArg);
            
            using var scope = host.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<LumaDbContext>();

            var conversation = new Conversation
            {
                Subject = subject,
                CreatedAt = DateTime.UtcNow,
            };
            
            await db.Conversations.AddAsync(conversation);
            await db.SaveChangesAsync();

            Console.WriteLine($"Created {nameof(Conversation)} {conversation.Id}");
            return 0;
        });
    }
}