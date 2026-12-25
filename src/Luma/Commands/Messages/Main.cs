namespace Luma.Commands.Messages;

using System.CommandLine;
using Microsoft.Extensions.Hosting;

public class Main : Command
{
    public Main(Create create, List list) :
        base("messages", "Manage messages")
    {
        this.Add(create);
        this.Add(list);
    }
}