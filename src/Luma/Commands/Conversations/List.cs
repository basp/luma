namespace Luma.Commands.Conversations;

using System.CommandLine;
using Data;
using JetBrains.Annotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

[UsedImplicitly]
public class List : Command
{
    public List(IHost host) :
        base("list", "List conversations")
    {
        this.SetAction(async _ =>
        {
            using var scope = host
                .Services.CreateScope();
            
            var db = scope
                .ServiceProvider
                .GetRequiredService<LumaDbContext>();
            
            var conversations = await db
                .Conversations
                .ToListAsync();
            
            foreach (var c in conversations)
            {
                Console.WriteLine($"{c.Id} {c.Subject}");
            }
            
            return 0;
        });
    }
}