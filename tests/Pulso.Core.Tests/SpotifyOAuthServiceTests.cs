using Pulso.Core.Spotify;
using Xunit;

namespace Pulso.Core.Tests;

public class SpotifyOAuthServiceTests
{
    [Fact]
    public async Task RefreshesExpiredAccessToken()
    {
        var store = new StubTokenStore(
            new SpotifyTokenData(
                "expired",
                "refresh-token",
                DateTimeOffset.UtcNow.AddMinutes(-1))
            {
                GrantedScopes =
                [
                    "user-library-read",
                    "user-library-modify",
                    "user-read-playback-state",
                    "user-modify-playback-state"
                ]
            });
        var handler = new TokenHandler();
        var service = new SpotifyOAuthService(
            "client-id",
            new HttpClient(handler),
            store,
            (_, _) => throw new InvalidOperationException("Browser should not open."));

        var token = await service.EnsureAccessTokenAsync();

        Assert.Equal("new-access", token);
        Assert.Equal("refresh-token", store.Saved?.RefreshToken);
        Assert.Contains("refresh_token=refresh-token", handler.RequestBody);
    }

    [Fact]
    public void OldTokenWithoutPlaybackScopesIsNotAuthenticated()
    {
        var store = new StubTokenStore(new SpotifyTokenData(
            "access",
            "refresh",
            DateTimeOffset.UtcNow.AddHours(1)));
        var service = new SpotifyOAuthService(
            "client-id",
            new HttpClient(new TokenHandler()),
            store,
            (_, _) => throw new InvalidOperationException("Browser should not open."));

        Assert.False(service.IsAuthenticated);
    }

    private sealed class StubTokenStore(SpotifyTokenData token) : ISpotifyTokenStore
    {
        public SpotifyTokenData? Saved { get; private set; }
        public SpotifyTokenData? Load() => token;
        public void Save(SpotifyTokenData value) => Saved = value;
        public void Clear() { }
    }

    private sealed class TokenHandler : HttpMessageHandler
    {
        public string? RequestBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestBody = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"access_token":"new-access","expires_in":3600}""")
            };
        }
    }
}
