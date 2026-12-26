namespace Luma.Commands.Messages;

using System.CommandLine;
using Microsoft.Extensions.Hosting;

public class Main : Command
{
    public Main(
        Create create,
        List list,
        Get get,
        Reply reply) :
        base("messages", "Manage messages")
    {
        this.Add(create);
        this.Add(list);
        this.Add(get);
        this.Add(reply);
    }
}