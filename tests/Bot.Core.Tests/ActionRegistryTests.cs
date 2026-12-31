using System.Text.Json;
using Shouldly;
using Xunit;

namespace Bot.Core.Tests;

public class ActionRegistryTests
{
    [Fact]
    public void Known_action_with_valid_parameters_is_accepted()
    {
        var result = ActionRegistry.Create("create_category", Json("""{ "name": "🧠 PARTAGE" }"""));

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeOfType<CreateCategory>().Name.ShouldBe("🧠 PARTAGE");
    }

    [Theory]
    [InlineData("delete_category")]
    [InlineData("CREATE_CATEGORY")]
    [InlineData("create_category ")]
    [InlineData("")]
    public void Unknown_action_is_rejected(string action)
    {
        var result = ActionRegistry.Create(action, Json("""{ "name": "PARTAGE" }"""));

        result.IsSuccess.ShouldBeFalse();
        result.Error.ShouldBe("Action inconnue.");
    }

    [Theory]
    [InlineData("""{ "name": "PARTAGE", "position": 1 }""")]
    [InlineData("""{ "name": "PARTAGE", "risk": "ReadOnly" }""")]
    [InlineData("""{ "name": "PARTAGE", "name": "AUTRE" }""")]
    [InlineData("""{ "Name": "PARTAGE" }""")]
    [InlineData("""{ "name": null }""")]
    [InlineData("""{ "name": 12 }""")]
    [InlineData("""{ "name": "\ud800" }""")]
    [InlineData("{}")]
    [InlineData("[]")]
    [InlineData("null")]
    public void Parameters_that_do_not_match_exactly_are_rejected(string parameters)
    {
        ActionRegistry.Create("create_category", Json(parameters)).IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void Missing_parameters_are_rejected()
    {
        ActionRegistry.Create("create_category", default).IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void Invalid_name_from_a_request_is_rejected()
    {
        ActionRegistry.Create("create_category", Json("""{ "name": "" }""")).IsSuccess.ShouldBeFalse();
    }

    // Echoing agent text in an error would carry it into logs and Discord messages.
    [Fact]
    public void Errors_do_not_repeat_what_the_agent_wrote()
    {
        ActionRegistry.Create("@everyone", Json("{}")).Error.ShouldNotBeNull().ShouldNotContain("@everyone");
        ActionRegistry.Create("create_category", Json("""{ "@everyone": 1 }""")).Error.ShouldNotBeNull().ShouldNotContain("@everyone");
    }

    private static JsonElement Json(string text) => JsonDocument.Parse(text).RootElement;
}
