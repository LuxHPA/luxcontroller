// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

// LuxController server
//
// The web controller of the players of LuxDSP: its pages run in this server, one circuit per page the browsers opened,
// and reach LuxDSP over one session

using LuxController.Server;
using LuxController.Server.Configuration;
#if LOCAL_PLAYER
using LuxController.Server.LocalPlayer;
#endif
using LuxController.Server.Logging;
using LuxController.Ui.Services;
using LuxHPA.Protocol.Discovery;
using LuxHPA.Web.Hosting;

// The file of the log opens before the rest of the configuration, so that a failed start reaches it
string? logPath = Environment.GetEnvironmentVariable("LUXCONTROLLER_LOG_FILE");
string? logProblem = null;
FileLog? fileLog = logPath is not null && LogFile.Open(logPath, out logProblem) is LogFile file ? new FileLog(file) : null;
// The app that starts the server keeps the file, not the standard error
if (fileLog is not null)
    AppDomain.CurrentDomain.UnhandledException += (_, arguments) => fileLog.CreateLogger("LuxController").LogError("{Exception}", arguments.ExceptionObject);
try
{
    StartupConfig config = StartupConfig.FromEnvironment();
    WebApplicationBuilder builder = ControllerHost.CreateBuilder(args, config, DiscoverySearch.Ask);
    if (fileLog is not null)
        builder.Logging.AddProvider(fileLog);
#if LOCAL_PLAYER
    if (config.LocalPlayer)
    {
        builder.Services.AddSingleton<LocalPlayerService>();
        builder.Services.AddSingleton<ILocalPlayer>(services => services.GetRequiredService<LocalPlayerService>());
        builder.Services.AddHostedService(services => services.GetRequiredService<LocalPlayerService>());
    }
#endif
    WebApplication app = ControllerHost.Build(builder);
    if (logProblem is not null)
        app.Logger.LogError("the log file cannot be opened path={Path} error={Error}", logPath, logProblem);

    await app.StartAsync();
    if (config.ExitOnStdinClose)
        app.StopWithStandardInput(app.Logger);
    await app.WaitForShutdownAsync();
    return 0;
}
catch (Exception error)
{
    fileLog?.CreateLogger("LuxController").LogError("the server stopped: {Error}", error.Message);
    await Console.Error.WriteLineAsync($"Error: {error.Message}");
    return 1;
}
