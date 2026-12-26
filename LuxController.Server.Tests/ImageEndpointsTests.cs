// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxController.Server.Link;
using System.Net;

namespace LuxController.Server.Tests;

/// <summary>
/// The images the browsers ask of this server
/// </summary>
public sealed class ImageEndpointsTests
{
    #region Public methods

    /// <summary>
    /// The image comes with what the browser keeps it by, also on a session LuxDSP forgot, and the copy the browser holds
    /// is confirmed
    /// </summary>
    [Fact]
    public async Task PassesTheImageOn()
    {
        await using FakeLuxDsp luxDsp = await FakeLuxDsp.StartAsync();
        await using TestController controller = await TestController.StartAsync(luxDsp.Address);
        await TestController.UntilAsync(() => controller.Link.Current.State == LinkState.Open);
        luxDsp.Sessions.Clear();

        using HttpResponseMessage image = await controller.Http.GetAsync("/images/cover?size=300");
        Assert.Equal("cover 300", await image.Content.ReadAsStringAsync());
        Assert.Equal("image/png", image.Content.Headers.ContentType!.MediaType);
        Assert.Equal(FakeLuxDsp.ImageTag, image.Headers.ETag!.Tag);
        Assert.Equal(TimeSpan.FromDays(1), image.Headers.CacheControl!.MaxAge);

        using HttpRequestMessage again = new HttpRequestMessage(HttpMethod.Get, "/images/cover?size=300");
        again.Headers.Add("If-None-Match", FakeLuxDsp.ImageTag);
        using HttpResponseMessage held = await controller.Http.SendAsync(again);
        Assert.Equal(HttpStatusCode.NotModified, held.StatusCode);

        await luxDsp.DisposeAsync();
        using HttpResponseMessage lost = await controller.Http.GetAsync("/images/cover?size=300");
        Assert.Equal(HttpStatusCode.BadGateway, lost.StatusCode);
    }

    #endregion
}
