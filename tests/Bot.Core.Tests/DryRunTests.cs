using Shouldly;
using Xunit;

namespace Bot.Core.Tests;

public class DryRunTests
{
    private readonly FakeDiscordServer server = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static ServerConfig Config => new([new("A", "Un", []), new("B", "Deux", [])]);

    [Fact]
    public async Task Each_category_is_previewed_and_nothing_is_written()
    {
        server.Categories.Add("Un");

        var lines = await DryRun.RunAsync(Config, server, Token);

        lines.Value.ShouldBe([
            "La catégorie « Un » existe déjà : aucun changement.",
            "Créer la catégorie « Deux ».",
        ]);
        server.Categories.ShouldBe(["Un"]);
    }

    [Fact]
    public async Task Differences_with_the_config_are_reported()
    {
        server.Categories.AddRange(["Un", "Un", "Deux", "Salons textuels"]);

        var lines = await DryRun.RunAsync(Config, server, Token);

        lines.Value.ShouldNotBeNull().Skip(2).ShouldBe([
            "Attention : la catégorie « Un » existe en 2 exemplaires sur le serveur.",
            "Attention : la catégorie « Salons textuels » est absente de la configuration. Elle ne sera pas modifiée.",
        ]);
    }

    [Fact]
    public async Task A_read_error_stops_the_dry_run()
    {
        server.ReadError = "Discord est indisponible.";

        var lines = await DryRun.RunAsync(Config, server, Token);

        lines.Error.ShouldBe("Discord est indisponible.");
    }

    [Fact]
    public async Task An_invalid_name_stops_the_dry_run()
    {
        var lines = await DryRun.RunAsync(new([new("A", " Un", [])]), server, Token);

        lines.IsSuccess.ShouldBeFalse();
    }
}
