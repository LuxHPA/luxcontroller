// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using System.Net;

namespace LuxController.Server.Tests;

/// <summary>
/// The requests of this server: LuxDSP would take each one that passes as a request of the home network
/// </summary>
public sealed class AccessTests
{
    #region Public methods

    /// <summary>
    /// The pages, their files, the WebSocket of their circuits, the images and the health are served to the home network, and refused
    /// to a public address and through a proxy
    /// </summary>
    /// <param name="path">The address asked</param>
    /// <param name="served">The status for the home network; the images have no LuxDSP to come from, and the circuits take no plain request</param>
    [Theory]
    [InlineData("/", HttpStatusCode.OK)]
    [InlineData("/_content/LuxHPA.Design.Web/ui.css", HttpStatusCode.OK)]
    [InlineData("/api/health", HttpStatusCode.OK)]
    [InlineData("/_blazor", HttpStatusCode.BadRequest)]
    [InlineData("/images/cover?size=300", HttpStatusCode.ServiceUnavailable)]
    public async Task ServesTheHomeNetworkOnly(string path, HttpStatusCode served)
    {
        await using TestController controller = await TestController.StartAsync();

        Assert.Equal(served, await StatusAsync(controller, path, TestController.PeerHeader, "192.168.1.20"));
        Assert.Equal(HttpStatusCode.Forbidden, await StatusAsync(controller, path, TestController.PeerHeader, "8.8.8.8"));
        Assert.Equal(HttpStatusCode.Forbidden, await StatusAsync(controller, path, "X-Forwarded-For", "192.168.1.20"));
        Assert.Equal(HttpStatusCode.Forbidden, await StatusAsync(controller, path, "Forwarded", "for=192.168.1.20"));
    }

    /// <summary>
    /// A server for this computer alone answers to the names of this computer, so that a site whose name was given its
    /// address reaches neither the pages nor their WebSockets; one for the network answers to any name
    /// </summary>
    /// <param name="path">The address asked</param>
    /// <param name="served">The status of a request that is taken; the circuits have none by that id</param>
    [Theory]
    [InlineData("/", HttpStatusCode.OK)]
    [InlineData("/api/health", HttpStatusCode.OK)]
    [InlineData("/_blazor?id=none", HttpStatusCode.NotFound)]
    public async Task AnswersToItsOwnNames(string path, HttpStatusCode served)
    {
        await using TestController local = await TestController.StartAsync();
        await using TestController network = await TestController.StartAsync(bind: IPAddress.Any);

        foreach (string host in new[] { "127.0.0.1", "localhost", "[::1]" })
            Assert.Equal(served, await StatusAsync(local, path, "Host", $"{host}:{local.Http.BaseAddress!.Port}"));
        Assert.Equal(HttpStatusCode.BadRequest, await StatusAsync(local, path, "Host", $"rebound.example:{local.Http.BaseAddress!.Port}"));
        Assert.Equal(served, await StatusAsync(network, path, "Host", "music.example"));
    }

    #endregion

    #region Private methods

    /// <summary>
    /// The status of a request with a header
    /// </summary>
    /// <param name="controller">The server</param>
    /// <param name="path">The address asked</param>
    /// <param name="header">The name of the header</param>
    /// <param name="value">Its value</param>
    /// <returns>The status</returns>
    private static async Task<HttpStatusCode> StatusAsync(TestController controller, string path, string header, string value)
    {
        using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add(header, value);
        using HttpResponseMessage response = await controller.Http.SendAsync(request);
        return response.StatusCode;
    }

    #endregion
}
