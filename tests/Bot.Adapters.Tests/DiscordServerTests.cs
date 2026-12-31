using System.Net;
using System.Text;
using Shouldly;
using Xunit;

namespace Bot.Adapters.Tests;

public class DiscordServerTests
{
    // Built at run time: a literal would look like a real token to the secret scan.
    private static readonly string FakeToken =
        Convert.ToBase64String(Encoding.UTF8.GetBytes("123456789012345678")) + ".fake00." + new string('x', 38);

    private readonly FakeRestClient discord = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Only_categories_are_returned_and_only_reads_are_sent()
    {
        discord.Channels = """
            [
              { "id": "1", "type": 4, "name": "📌 ACCUEIL", "position": 0, "permission_overwrites": [] },
              { "id": "2", "type": 0, "name": "general", "position": 1, "permission_overwrites": [] }
            ]
            """;

        await using var server = (await ConnectAsync(FakeToken)).Value.ShouldNotBeNull();
        var categories = await server.GetCategoryNamesAsync(Token);

        server.Name.ShouldBe("Test");
        categories.Value.ShouldBe(["📌 ACCUEIL"]);
        discord.Requests.ShouldNotBeEmpty();
        discord.Requests.ShouldAllBe(r => r.StartsWith("GET "));
    }

    [Fact]
    public async Task Server_without_Community_is_refused()
    {
        discord.Features = "";

        (await ConnectAsync(FakeToken)).Error.ShouldNotBeNull().ShouldContain("Community");
    }

    [Fact]
    public async Task Unknown_server_is_refused()
    {
        discord.ServerStatus = HttpStatusCode.NotFound;

        (await ConnectAsync(FakeToken)).Error.ShouldNotBeNull().ShouldContain("DISCORD_SERVER_ID");
    }

    [Fact]
    public async Task Refused_token_is_reported_without_the_token()
    {
        discord.LoginStatus = HttpStatusCode.Unauthorized;

        var error = (await ConnectAsync(FakeToken)).Error.ShouldNotBeNull();

        error.ShouldContain("DISCORD_BOT_TOKEN");
        error.ShouldNotContain(FakeToken);
    }

    // .NET repeats the value of an invalid header in its exception, so these must be stopped before any request.
    [Theory]
    [InlineData("")]
    [InlineData("secret")]
    [InlineData("\n")]
    [InlineData("\u0001")]
    [InlineData("é")]
    public async Task Malformed_token_is_refused_before_any_request_and_not_repeated(string suffix)
    {
        var token = suffix.Length is 1 ? FakeToken + suffix : suffix;

        var error = (await ConnectAsync(token)).Error.ShouldNotBeNull();

        error.ShouldContain("DISCORD_BOT_TOKEN");
        error.ShouldNotContain("secret");
        error.ShouldNotContain(FakeToken);
        discord.Requests.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden, "403")]
    [InlineData(HttpStatusCode.InternalServerError, "500")]
    [InlineData(HttpStatusCode.BadGateway, "502")]
    public async Task Discord_error_becomes_a_failure(HttpStatusCode status, string expected)
    {
        await using var server = (await ConnectAsync(FakeToken)).Value.ShouldNotBeNull();
        discord.ChannelsStatus = status;

        (await server.GetCategoryNamesAsync(Token)).Error.ShouldNotBeNull().ShouldContain(expected);
    }

    [Fact]
    public async Task Network_error_becomes_a_failure_without_its_details()
    {
        discord.NetworkError = new HttpRequestException("detail " + FakeToken);

        var error = (await ConnectAsync(FakeToken)).Error.ShouldNotBeNull();

        error.ShouldBe("Discord est injoignable. Vérifiez la connexion réseau.");
    }

    [Fact]
    public async Task Writing_is_not_available_yet()
    {
        await using var server = (await ConnectAsync(FakeToken)).Value.ShouldNotBeNull();

        (await server.CreateCategoryAsync("Un", Token)).IsSuccess.ShouldBeFalse();
    }

    private Task<Bot.Core.Result<DiscordServer>> ConnectAsync(string token) =>
        DiscordServer.ConnectAsync(token, FakeRestClient.ServerId, _ => discord, Token);
}
