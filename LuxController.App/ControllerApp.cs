// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using LuxHPA.Desktop;

namespace LuxController.App;

/// <summary>
/// The app: a window with the pages of its server, which runs as long as the window is open
/// </summary>
public sealed class ControllerApp : Application
{
    #region Fields

    /// <summary>
    /// The product
    /// </summary>
    private readonly DesktopProduct _product;

    /// <summary>
    /// The environment and the addresses of the server
    /// </summary>
    private readonly ServerSettings _settings;

    /// <summary>
    /// What the last start kept
    /// </summary>
    private readonly KeptWindow _kept;

    #endregion

    #region Constructor

    /// <summary>
    /// Creates the app for the server described by <paramref name="settings"/>
    /// </summary>
    /// <param name="product">The product</param>
    /// <param name="settings">The environment and the addresses of the server</param>
    /// <param name="kept">What the last start kept</param>
    public ControllerApp(DesktopProduct product, ServerSettings settings, KeptWindow kept)
    {
        this._product = product;
        this._settings = settings;
        this._kept = kept;
        this.Name = product.Name;
    }

    #endregion

    #region Public methods

    /// <summary>
    /// Loads the theme and, on macOS, the menu of the app
    /// </summary>
    public override void Initialize()
    {
        this.Styles.Add(new FluentTheme());
        if (OperatingSystem.IsMacOS())
        {
            NativeMenu.SetMenu(this,
            [
                Item(Texts.Of($"Hide {this._product.Name}", $"Nascondi {this._product.Name}"), Key.H,
                    () => this.TryGetFeature<IActivatableLifetime>()?.TryEnterBackground()),
                new NativeMenuItemSeparator(),
                Item(Texts.Of($"Quit {this._product.Name}", $"Esci da {this._product.Name}"), Key.Q,
                    () => (this.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.TryShutdown()),
            ]);
        }
    }

    /// <summary>
    /// Opens the window, then starts the server
    /// </summary>
    public override void OnFrameworkInitializationCompleted()
    {
        // The app runs only with the desktop lifetime that Program starts
        if (this.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
            throw new InvalidOperationException("the app needs the classic desktop lifetime");
        ControllerWindow window = new ControllerWindow(this._product, this._settings, this._kept);
        desktop.MainWindow = window;

        DesktopServer server = new DesktopServer(this._product, this._settings);
        _ = RunAsync(server, window);
        // The window is already closed: the app ends once its server has stopped in order
        desktop.Exit += (_, _) => Task.Run(server.StopAsync).Wait();

        _ = RunningApp.ListenAsync(this._settings, () => Dispatcher.UIThread.Post(window.BringForward));
        IActivatableLifetime? activation = this.TryGetFeature<IActivatableLifetime>();
        if (activation is not null)
        {
            activation.Activated += (_, activated) =>
            {
                if (activated.Kind == ActivationKind.Reopen)
                    window.BringForward();
            };
        }
        if (OperatingSystem.IsMacOS())
            NativeMenu.SetMenu(window, Menus(window));
        base.OnFrameworkInitializationCompleted();
    }

    #endregion

    #region Private methods

    /// <summary>
    /// Follows the server: the window shows the pages once it answers, and why it does not run
    /// </summary>
    /// <param name="server">The server</param>
    /// <param name="window">The window</param>
    private static async Task RunAsync(DesktopServer server, ControllerWindow window)
    {
        string? stopped = await server.RunAsync(_ => window.ShowPages());
        if (stopped is not null)
            window.ShowProblem(stopped);
    }

    /// <summary>
    /// The menus of the window on macOS
    /// </summary>
    /// <param name="window">The window</param>
    /// <returns>The menus</returns>
    private static NativeMenu Menus(ControllerWindow window) =>
        [
            new NativeMenuItem(Texts.Of("Edit", "Modifica"))
            {
                Menu =
                [
                    Item(Texts.Of("Undo", "Annulla"), Key.Z, () => window.Commands?.Undo()),
                    Item(Texts.Of("Redo", "Ripeti"), Key.Z, () => window.Commands?.Redo(), KeyModifiers.Shift),
                    new NativeMenuItemSeparator(),
                    Item(Texts.Of("Cut", "Taglia"), Key.X, () => window.Commands?.Cut()),
                    Item(Texts.Of("Copy", "Copia"), Key.C, () => window.Commands?.Copy()),
                    Item(Texts.Of("Paste", "Incolla"), Key.V, () => window.Commands?.Paste()),
                    Item(Texts.Of("Select All", "Seleziona tutto"), Key.A, () => window.Commands?.SelectAll()),
                ],
            },
            new NativeMenuItem(Texts.Of("Window", "Finestra"))
            {
                Menu =
                [
                    Item(Texts.Of("Minimize", "Contrai"), Key.M, () => window.WindowState = WindowState.Minimized),
                    Item(Texts.Of("Close", "Chiudi"), Key.W, window.Close),
                ],
            },
        ];

    /// <summary>
    /// An item of a menu with its key and Command
    /// </summary>
    /// <param name="header">The text</param>
    /// <param name="key">The key</param>
    /// <param name="run">What it does</param>
    /// <param name="modifiers">What is held with Command</param>
    /// <returns>The item</returns>
    private static NativeMenuItem Item(string header, Key key, Action run, KeyModifiers modifiers = KeyModifiers.None)
    {
        NativeMenuItem item = new NativeMenuItem(header) { Gesture = new KeyGesture(key, KeyModifiers.Meta | modifiers) };
        item.Click += (_, _) => run();
        return item;
    }

    #endregion
}
