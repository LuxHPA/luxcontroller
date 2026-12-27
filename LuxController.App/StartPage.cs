// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using LuxHPA.Desktop;
using LuxHPA.Design.Tokens;

namespace LuxController.App;

/// <summary>
/// What the window shows without its pages, drawn as they are: the name of the product with its server that starts, on
/// the loading thread, or why it does not run
/// </summary>
public sealed class StartPage : StackPanel
{
    #region Constants

    /// <summary>
    /// The width of the loading thread of a page
    /// </summary>
    private const double THREAD_WIDTH = 120;

    /// <summary>
    /// The width of the light that runs along the thread
    /// </summary>
    private const double LIGHT_WIDTH = THREAD_WIDTH * 0.4;

    /// <summary>
    /// The widest line of a problem
    /// </summary>
    private const double TEXT_WIDTH = 440;

    #endregion

    #region Fields

    /// <summary>
    /// The name of the product, as the title of a page
    /// </summary>
    private readonly TaperTitle _title;

    /// <summary>
    /// The loading thread
    /// </summary>
    private readonly Border _thread = new Border { Width = THREAD_WIDTH, Height = LuxShape.StrokeLight, ClipToBounds = true };

    /// <summary>
    /// The light of the thread
    /// </summary>
    private readonly Border _light = new Border { Width = LIGHT_WIDTH, HorizontalAlignment = HorizontalAlignment.Left };

    /// <summary>
    /// What happens
    /// </summary>
    private readonly TextBlock _status = new TextBlock
    {
        FontFamily = Font,
        FontSize = LuxType.Body.Size,
        LineHeight = LuxType.Body.LineHeight,
        MaxWidth = TEXT_WIDTH,
        TextAlignment = TextAlignment.Center,
        TextWrapping = TextWrapping.Wrap,
        HorizontalAlignment = HorizontalAlignment.Center,
    };

    #endregion

    #region Constructor

    /// <summary>
    /// Creates the page while the server starts
    /// </summary>
    /// <param name="name">The name of the product</param>
    public StartPage(string name)
    {
        this._title = new TaperTitle(name) { HorizontalAlignment = HorizontalAlignment.Center };
        this._status.Text = Texts.Starting;
        this._thread.Child = this._light;
        new Animation
        {
            Duration = LuxMotion.Loading.Duration,
            IterationCount = IterationCount.Infinite,
            Children =
            {
                Frame(0, -LIGHT_WIDTH),
                Frame(1, LIGHT_WIDTH * 2.5),
            },
        }.RunAsync(this._light);

        this.Spacing = LuxSpace.Space24;
        this.HorizontalAlignment = HorizontalAlignment.Center;
        this.VerticalAlignment = VerticalAlignment.Center;
        this.Margin = new Thickness(LuxSpace.Space24);
        this.Children.AddRange([this._title, this._thread, this._status]);
    }

    #endregion

    #region Public methods

    /// <summary>
    /// A colour of the design system as a brush
    /// </summary>
    /// <param name="color">The colour</param>
    /// <param name="dark">Whether the theme is dark</param>
    /// <returns>The brush</returns>
    public static IBrush Brush(LuxColor color, bool dark) => new SolidColorBrush(dark ? color.Dark : color.Light);

    /// <summary>
    /// Shows why the server does not run
    /// </summary>
    /// <param name="problem">Why, in the language of the system</param>
    public void ShowProblem(string problem)
    {
        this._thread.IsVisible = false;
        this._status.Text = problem;
        this.IsVisible = true;
    }

    /// <summary>
    /// Draws the page in the colours of a theme
    /// </summary>
    /// <param name="dark">Whether the theme is dark</param>
    public void Paint(bool dark)
    {
        this._title.Foreground = Brush(LuxColors.Text1, dark);
        this._status.Foreground = Brush(LuxColors.Text2, dark);
        this._thread.Background = Brush(LuxColors.Rule, dark);
        this._light.Background = Brush(LuxColors.Accent, dark);
    }

    #endregion

    #region Private methods

    /// <summary>
    /// A moment of the light on the thread
    /// </summary>
    /// <param name="cue">The part of the run already done, from 0 to 1</param>
    /// <param name="left">Where the light is</param>
    /// <returns>The moment</returns>
    private static KeyFrame Frame(double cue, double left) => new KeyFrame
    {
        Cue = new Cue(cue),
        Setters = { new Setter(TranslateTransform.XProperty, left) },
    };

    #endregion

    #region Properties

    /// <summary>
    /// The font of the design system
    /// </summary>
    public static FontFamily Font { get; } = new FontFamily($"{DesktopApp.Asset("Assets/Geist.ttf")}#Geist");

    #endregion
}
