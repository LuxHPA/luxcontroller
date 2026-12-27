// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxController.Server.Components;
using LuxController.Server.Configuration;
using LuxController.Server.Images;
using LuxController.Server.Link;
using LuxController.Server.Live;
using LuxController.Ui;
using LuxController.Ui.Localization;
using LuxController.Ui.Services;
using LuxHPA.Api.Presentation;
using LuxHPA.Design.Web.Player;
using LuxHPA.Design.Web.Services;
using LuxHPA.Web.Hosting;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Localization;

namespace LuxController.Server;

/// <summary>
/// The host of LuxController: its services and the way of a request through it
/// </summary>
public static class ControllerHost
{
    #region Public methods

    /// <summary>
    /// Registers the services
    /// </summary>
    /// <param name="args">The arguments of the program</param>
    /// <param name="config">The configuration of the start</param>
    /// <param name="search">The search of the LuxDSP servers of the network</param>
    /// <returns>The builder of the host</returns>
    public static WebApplicationBuilder CreateBuilder(string[] args, StartupConfig config, ServerSearch search)
    {
        // The files of the interface are found next to the executable, whatever the working directory
        WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            Args = args,
            ApplicationName = typeof(ControllerHost).Assembly.GetName().Name,
            ContentRootPath = AppContext.BaseDirectory,
        });
        builder.WebHost.UseStaticWebAssets();
        builder.WebHost.ConfigureKestrel(kestrel => kestrel.Listen(config.Bind));
        // The console and the file of Program hold the log on every system, without the event log of Windows
        builder.Logging.ClearProviders().AddConsole();
        builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);

        // The keys of the antiforgery tokens stay in the data folder across restarts and updates; the application name,
        // in place of the install folder, lets a moved installation read them
        builder.Services.AddDataProtection()
            .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(config.DataDirectory, "keys")))
            .SetApplicationName("LuxController");
        builder.Services.AddSingleton<LocalNetworks>();
        builder.Services.AddHealthChecks();
        builder.Services.AddRazorComponents().AddInteractiveServerComponents();
        builder.Services.AddLuxPages();
        builder.Services.AddPlayerComponents();
        builder.Services.AddCookieLanguage("luxcontroller_language");
        builder.Services.AddSingleton<IStringLocalizer<Strings>, ApplicationTexts<Strings, Strings>>();

        builder.Services.AddSingleton(config);
        builder.Services.AddSingleton(search);
        builder.Services.AddSingleton<LuxDspLink>();
        builder.Services.AddSingleton<PlayerHub>();
        builder.Services.AddSingleton<ILuxDspLink>(services => services.GetRequiredService<LuxDspLink>());
        builder.Services.AddSingleton<IPlayerHub>(services => services.GetRequiredService<PlayerHub>());
        builder.Services.AddScoped<ControllerScript>();
        builder.Services.AddScoped<BrowserSession>();
        builder.Services.AddScoped<MusicItems>();
        builder.Services.AddScoped<FolderPaths>();
        builder.Services.AddScoped<MusicCommands>();
        // The hub listens to the link before the link opens
        builder.Services.AddHostedService(services => services.GetRequiredService<PlayerHub>());
        builder.Services.AddHostedService(services => services.GetRequiredService<LuxDspLink>());
        return builder;
    }

    /// <summary>
    /// Builds the host with the way of its requests
    /// </summary>
    /// <param name="builder">The builder with the services</param>
    /// <returns>The host, not started yet</returns>
    public static WebApplication Build(WebApplicationBuilder builder)
    {
        WebApplication app = builder.Build();

        // LuxDSP takes the requests of this server as those of the home network, without a password: whoever is outside
        // it stops here, before the pages, their WebSockets and the images
        app.UseMiddleware<HomeGate>();
        app.UseRequestLocalization();
        app.UseAntiforgery();
        // The app and a monitor ask whether the server answers, whatever its link to LuxDSP
        app.MapHealthChecks("/api/health");
        ImageEndpoints.Map(app);
        app.MapStaticAssets();
        app.MapRazorComponents<App>()
            .AddInteractiveServerRenderMode()
            .AddAdditionalAssemblies(typeof(Routes).Assembly);
        return app;
    }

    #endregion
}
