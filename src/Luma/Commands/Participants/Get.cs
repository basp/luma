namespace Luma.Commands.Participants;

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
        base("get", "Get a participant")
    {
        var participantArg = new Argument<TypeId<Participant>>("id")
        {
            CustomParser = result =>
                TypeId.Parse<Participant>(result.Tokens[0].Value)
        };

        this.Add(participantArg);
        
        this.SetAction(async parseResult =>
        {
            var id = parseResult.GetValue(participantArg);
            
            using var scope = host.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<LumaDbContext>();
            var participant = await db.Participants
                .FirstOrDefaultAsync(x => x.Id == id);
            
            if (participant == null)
            {
                Console.WriteLine($"{nameof(Participant)} {id} not found.");
                return 1;
            }
            
            Console.WriteLine($"ID      : {participant.Id}");
            Console.WriteLine($"NAME    : {participant.Name}");
            Console.WriteLine($"ADDRESS : {participant.Address}");
            Console.WriteLine($"KIND    : {participant.Kind}");

            return 0;
        });
    }
}