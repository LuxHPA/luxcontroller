// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxController.Server.Configuration;
using LuxController.Ui.Services;
using LuxHPA.Player;
using LuxHPA.Player.App;
using LuxHPA.Player.Configuration;
using LuxHPA.Player.Diagnostics;
using LuxHPA.Player.Platform;
using LuxHPA.Protocol.Messages;
using LuxHPA.Web.Hosting;

namespace LuxController.Server.LocalPlayer;

/// <summary>
/// The player of this computer, in the process of the server: a player of the LuxDSP the server is linked to, which
/// configures it as any other. It follows the link from one LuxDSP to another, and stops with the server
/// </summary>
public sealed class LocalPlayerService : BackgroundService, ILocalPlayer
{
    #region Static fields

    /// <summary>
    /// The time after which a player that ended on its own starts again
    /// </summary>
    private static readonly TimeSpan s_restart = TimeSpan.FromSeconds(30);

    #endregion

    #region Fields

    /// <summary>
    /// The folder with the settings of the player and its id
    /// </summary>
    private readonly string _directory;

    /// <summary>
    /// The link to LuxDSP
    /// </summary>
    private readonly ILuxDspLink _link;

    /// <summary>
    /// The log
    /// </summary>
    private readonly ILogger<LocalPlayerService> _logger;

    /// <summary>
    /// Released when the link or the settings change
    /// </summary>
    private readonly SemaphoreSlim _changed = new SemaphoreSlim(0);

    /// <summary>
    /// The settings in force
    /// </summary>
    private volatile LocalPlayerSettings _settings;

    #endregion

    #region Constructor

    /// <summary>
    /// Creates the player, stopped
    /// </summary>
    /// <param name="config">The configuration, with the data folder</param>
    /// <param name="link">The link to LuxDSP</param>
    /// <param name="logger">The log</param>
    public LocalPlayerService(StartupConfig config, ILuxDspLink link, ILogger<LocalPlayerService> logger)
    {
        this._directory = Path.Combine(config.DataDirectory, "player");
        this._link = link;
        this._logger = logger;
        this._settings = DataFile.Read(this.SettingsFile, new LocalPlayerSettings(true));
    }

    #endregion

    #region Public methods

    /// <inheritdoc />
    public void Enable(bool enabled)
    {
        LocalPlayerSettings settings = new LocalPlayerSettings(enabled);

        DataFile.Write(this.SettingsFile, settings);
        this._settings = settings;
        this.Wake();
    }

    #endregion

    #region Protected methods

    /// <summary>
    /// Runs the player while it is on and the server is linked to a LuxDSP
    /// </summary>
    /// <param name="stoppingToken">Stops the player</param>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        EmbeddedPlayer? player = null;
        Uri? joined = null;

        this._link.Changed += this.Wake;
        try
        {
            while (true)
            {
                Uri? server = this.Enabled ? this._link.Address : null;

                if (player is not null && (player.Finished || server != joined))
                {
                    this.Stop(player);
                    player = null;
                    // One that ended on its own waits for its restart
                    if (server == joined)
                        server = null;
                }
                if (player is null && server is not null)
                {
                    player = this.Start(server);
                    joined = server;
                }
                await this._changed.WaitAsync(s_restart, stoppingToken);
            }
        }
        finally
        {
            this._link.Changed -= this.Wake;
            if (player is not null)
                this.Stop(player);
        }
    }

    #endregion

    #region Private methods

    /// <summary>
    /// Starts the player of a LuxDSP
    /// </summary>
    /// <param name="server">The root of LuxDSP</param>
    /// <returns>The player, or <see langword="null"/> when it cannot start</returns>
    private EmbeddedPlayer? Start(Uri server)
    {
        try
        {
            AppConfig config = new AppConfig { PlayerId = PlayerIdentity.Load(this._directory) };

            config.ConnectTo(server);
            EmbeddedPlayer player = EmbeddedPlayer.Start(config, this.Forward, ConfigSource.Server);
            this._logger.LogInformation("player {Id} started for {Server}", config.PlayerId, server);
            return player;
        }
        catch (PlayerException error)
        {
            this._logger.LogError("the player did not start: {Error}", error.Message);
            return null;
        }
    }

    /// <summary>
    /// Stops a player, from silence
    /// </summary>
    /// <param name="player">The player</param>
    private void Stop(EmbeddedPlayer player)
    {
        player.FadeOut();
        this._logger.LogInformation("player stopped: {Ended}", player.Stop() ?? "ok");
    }

    /// <summary>
    /// Keeps the warnings and the errors of the player in the log of the server: LuxDSP has all its lines
    /// </summary>
    /// <param name="record">The line</param>
    private void Forward(LogRecord record)
    {
        if (record.Level <= LuxHPA.Output.LogLevel.Warn)
            this._logger.LogWarning("{Component}: {Message}", record.Component, record.Message);
    }

    /// <summary>
    /// Has the player follow what changed
    /// </summary>
    private void Wake() => this._changed.Release();

    #endregion

    #region Properties

    /// <inheritdoc />
    public bool Enabled => this._settings.Enabled;

    /// <summary>
    /// The file of the settings
    /// </summary>
    private string SettingsFile => Path.Combine(this._directory, "settings.json");

    #endregion
}
