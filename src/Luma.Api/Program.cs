namespace Luma.Api;

public static class ApiServer
{
    public static Task Main(string[] args) => RunAsync(args, CancellationToken.None);

    public static Task RunAsync(string[] args, CancellationToken cancellationToken)
    {
        var builder = WebApplication.CreateBuilder(args);
        var app = builder.Build();

        app.MapGet("/", () => "Hello World!");

        return app.RunAsync(cancellationToken);
    }
}
