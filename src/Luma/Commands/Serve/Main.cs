namespace Luma.Commands;

using System.CommandLine;
using Api;

public class Main : Command
{
    public Main() : 
        base("serve", "Start the Luma HTTP API on localhost")
    {
        var port = new Option<int>("--port")
        {
            Description = "HTTP port to listen on",
            DefaultValueFactory = _ => 5143
        };
        
        port.Validators.Add(result =>
        {
            if (result.GetValueOrDefault<int>() is < 1 or > 65535)
                result.AddError("Port must be between 1 and 65535.");
        });
        
        this.Add(port);

        this.SetAction((result, cancellationToken) =>
            ApiServer.RunAsync(
                [
                    "--urls", 
                    $"http://localhost:{result.GetValue(port)}"
                ], 
                cancellationToken));
    }
}
