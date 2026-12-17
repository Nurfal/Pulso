using Pulso.Core.Spotify;
using Xunit;

namespace Pulso.Core.Tests;

public class SpotifyPkceTests
{
    [Fact]
    public void GeneratesVerifierChallengeAndState()
    {
        var pkce = SpotifyPkce.Generate();

        Assert.InRange(pkce.Verifier.Length, 43, 128);
        Assert.Equal(SpotifyPkce.CreateChallenge(pkce.Verifier), pkce.Challenge);
        Assert.NotEmpty(pkce.State);
    }

    [Fact]
    public void ChallengeUsesSha256()
    {
        const string verifier = "pulso-test-verifier";

        var challenge = SpotifyPkce.CreateChallenge(verifier);

        Assert.Equal(43, challenge.Length);
        Assert.DoesNotContain("=", challenge);
    }
}
