// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxController.Server.Link;
using LuxHPA.Api.Client;

namespace LuxController.Server.Images;

/// <summary>
/// The images of the music server, which the browsers ask of this server and LuxDSP scales and keeps
/// </summary>
public static class ImageEndpoints
{
    #region Static fields

    /// <summary>
    /// What of the answer of LuxDSP reaches the browser: the image and how long the browser keeps it
    /// </summary>
    private static readonly string[] s_headers = ["Content-Type", "Content-Length", "ETag", "Cache-Control"];

    #endregion

    #region Public methods

    /// <summary>
    /// Maps the route of the images
    /// </summary>
    /// <param name="endpoints">The routes of the server</param>
    public static void Map(IEndpointRouteBuilder endpoints) => endpoints.MapGet("/images/{key}", ForwardAsync);

    #endregion

    #region Private methods

    /// <summary>
    /// Passes on the image of LuxDSP, or 304 for the copy the browser holds; a failure keeps the status of LuxDSP, and is
    /// 503 without a LuxDSP and 502 for one that does not answer
    /// </summary>
    /// <param name="key">The key of the image</param>
    /// <param name="size">The side in pixels of the square the image fits</param>
    /// <param name="link">The link to LuxDSP</param>
    /// <param name="http">The request</param>
    /// <returns>A task that completes with the image</returns>
    private static async Task ForwardAsync(string key, int size, LuxDspLink link, HttpContext http)
    {
        if (link.Current.Client is not LuxDspClient client)
        {
            http.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            return;
        }

        HttpResponseMessage answer;
        try
        {
            answer = await client.ImageAsync(key, size, http.Request.Headers.IfNoneMatch, http.RequestAborted);
        }
        catch (Exception error)
        {
            if (!SessionClient.IsUnanswered(error) || http.RequestAborted.IsCancellationRequested)
                throw;
            http.Response.StatusCode = StatusCodes.Status502BadGateway;
            return;
        }
        using (answer)
        {
            http.Response.StatusCode = (int)answer.StatusCode;
            if (!answer.IsSuccessStatusCode && http.Response.StatusCode != StatusCodes.Status304NotModified)
                return;
            foreach (string header in s_headers)
            {
                if (answer.Headers.NonValidated.TryGetValues(header, out System.Net.Http.Headers.HeaderStringValues values)
                    || answer.Content.Headers.NonValidated.TryGetValues(header, out values))
                    http.Response.Headers[header] = values.ToString();
            }
            if (answer.IsSuccessStatusCode)
                await answer.Content.CopyToAsync(http.Response.Body, http.RequestAborted);
        }
    }

    #endregion
}
