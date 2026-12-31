using Shouldly;
using Xunit;

namespace Bot.Core.Tests;

public class CreateCategoryTests
{
    private readonly FakeDiscordServer server = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("A")]
    [InlineData("📌 ACCUEIL")]
    [InlineData("Équipe d'été")]
    public void Valid_name_is_accepted(string name)
    {
        CreateCategory.Create(name).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public void Name_can_have_100_characters_but_not_101()
    {
        CreateCategory.Create(new string('a', 100)).IsSuccess.ShouldBeTrue();
        CreateCategory.Create(new string('a', 101)).IsSuccess.ShouldBeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" PARTAGE")]
    [InlineData("PARTAGE ")]
    [InlineData("PAR\nTAGE")]
    [InlineData("PAR\u2028TAGE")]
    [InlineData("PAR\u200BTAGE")] // Zero-width space: looks identical to PARTAGE in the preview.
    [InlineData("PAR\u202ETAGE")] // Right-to-left override: the preview would show other text.
    public void Invalid_name_is_rejected(string name)
    {
        CreateCategory.Create(name).IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void Creating_a_category_is_a_write()
    {
        Valid("PARTAGE").Risk.ShouldBe(RiskLevel.Write);
    }

    [Fact]
    public async Task Preview_announces_the_creation_and_changes_nothing()
    {
        var preview = await Valid("PARTAGE").PreviewAsync(server, Token);

        preview.Value.ShouldBe("Créer la catégorie « PARTAGE ».");
        server.Categories.ShouldBeEmpty();
    }

    [Fact]
    public async Task Preview_says_when_there_is_nothing_to_do()
    {
        server.Categories.Add("PARTAGE");

        var preview = await Valid("PARTAGE").PreviewAsync(server, Token);

        preview.Value.ShouldBe("La catégorie « PARTAGE » existe déjà : aucun changement.");
    }

    [Fact]
    public async Task Running_twice_creates_one_category()
    {
        var action = Valid("PARTAGE");

        var first = await action.ExecuteAsync(server, Token);
        var second = await action.ExecuteAsync(server, Token);

        first.Value.ShouldBe("Catégorie « PARTAGE » créée (ID 42).");
        second.Value.ShouldBe("La catégorie « PARTAGE » existe déjà : aucun changement.");
        server.Categories.ShouldBe(["PARTAGE"]);
    }

    [Fact]
    public async Task Nothing_is_created_when_the_server_cannot_be_read()
    {
        server.ReadError = "Discord est indisponible.";

        var preview = await Valid("PARTAGE").PreviewAsync(server, Token);
        var execution = await Valid("PARTAGE").ExecuteAsync(server, Token);

        preview.Error.ShouldBe("Discord est indisponible.");
        execution.Error.ShouldBe("Discord est indisponible.");
        server.Categories.ShouldBeEmpty();
    }

    [Fact]
    public async Task A_refused_creation_is_reported_as_a_failure()
    {
        server.WriteError = "Permission manquante.";

        var execution = await Valid("PARTAGE").ExecuteAsync(server, Token);

        execution.IsSuccess.ShouldBeFalse();
        execution.Error.ShouldBe("Permission manquante.");
    }

    private static CreateCategory Valid(string name) => CreateCategory.Create(name).Value.ShouldNotBeNull();
}
