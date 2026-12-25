// Copyright (c) AI Stackprint contributors.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using System.Net;

using AiStackprint.Services;

using Xunit;

namespace AiStackprint.Core.Tests;

public sealed class WebImagesTests
{
    private sealed class Answer(Func<HttpRequestMessage, HttpResponseMessage> reply) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => Task.FromResult(reply(request));
    }

    [Fact]
    public async Task Only_https_addresses_off_this_computer_are_asked_once()
    {
        var asked = new List<string>();
        var before = WebImages.Http;
        WebImages.Http = new(new Answer(r =>
        {
            asked.Add(r.RequestUri!.AbsoluteUri);
            return new(HttpStatusCode.OK) { Content = new ByteArrayContent([1, 2]) };
        }));
        try
        {
            Assert.Null(await WebImages.Get("http://example.org/a.png"));
            Assert.Null(await WebImages.Get("https://localhost/a.png"));
            Assert.Equal([1, 2], await WebImages.Get("https://example.org/once.png"));
            Assert.Equal([1, 2], await WebImages.Get("https://example.org/once.png"));
            Assert.Equal(["https://example.org/once.png"], asked);
        }
        finally
        {
            WebImages.Http = before;
        }
    }
}
