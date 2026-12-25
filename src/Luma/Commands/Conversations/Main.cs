namespace Luma.Commands.Conversations;

using System.CommandLine;

public class Main : Command
{
    public Main(
        Create create, 
        List list,
        Get get) :
        base("conversations", "Manage conversations")
    {
        this.Add(create);
        this.Add(list);
        this.Add(get);
    }
}