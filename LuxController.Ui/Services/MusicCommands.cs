// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxController.Ui.Localization;
using LuxHPA.Api;
using LuxHPA.Api.Client;
using LuxHPA.Api.Presentation;
using LuxHPA.Design.Web.Services;
using Microsoft.Extensions.Localization;

namespace LuxController.Ui.Services;

/// <summary>
/// Sends the commands of a browser to its player, and shows the failures
/// </summary>
/// <param name="session">What the browser commands</param>
/// <param name="toasts">Shows the failures</param>
/// <param name="texts">The texts</param>
public sealed class MusicCommands(BrowserSession session, Toasts toasts, IStringLocalizer<Strings> texts)
{
    #region Public methods

    /// <summary>
    /// Sends a command to the player chosen
    /// </summary>
    /// <param name="command">The command</param>
    /// <param name="failure">The key of the text of a failure</param>
    /// <returns>A task that completes when the player took the command or the failure is shown</returns>
    public async Task SendAsync(PlayerCommand command, string failure = "player.commandFailed")
    {
        string shown = texts[failure];

        try
        {
            // The player can leave the list between the drawing of a command and its press
            if (session.Client is MusicClient client && session.MusicPlayerId is string player)
            {
                await client.CommandAsync(player, command, CancellationToken.None);
                return;
            }
        }
        catch (Exception error)
        {
            if (!SessionClient.IsUnanswered(error))
                throw;
            shown = texts.Failure(shown, error);
        }
        await toasts.ErrorAsync(shown);
    }

    #endregion
}
