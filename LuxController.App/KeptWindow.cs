// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Text.Json;
using System.Text.Json.Serialization;

namespace LuxController.App;

/// <summary>
/// What the window keeps between two starts, in <c>window.json</c> of the data folder
/// </summary>
/// <param name="Port">The port of the pages</param>
public sealed record KeptWindow(int Port)
{
    #region Constants

    /// <summary>
    /// The file
    /// </summary>
    private const string FILE = "window.json";

    #endregion

    #region Public methods

    /// <summary>
    /// Reads what the last start kept
    /// </summary>
    /// <param name="folder">The data folder</param>
    /// <param name="port">The port of the first start</param>
    /// <returns>What it kept, or the port alone at the first start and with a file that is not JSON</returns>
    public static KeptWindow Read(string folder, int port)
    {
        string path = Path.Combine(folder, FILE);
        if (!File.Exists(path))
            return new KeptWindow(port);
        try
        {
            return JsonSerializer.Deserialize(File.ReadAllText(path), KeptWindowJson.Default.KeptWindow) ?? new KeptWindow(port);
        }
        catch (JsonException)
        {
            return new KeptWindow(port);
        }
    }

    /// <summary>
    /// Keeps it for the next start
    /// </summary>
    /// <param name="folder">The data folder</param>
    public void Write(string folder) =>
        File.WriteAllText(Path.Combine(folder, FILE), JsonSerializer.Serialize(this, KeptWindowJson.Default.KeptWindow));

    #endregion

    #region Properties

    /// <summary>
    /// The place and the size of the window when it is not maximized, <see langword="null"/> before the first start
    /// </summary>
    public WindowBounds? Bounds { get; init; }

    /// <summary>
    /// Whether the window is maximized
    /// </summary>
    public bool Maximized { get; init; }

    /// <summary>
    /// The local storage of the pages, a JSON object. The engine keeps it for the address of the pages, port included:
    /// a start on another port gives it back to them
    /// </summary>
    public string? Storage { get; init; }

    /// <summary>
    /// The theme chosen in the pages, light or dark, <see langword="null"/> while they follow the system. It is where
    /// <c>theme.js</c> of the design system keeps it
    /// </summary>
    [JsonIgnore]
    public string? Theme
    {
        get
        {
            if (this.Storage is null)
                return null;
            using JsonDocument storage = JsonDocument.Parse(this.Storage);
            if (!storage.RootElement.TryGetProperty("fluentui-blazor:theme-settings", out JsonElement kept))
                return null;
            using JsonDocument theme = JsonDocument.Parse(kept.GetString()!);
            return theme.RootElement.TryGetProperty("mode", out JsonElement mode) ? mode.GetString() : null;
        }
    }

    #endregion
}

/// <summary>
/// The place and the size of a window
/// </summary>
/// <param name="X">The left edge, in the pixels of the screens</param>
/// <param name="Y">The top edge, in the pixels of the screens</param>
/// <param name="Width">The width of the content</param>
/// <param name="Height">The height of the content</param>
public sealed record WindowBounds(int X, int Y, double Width, double Height);

/// <summary>
/// The JSON of what the window keeps
/// </summary>
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(KeptWindow))]
internal sealed partial class KeptWindowJson : JsonSerializerContext;
