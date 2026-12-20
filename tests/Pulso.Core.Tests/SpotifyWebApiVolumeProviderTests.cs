using Pulso.Core.Audio;
using Pulso.Core.Spotify;
using Xunit;

namespace Pulso.Core.Tests;

public class SpotifyWebApiVolumeProviderTests
{
    [Fact]
    public async Task ReadsCurrentPlaybackVolume()
    {
        var handler = new StubHandler(
            new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"device":{"supports_volume":true,"volume_percent":73}}""")
            });
        var provider = CreateProvider(handler);

        var volume = await provider.GetVolumeAsync();

        Assert.Equal(0.73f, volume);
        Assert.Equal(HttpMethod.Get, handler.LastMethod);
        Assert.EndsWith("/v1/me/player", handler.LastUri);
    }

    [Fact]
    public async Task ReturnsUnavailableForUnsupportedDevice()
    {
        var handler = new StubHandler(
            new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"device":{"supports_volume":false,"volume_percent":73}}""")
            });
        var provider = CreateProvider(handler);

        var volume = await provider.GetVolumeAsync();

        Assert.Null(volume);
    }

    [Fact]
    public async Task DoesNotAuthenticateAutomaticallyWhenReadingVolume()
    {
        var handler = new StubHandler();
        var oauth = new StubOAuthService { IsAuthenticatedValue = false };
        var provider = new SpotifyWebApiVolumeProvider(
            oauth,
            new HttpClient(handler));

        var volume = await provider.GetVolumeAsync();

        Assert.Null(volume);
        Assert.Equal(0, oauth.AuthenticateCount);
        Assert.Equal(0, handler.RequestCount);
    }

    [Fact]
    public async Task SendsVolumePercentageToSpotify()
    {
        var handler = new StubHandler(
            new HttpResponseMessage(System.Net.HttpStatusCode.NoContent));
        var provider = CreateProvider(handler);

        await provider.SetVolumeAsync(0.42f);

        Assert.Equal(HttpMethod.Put, handler.LastMethod);
        Assert.Contains("volume_percent=42", handler.LastUri);
    }

    private static SpotifyWebApiVolumeProvider CreateProvider(StubHandler handler)
        => new(new StubOAuthService(), new HttpClient(handler));

    private sealed class StubOAuthService : ISpotifyOAuthService
    {
        public bool IsAuthenticatedValue { get; init; } = true;
        public int AuthenticateCount { get; private set; }
        public bool IsAuthenticated => IsAuthenticatedValue;
        public Task AuthenticateAsync(CancellationToken cancellationToken = default)
        {
            AuthenticateCount++;
            return Task.CompletedTask;
        }
        public Task<string> EnsureAccessTokenAsync(
            CancellationToken cancellationToken = default)
            => Task.FromResult("access-token");
    }

    private sealed class StubHandler(params HttpResponseMessage[] responses)
        : HttpMessageHandler
    {
        private readonly Queue<HttpResponseMessage> _responses = new(responses);

        public HttpMethod? LastMethod { get; private set; }
        public string? LastUri { get; private set; }
        public int RequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestCount++;
            LastMethod = request.Method;
            LastUri = request.RequestUri?.AbsoluteUri;
            return Task.FromResult(_responses.Dequeue());
        }
    }
}
