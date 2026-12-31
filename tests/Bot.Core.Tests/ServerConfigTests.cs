using Shouldly;
using Xunit;

namespace Bot.Core.Tests;

public class ServerConfigTests
{
    [Fact]
    public async Task The_real_config_file_is_valid()
    {
        var json = await File.ReadAllTextAsync(
            RepositoryFiles.PathTo("src", "Bot.Setup", "server.json"),
            TestContext.Current.CancellationToken);

        var config = ServerConfig.Parse(json).Value.ShouldNotBeNull();

        config.Categories.Select(c => c.Key).ShouldBe(["ACCUEIL", "QUOTIDIEN", "PARTAGE", "LOGGER", "VOCAL"]);
        var channels = config.Categories.SelectMany(c => c.Channels).ToList();
        channels.Count.ShouldBe(10);
        channels.Where(c => c.ReadOnly).Select(c => c.Name).ShouldBe(["lisez-moi", "annonces", "alertes", "github"]);
        channels.Single(c => c.Name == "projets").Tags.Count.ShouldBe(6);
        channels.Single(c => c.Name == "ressources").Tags.Count.ShouldBe(7);
        channels.Single(c => c.Type == ChannelType.Voice).Name.ShouldBe("Travail en commun");
    }

    // A typo must never leave a channel open to everyone.
    [Theory]
    [InlineData("""{ "name": "annonces", "type": "text", "readOnli": true }""", "$.categories[0].channels[0].readOnli")]
    [InlineData("""{ "name": "annonces", "type": "text", "readOnly": "yes" }""", "readOnly")]
    [InlineData("""{ "name": "annonces", "type": "text", "readOnly": true, "readOnly": false }""", "readOnly")]
    [InlineData("""{ "name": "annonces" }""", "type")]
    [InlineData("""{ "name": null, "type": "text" }""", "name")]
    [InlineData("""{ "name": "annonces", "type": "stage" }""", "type")]
    [InlineData("""{ "name": "annonces", "type": 0 }""", "type")]
    [InlineData("""{ "name": "annonces", "type": "voice, forum" }""", "type")]
    [InlineData("""{ "name": "annonces", "type": "text, forum" }""", "type")]
    [InlineData("""{ "name": "annonces", "type": "forum", "tags": null }""", "tags")]
    [InlineData("""{ "name": "annonces", "type": "forum", "tags": [null] }""", "tags[0]")]
    [InlineData("null", "categories[0].channels[0]")]
    public void Channel_that_does_not_match_the_format_is_rejected(string channel, string field)
    {
        ErrorOf(WithChannels(channel)).ShouldContain(field);
    }

    [Theory]
    [InlineData("", "JSON")]
    [InlineData("null", "JSON")]
    [InlineData("{}", "categories")]
    [InlineData("""{ "categories": [] }""", "categories")]
    [InlineData("""{ "categories": [null] }""", "categories[0]")]
    [InlineData("""{ "categories": [], "server": 1 }""", "server")]
    public void File_that_does_not_match_the_format_is_rejected(string json, string field)
    {
        ErrorOf(json).ShouldContain(field);
    }

    [Theory]
    [InlineData("Annonces")]
    [InlineData("check in")]
    [InlineData("annonces!")]
    [InlineData("")]
    public void Text_or_forum_name_that_Discord_would_rewrite_is_rejected(string name)
    {
        ErrorOf(WithChannels($$"""{ "name": "{{name}}", "type": "text" }""")).ShouldContain("categories[0].channels[0].name");
        ErrorOf(WithChannels($$"""{ "name": "{{name}}", "type": "forum" }""")).ShouldContain("categories[0].channels[0].name");
    }

    [Theory]
    [InlineData("équipe_2", "text")]
    [InlineData("Travail en commun", "voice")]
    public void Valid_channel_name_is_accepted(string name, string type)
    {
        ServerConfig.Parse(WithChannels($$"""{ "name": "{{name}}", "type": "{{type}}" }""")).Error.ShouldBeNull();
    }

    [Fact]
    public void Names_that_are_too_long_are_rejected()
    {
        var name = new string('a', 101);
        var tag = new string('a', 21);

        ErrorOf(WithChannels($$"""{ "name": "{{name}}", "type": "text" }""")).ShouldContain("channels[0].name");
        ErrorOf(WithChannels($$"""{ "name": "f", "type": "forum", "tags": ["{{tag}}"] }""")).ShouldContain("channels[0].tags[0]");
        ErrorOf(WithCategories(Category("A", name))).ShouldContain("categories[0].name");
    }

    [Fact]
    public void A_forum_can_have_20_tags_but_not_21()
    {
        ServerConfig.Parse(WithChannels(Forum(20))).Error.ShouldBeNull();
        ErrorOf(WithChannels(Forum(21))).ShouldContain("categories[0].channels[0].tags");

        static string Forum(int count) =>
            $$"""{ "name": "f", "type": "forum", "tags": [{{string.Join(",", Enumerable.Range(1, count).Select(i => $"\"tag {i}\""))}}] }""";
    }

    [Fact]
    public void Options_that_would_have_no_effect_are_rejected()
    {
        ErrorOf(WithChannels("""{ "name": "a", "type": "text", "tags": ["x"] }""")).ShouldContain("channels[0].tags");
        ErrorOf(WithChannels("""{ "name": "a", "type": "voice", "readOnly": true }""")).ShouldContain("channels[0].readOnly");
        ErrorOf(WithChannels("""{ "name": "a", "type": "forum", "readOnly": true }""")).ShouldContain("channels[0].readOnly");
    }

    [Fact]
    public void Duplicates_are_rejected()
    {
        ErrorOf(WithCategories(Category("A", "Un"), Category("A", "Deux"))).ShouldContain("categories[1].key");
        ErrorOf(WithCategories(Category("A", "Un"), Category("B", "UN"))).ShouldContain("categories[1].name");
        ErrorOf(WithChannels("""{ "name": "f", "type": "forum", "tags": ["idée", "Idée"] }""")).ShouldContain("channels[0].tags[1]");
        ErrorOf(WithCategories(
            Category("A", "Un", """{ "name": "general", "type": "text" }"""),
            Category("B", "Deux", """{ "name": "general", "type": "text" }"""))).ShouldContain("categories[1].channels[0].name");
    }

    [Theory]
    [InlineData("")]
    [InlineData("partage")]
    [InlineData("MON PARTAGE")]
    [InlineData("🧠")]
    public void Invalid_key_is_rejected(string key)
    {
        ErrorOf(WithCategories(Category(key, "Un"))).ShouldContain("categories[0].key");
    }

    [Fact]
    public void All_the_rule_errors_are_reported_together()
    {
        var error = ErrorOf(WithCategories(Category("a", "", """{ "name": "A", "type": "text" }""")));

        error.ShouldContain("categories[0].key");
        error.ShouldContain("categories[0].name");
        error.ShouldContain("categories[0].channels[0].name");
    }

    private static string ErrorOf(string json) => ServerConfig.Parse(json).Error.ShouldNotBeNull();

    private static string WithChannels(params string[] channels) => WithCategories(Category("A", "A", channels));

    private static string WithCategories(params string[] categories) =>
        $$"""{ "categories": [{{string.Join(",", categories)}}] }""";

    private static string Category(string key, string name, params string[] channels) =>
        $$"""{ "key": "{{key}}", "name": "{{name}}", "channels": [{{string.Join(",", channels)}}] }""";
}
