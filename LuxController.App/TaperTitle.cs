// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using LuxHPA.Design.Geometry;
using LuxHPA.Design.Tokens;
using System.Globalization;

namespace LuxController.App;

/// <summary>
/// A title of the design system, whose letters lose weight from the first to the last. A text of Avalonia takes the
/// widths of a variable font from the weight and the shapes from its regular instance, so the letters are drawn here
/// from their outlines
/// </summary>
public sealed class TaperTitle : Control
{
    #region Static fields

    /// <summary>
    /// The style of the title
    /// </summary>
    private static readonly LuxTypeStyle s_style = LuxType.Display;

    #endregion

    #region Fields

    /// <summary>
    /// The letters, each with its own weight
    /// </summary>
    private readonly List<(GlyphTypeface Face, ushort Glyph, double Left)> _letters = [];

    /// <summary>
    /// The pixels in a unit of the font
    /// </summary>
    private readonly double _scale;

    /// <summary>
    /// The line the letters stand on, from the top of the title
    /// </summary>
    private readonly double _baseline;

    /// <summary>
    /// The width of the title
    /// </summary>
    private readonly double _width;

    /// <summary>
    /// The colour of the letters
    /// </summary>
    private IBrush? _foreground;

    #endregion

    #region Constructor

    /// <summary>
    /// Creates the title
    /// </summary>
    /// <param name="text">The text</param>
    public TaperTitle(string text)
    {
        FontManager.Current.TryGetGlyphTypeface(new Typeface(StartPage.Font), out GlyphTypeface? regular);
        FontMetrics metrics = regular!.Metrics;
        this._scale = s_style.Size / metrics.DesignEmHeight;
        // The descent grows downwards and the ascent upwards, as negative: the line is centred in the height of the style
        this._baseline = (s_style.LineHeight - (metrics.Ascent + metrics.Descent) * this._scale) / 2;
        for (int index = 0; index < text.Length; index++)
        {
            GlyphTypeface face = regular.WithVariations(FontVariationSettings.Parse(
                string.Create(CultureInfo.InvariantCulture, $"wght={TaperWeights.Weight(index, text.Length):0}")));
            ushort glyph = face.CharacterToGlyphMap[text[index]];
            this._letters.Add((face, glyph, this._width));
            face.TryGetHorizontalGlyphAdvance(glyph, out ushort advance);
            this._width += advance * this._scale + s_style.TrackingEm * s_style.Size;
        }
    }

    #endregion

    #region Public methods

    /// <summary>
    /// Draws the letters
    /// </summary>
    /// <param name="context">Where they are drawn</param>
    public override void Render(DrawingContext context)
    {
        foreach ((GlyphTypeface face, ushort glyph, double left) in this._letters)
        {
            // The outlines grow upwards, the screen downwards
            using (context.PushTransform(new Matrix(this._scale, 0, 0, -this._scale, left, this._baseline)))
                context.DrawGeometry(this._foreground, null, face.GetGlyphOutline(glyph)!);
        }
    }

    #endregion

    #region Protected methods

    /// <summary>
    /// The size of the title, on one line
    /// </summary>
    /// <param name="availableSize">The space there is</param>
    /// <returns>The size</returns>
    protected override Size MeasureOverride(Size availableSize) => new Size(this._width, s_style.LineHeight);

    #endregion

    #region Properties

    /// <summary>
    /// The colour of the letters
    /// </summary>
    public IBrush? Foreground
    {
        get => this._foreground;
        set
        {
            this._foreground = value;
            this.InvalidateVisual();
        }
    }

    #endregion
}
