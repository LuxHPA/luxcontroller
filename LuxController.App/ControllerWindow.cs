// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;
using Avalonia.Styling;
using LuxHPA.Desktop;
using LuxHPA.Design.Tokens;

namespace LuxController.App;

/// <summary>
/// The window: the start of the server, then its pages in the web view of the system. It keeps for the next start its
/// place, its size and what the engine holds for the pages
/// </summary>
public sealed class ControllerWindow : Window
{
    #region Constants

    /// <summary>
    /// The width at the first start
    /// </summary>
    private const double FIRST_WIDTH = 1280;

    /// <summary>
    /// The height at the first start
    /// </summary>
    private const double FIRST_HEIGHT = 800;

    /// <summary>
    /// The smallest width
    /// </summary>
    private const double SMALLEST_WIDTH = 480;

    /// <summary>
    /// The smallest height
    /// </summary>
    private const double SMALLEST_HEIGHT = 560;

    /// <summary>
    /// The height of the title bar the window is moved by
    /// </summary>
    private const double TITLE_BAR = 28;

    /// <summary>
    /// The width of the title bar the pointer needs on a screen to move the window
    /// </summary>
    private const double SMALLEST_GRIP = 100;

    /// <summary>
    /// Makes a page part of the window: it tells the app its local storage, now and at each change, and the menu of the
    /// engine opens only in a text field
    /// </summary>
    private const string JOIN_WINDOW = """
        (() => {
          addEventListener('contextmenu', (event) => {
            if (!event.composedPath()[0].closest?.('input, textarea')) event.preventDefault();
          });
          const tell = () => invokeCSharpAction(JSON.stringify(localStorage));
          for (const name of ['setItem', 'removeItem', 'clear']) {
            const change = Storage.prototype[name];
            Storage.prototype[name] = function (...values) { change.apply(this, values); tell(); };
          }
          tell();
        })();
        """;

    #endregion

    #region Fields

    /// <summary>
    /// The environment and the addresses of the server
    /// </summary>
    private readonly ServerSettings _settings;

    /// <summary>
    /// What the window shows until the pages
    /// </summary>
    private readonly StartPage _start;

    /// <summary>
    /// What the window keeps for the next start
    /// </summary>
    private KeptWindow _kept;

    /// <summary>
    /// The storage to give back to the pages, <see langword="null"/> while the engine has it
    /// </summary>
    private string? _missing;

    /// <summary>
    /// The web view, <see langword="null"/> until the server answers
    /// </summary>
    private NativeWebView? _pages;

    #endregion

    #region Constructor

    /// <summary>
    /// Creates the window
    /// </summary>
    /// <param name="product">The product</param>
    /// <param name="settings">The environment and the addresses of the server</param>
    /// <param name="kept">What the last start kept</param>
    public ControllerWindow(DesktopProduct product, ServerSettings settings, KeptWindow kept)
    {
        this._settings = settings;
        this._missing = kept.Port == settings.AdminUrl.Port ? null : kept.Storage;
        this._kept = kept with { Port = settings.AdminUrl.Port };
        this._start = new StartPage(product.Name);

        this.Title = product.Name;
        this.Icon = new WindowIcon(AssetLoader.Open(DesktopApp.Asset("Assets/app-windows.ico")));
        this.MinWidth = SMALLEST_WIDTH;
        this.MinHeight = SMALLEST_HEIGHT;
        this.Width = kept.Bounds?.Width ?? FIRST_WIDTH;
        this.Height = kept.Bounds?.Height ?? FIRST_HEIGHT;
        this.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        if (kept.Bounds is WindowBounds bounds && this.Screens.All.Any(screen => CanBeMoved(bounds, screen)))
        {
            this.WindowStartupLocation = WindowStartupLocation.Manual;
            this.Position = new PixelPoint(bounds.X, bounds.Y);
        }
        if (kept.Maximized)
            this.WindowState = WindowState.Maximized;
        this.FollowTheme();
        this.ActualThemeVariantChanged += (_, _) => this.Paint();
        this.Paint();
        this.Content = new Panel { Children = { this._start } };
    }

    #endregion

    #region Public methods

