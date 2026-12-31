using System.Text.Json;

namespace Bot.Core;

/// <summary>The allowlist: an action that is not listed here does not exist.</summary>
public static class ActionRegistry
{
    public static Result<IBotAction> Create(string action, JsonElement parameters) => action switch
    {
        "create_category" => CreateCategory.FromJson(parameters),
        _ => Result<IBotAction>.Failure("Action inconnue."),
    };
}
