namespace Luma.Commands.Participants;

using System.CommandLine;

public class Main : Command
{
    public Main(
        Create create, 
        List list,
        Get get)
        : base("participants", "Manage participants.")
    {
        this.Add(create);
        this.Add(list);
        this.Add(get);
    }
}