    /// <summary>
    /// Shows the pages, once
    /// </summary>
    public void ShowPages()
    {
        if (this._pages is not null)
            return;
        if (OperatingSystem.IsWindows() && !WebViewAdapterInfo.GetAdapterInfo(WebViewAdapterType.WebView2).IsInstalled)
        {
            this.ShowProblem(Texts.Of(
                $"{this.Title} needs the Microsoft Edge WebView2 Runtime. Install it, then open {this.Title} again.",
                $"{this.Title} richiede Microsoft Edge WebView2 Runtime. Installalo, poi riapri {this.Title}."));
            return;
        }
        NativeWebView pages = new NativeWebView { AdapterPreference = [WebViewAdapterType.WebView2], IsVisible = false };
        this._pages = pages;
        pages.EnvironmentRequested += (_, environment) =>
        {
            if (environment is WindowsWebView2EnvironmentRequestedEventArgs windows)
                windows.UserDataFolder = Path.Combine(this._settings.DataDirectory, "webview");
        };
        pages.AdapterCreated += (_, _) =>
        {
            if (OperatingSystem.IsMacOS())
                PageKeys.GiveToPage(pages.TryGetPlatformHandle()!.Handle);
        };
        pages.NewWindowRequested += (_, link) =>
        {
            link.Handled = true;
            DesktopApp.OpenInBrowser(link.Request!);
        };
        pages.WebMessageReceived += (_, message) =>
        {
            this._kept = this._kept with { Storage = message.Body };
            this._kept.Write(this._settings.DataDirectory);
            this.FollowTheme();
        };
        pages.NavigationCompleted += async (_, _) => await this.PageLoadedAsync(pages);
        // The answer of the health is an empty page at the address of the pages, where their storage is given back
        pages.Source = this._missing is null ? this._settings.AdminUrl : this._settings.HealthUrl;
        ((Panel)this.Content!).Children.Add(pages);
    }

    /// <summary>
    /// Shows why the server does not run
    /// </summary>
    /// <param name="problem">Why, in the language of the system</param>
    public void ShowProblem(string problem)
    {
        if (this._pages is not null)
            ((Panel)this.Content!).Children.Remove(this._pages);
        this._start.ShowProblem(problem);
    }

    /// <summary>
    /// Brings the window in front of the others
    /// </summary>
    public void BringForward()
    {
        if (this.WindowState == WindowState.Minimized)
            this.WindowState = WindowState.Normal;
        this.Activate();
    }

    #endregion

    #region Protected methods

    /// <summary>
    /// Keeps the place and the size
    /// </summary>
    /// <param name="e">Why the window closes</param>
    protected override void OnClosing(WindowClosingEventArgs e)
    {
        this._kept = this._kept with { Maximized = this.WindowState == WindowState.Maximized };
        if (this.WindowState == WindowState.Normal)
            this._kept = this._kept with { Bounds = new WindowBounds(this.Position.X, this.Position.Y, this.ClientSize.Width, this.ClientSize.Height) };
        this._kept.Write(this._settings.DataDirectory);
        base.OnClosing(e);
    }

    #endregion

    #region Private methods

    /// <summary>
    /// Whether enough of the title bar is on a screen to move the window from there: half its height, for the width of
    /// <see cref="SMALLEST_GRIP"/>
    /// </summary>
    /// <param name="bounds">The place and the size of the window</param>
    /// <param name="screen">The screen</param>
    /// <returns>True when it is</returns>
    private static bool CanBeMoved(WindowBounds bounds, Screen screen)
    {
        PixelSize bar = PixelSize.FromSize(new Size(bounds.Width, TITLE_BAR), screen.Scaling);
        PixelRect shown = new PixelRect(new PixelPoint(bounds.X, bounds.Y), bar).Intersect(screen.WorkingArea);

        return shown.Width >= SMALLEST_GRIP * screen.Scaling && shown.Height >= bar.Height / 2;
    }

    /// <summary>
    /// Goes on from a page just loaded: from the empty one to the pages, once their storage is back, and from the first
    /// page to the window
    /// </summary>
    /// <param name="pages">The web view</param>
    private async Task PageLoadedAsync(NativeWebView pages)
    {
        if (this._missing is string storage)
        {
            this._missing = null;
            await pages.InvokeScript($"localStorage.clear(); for (const [name, value] of Object.entries({storage})) localStorage.setItem(name, value);");
            pages.Navigate(this._settings.AdminUrl);
            return;
        }
        await pages.InvokeScript(JOIN_WINDOW);
        if (!pages.IsVisible)
        {
            pages.IsVisible = true;
            this._start.IsVisible = false;
            pages.Focus();
        }
    }

    /// <summary>
    /// Gives the window the theme chosen in the pages, or the one of the system
    /// </summary>
    private void FollowTheme() => this.RequestedThemeVariant = this._kept.Theme switch
    {
        "light" => ThemeVariant.Light,
        "dark" => ThemeVariant.Dark,
        _ => ThemeVariant.Default,
    };

    /// <summary>
    /// Draws the window in the colours of its theme
    /// </summary>
    private void Paint()
    {
        bool dark = this.ActualThemeVariant == ThemeVariant.Dark;
        this.Background = StartPage.Brush(LuxColors.SurfaceBg, dark);
        this._start.Paint(dark);
    }

    #endregion

    #region Properties

    /// <summary>
    /// The commands of the text of the pages, <see langword="null"/> without pages
    /// </summary>
    public NativeWebViewCommandManager? Commands => this._pages?.TryGetCommandManager();

    #endregion
}
