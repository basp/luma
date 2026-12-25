namespace Luma.Commands.Participants;

using System.CommandLine;
using Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

public class List : Command
{
    public List(IHost host) :
        base("list", "List participants")
    {
        this.SetAction(async _ =>
        {
            using var scope = host.Services
                .CreateScope();
            
            var db = scope.ServiceProvider
                .GetRequiredService<LumaDbContext>();
            
            var participants = await db
                .Participants
                .ToListAsync();
            
            foreach (var p in participants)
            {
                Console.WriteLine($"{p.Id} {p.Name} ({p.Kind})");
            }

            return 0;
        });
    }
}