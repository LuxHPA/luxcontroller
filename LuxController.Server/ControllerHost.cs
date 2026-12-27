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
using Microsoft.Extensions.Localization;
using System.Net;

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
        WebApplicationBuilder builder = PageServer.CreateBuilder(args, config.Bind, typeof(ControllerHost).Assembly.GetName().Name);
        // A site can give its name the address of this computer: a server for this computer alone answers to its own names
        if (IPAddress.IsLoopback(config.Bind.Address))
            builder.Configuration["AllowedHosts"] = "127.0.0.1;localhost;[::1]";
        // The console and the file of Program hold the log on every system, without the event log of Windows
        builder.Logging.ClearProviders().AddConsole();
        builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);

        builder.Services.AddPageKeys(config.DataDirectory, "LuxController");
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
