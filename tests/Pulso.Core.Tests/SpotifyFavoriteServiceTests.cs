using Pulso.Core.Models;
using Pulso.Core.Spotify;
using Xunit;

namespace Pulso.Core.Tests;

public class SpotifyFavoriteServiceTests
{
    [Fact]
    public async Task ReturnsFavoriteStateFromSpotify()
    {
        var handler = new StubHandler(
            new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent("[true]")
            });
        var service = CreateService(handler);

        var result = await service.IsFavoriteAsync(CreateTrack());

        Assert.True(result);
        Assert.Equal(HttpMethod.Get, handler.RequestMethod);
        Assert.Contains("/me/library/contains", handler.RequestUri);
        Assert.Contains("spotify%3Atrack%3Atrack-id", handler.RequestUri);
    }

    [Fact]
    public async Task TogglesFavoriteWithPut()
    {
        var handler = new StubHandler(
            new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent("[false]")
            },
            new HttpResponseMessage(System.Net.HttpStatusCode.OK));
        var service = CreateService(handler);

        var result = await service.ToggleFavoriteAsync(CreateTrack());

        Assert.True(result);
        Assert.Equal(HttpMethod.Put, handler.LastRequestMethod);
        Assert.Contains("/me/library", handler.LastRequestUri);
        Assert.Contains("spotify%3Atrack%3Atrack-id", handler.LastRequestUri);
    }

    private static SpotifyFavoriteService CreateService(StubHandler handler)
        => new(new StubOAuthService(), new HttpClient(handler));

    private static TrackInfo CreateTrack()
        => new()
        {
            Title = "Test",
            Artist = "Artist",
            SpotifyTrackId = "track-id"
        };

    private sealed class StubOAuthService : ISpotifyOAuthService
    {
        public bool IsAuthenticated => true;
        public Task AuthenticateAsync(CancellationToken cancellationToken = default)
            => Task.CompletedTask;
        public Task<string> EnsureAccessTokenAsync(
            CancellationToken cancellationToken = default)
            => Task.FromResult("access-token");
    }

    private sealed class StubHandler(params HttpResponseMessage[] responses)
        : HttpMessageHandler
    {
        private readonly Queue<HttpResponseMessage> _responses = new(responses);

        public HttpMethod? RequestMethod { get; private set; }
        public HttpMethod? LastRequestMethod { get; private set; }
        public string? RequestUri { get; private set; }
        public string? LastRequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestMethod ??= request.Method;
            LastRequestMethod = request.Method;
            RequestUri ??= request.RequestUri?.AbsoluteUri;
            LastRequestUri = request.RequestUri?.AbsoluteUri;
            return Task.FromResult(_responses.Dequeue());
        }
    }
}
