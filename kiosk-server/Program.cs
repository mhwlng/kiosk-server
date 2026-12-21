using kiosk_server.Services;
using Microsoft.AspNetCore.ResponseCompression;
using MudBlazor.Services;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using kiosk_server;
using kiosk_server.Components;
using Serilog;
using Serilog.Core;
using Serilog.Events;



class Program
{
    public static IConfigurationRoot ConfigurationRoot { get; set; } = null!;

    private class ThreadIdEnricher : ILogEventEnricher
    {
        public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
        {
            logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty(
                "ThreadID", Environment.CurrentManagedThreadId.ToString("D4")));
        }
    }

    static void Main(string[] args)
    {
        MainAsync(args).GetAwaiter().GetResult();
    }
    
    static async Task MainAsync(string[] args)
    {

        var builder = WebApplication.CreateBuilder(args);

        ConfigurationRoot = builder.Configuration;

        builder.Host.UseSystemd();

        builder.Host.UseSerilog();
        //builder.Logging.AddSerilog();

        Log.Logger = new LoggerConfiguration()
            .Enrich.With(new ThreadIdEnricher())
            .WriteTo.Console()
            .ReadFrom.Configuration(configuration: ConfigurationRoot)
            .CreateLogger();

        Log.Information("Starting up!");

        Log.Information("Logging enabled");

        Log.Information(AppContext.BaseDirectory);

        builder.WebHost.UseUrls();

        builder.WebHost.ConfigureKestrel(serverOptions =>
        {
            var port = ConfigurationRoot.GetValue<int>("Port");

            serverOptions.Listen(IPAddress.Loopback, port);

            foreach (var item in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (!item.Description.Contains("virtual", StringComparison.OrdinalIgnoreCase) &&
                    item.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                    item.OperationalStatus == OperationalStatus.Up)
                {
                    foreach (var ip in item.GetIPProperties().UnicastAddresses)
                    {
                        if (ip.Address.AddressFamily == AddressFamily.InterNetwork)
                        {
                            serverOptions.Listen(ip.Address, port);
                        }
                    }
                }
            }

        });

        builder.WebHost.UseStaticWebAssets();

        builder.Services.AddHttpClient();

        // Add services to the container.
        builder.Services.AddRazorPages();
        builder.Services.AddRazorComponents()
            .AddInteractiveServerComponents();

        //builder.Services.AddServerSideBlazor();
        builder.Services.AddMudServices();

        // Add services to manage API controller
        builder.Services.AddControllers();

        builder.Services.AddCors();


        builder.Services.AddScoped<LayoutService>();

        builder.Services.AddSingleton<MyEventService>();

        builder.Services.AddResponseCompression(opts =>
        {
            opts.MimeTypes = ResponseCompressionDefaults.MimeTypes.Concat(
                ["application/octet-stream"]);
        });

        var app = builder.Build();

        // workaround for [Violation] Permissions policy violation: unload is not allowed in this document.
        app.Use(async (context, next) =>
        {
            context.Response.Headers.Append("Permissions-Policy", "unload=*");
            await next();
        });

        if (!app.Environment.IsDevelopment()) // response compression currently conflicts with dotnet watch browser reload
        {
            app.UseResponseCompression();
        }

        if (app.Environment.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }
        else
        {
            app.UseExceptionHandler("/Error");
        }

        app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

/*
var strExeFilePath = Assembly.GetEntryAssembly().Location;
var exePath = Path.GetDirectoryName(strExeFilePath);

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(
        Path.Combine(exePath, @"wwwroot")),
});*/

        app.MapStaticAssets();

        app.UseRouting();

        // global cors policy
        app.UseCors(x => x
            .AllowAnyMethod()
            .AllowAnyHeader()
            .SetIsOriginAllowed(origin => true) // allow any origin
            .AllowCredentials()); // allow credentials

        app.MapControllers();

       // app.MapBlazorHub();

        app.MapRazorComponents<App>()
            .AddInteractiveServerRenderMode();

        app.MapRazorPages();

        //app.MapRazorComponents<App>()
        //    .AddInteractiveWebAssemblyRenderMode()
        //    .AddAdditionalAssemblies(typeof(BlazorSignalRApp.Client._Imports).Assembly);

        //app.MapHub<MyHub>("/myhub");
        //app.MapFallbackToPage("/_Host");

        /*
        app.UseEndpoints(endpoints =>
        {
            endpoints.MapBlazorHub();
            //endpoints.MapHub<MyHub>("/myhub");
            endpoints.MapFallbackToPage("/_Host");
        });*/
        /*
        app.MapGet("/aaa/bbb", () =>
        {
            string[] data = new string[] {
                "Hello World!",
                "Hello Galaxy!",
                "Hello Universe!"
            };
            return Results.Ok(data);
        });*/

        await app.RunAsync();
    }
}
