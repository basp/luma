namespace Luma.Commands.Messages;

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
        base("list", "List messages")
    {
        this.SetAction(async _ =>
        {
            using var scope = host.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<LumaDbContext>();
            
            var messages = await db.Messages.ToListAsync();
            
            foreach (var m in messages)
            {
                Console.WriteLine($"{m.Id} {m.Body}");
            }

            return 0;
        });
    }
}