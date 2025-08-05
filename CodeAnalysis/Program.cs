using CodeAnalysis.Core;
using CodeAnalysis.Data;
using CodeAnalysis.Until;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Spectre.Console;
using SqlKata.Compilers;
using SqlKata.Execution;
using System.Data.SqlClient;

try
{
    using var host = Host.CreateDefaultBuilder(args)
        .ConfigureAppConfiguration((context, config) =>
        {
            config.SetBasePath(context.HostingEnvironment.ContentRootPath)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
        })
        .ConfigureServices((context, services) =>
        {
            services.AddTransient((_) => new Analyzer(context.Configuration["SlnPath"]!));
            services.AddTransient<DbContext>();
            services.AddTransient((_) =>
            {
                var conn = new SqlConnection(context.Configuration["ConnectionString"]);
                var compiler = new SqlServerCompiler();
                return new QueryFactory(conn, compiler);
            });
        })
        .Build();
    await host.StartAsync();
    var analyzer = host.Services.GetRequiredService<Analyzer>();
    var methodCalls = await analyzer.GetMethodCalls();

    var db = host.Services.GetRequiredService<DbContext>();
    await db.DeleteOldRecords();
    await db.InsertNewRecords(methodCalls);
}
catch (Exception ex)
{
    AnsiConsole.Markup($"An error occurred: [red]{ex.Message}[/]");
    Utility.DisplayException(ex);
}
finally
{
    Console.WriteLine("Press any key to exit...");
    Console.ReadKey();
}

