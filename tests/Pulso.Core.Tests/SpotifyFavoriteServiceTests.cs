using Pulso.Core.Models;
using Pulso.Core.Logging;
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

    [Fact]
    public async Task InvalidDjTransitionReturnsNeutralWithoutHttp()
    {
        var handler = new StubHandler();
        var logger = new StubLogger();
        var oauth = new StubOAuthService();
        var service = CreateService(handler, logger, oauth);

        var result = await service.IsFavoriteAsync(new TrackInfo
        {
            Title = "A continuación",
            Artist = "DJ Fabi"
        });

        Assert.False(result);
        Assert.Equal(0, handler.RequestCount);
        Assert.Equal(0, oauth.EnsureCount);
        Assert.Contains("not resolvable", logger.LastWarning);
    }

    private static SpotifyFavoriteService CreateService(
        StubHandler handler,
        ILoggingService? logger = null,
        StubOAuthService? oauth = null)
        => new(oauth ?? new StubOAuthService(), new HttpClient(handler), logger);

    private static TrackInfo CreateTrack()
        => new()
        {
            Title = "Test",
            Artist = "Artist",
            SpotifyTrackId = "track-id"
        };

    private sealed class StubOAuthService : ISpotifyOAuthService
    {
        public int EnsureCount { get; private set; }
        public bool IsAuthenticated => true;
        public Task AuthenticateAsync(CancellationToken cancellationToken = default)
            => Task.CompletedTask;
        public Task<string> EnsureAccessTokenAsync(
            CancellationToken cancellationToken = default)
        {
            EnsureCount++;
            return Task.FromResult("access-token");
        }
    }

    private sealed class StubHandler(params HttpResponseMessage[] responses)
        : HttpMessageHandler
    {
        private readonly Queue<HttpResponseMessage> _responses = new(responses);

        public HttpMethod? RequestMethod { get; private set; }
        public HttpMethod? LastRequestMethod { get; private set; }
        public string? RequestUri { get; private set; }
        public string? LastRequestUri { get; private set; }
        public int RequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestCount++;
            RequestMethod ??= request.Method;
            LastRequestMethod = request.Method;
            RequestUri ??= request.RequestUri?.AbsoluteUri;
            LastRequestUri = request.RequestUri?.AbsoluteUri;
            return Task.FromResult(_responses.Dequeue());
        }
    }

    private sealed class StubLogger : ILoggingService
    {
        public string? LastWarning { get; private set; }
        public void LogInformation(string message) { }
        public void LogWarning(string message) => LastWarning = message;
        public void LogError(string message, Exception? exception = null) { }
    }
}
