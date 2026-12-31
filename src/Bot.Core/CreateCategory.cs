using System.Text.Json;

namespace Bot.Core;

public sealed class CreateCategory : IBotAction
{
    private CreateCategory(string name) => Name = name;

    public string Name { get; }

    public RiskLevel Risk => RiskLevel.Write;

    public static Result<CreateCategory> Create(string name) =>
        DiscordName.FindError(name) is { } error
            ? Result<CreateCategory>.Failure($"Le nom de la catégorie {error}")
            : Result<CreateCategory>.Success(new CreateCategory(name));

    internal static Result<IBotAction> FromJson(JsonElement json)
    {
        if (json.ValueKind != JsonValueKind.Object)
        {
            return InvalidParameters;
        }

        Parameters parameters;
        try
        {
            parameters = json.Deserialize<Parameters>(StrictJson.Options)!;
        }
        catch (JsonException)
        {
            // The exception text is dropped on purpose: it can repeat what the agent wrote.
            return InvalidParameters;
        }

        var action = Create(parameters.Name);
        return action.IsSuccess
            ? Result<IBotAction>.Success(action.Value)
            : Result<IBotAction>.Failure(action.Error);
    }

    public async Task<Result<string>> PreviewAsync(IDiscordServer server, CancellationToken cancellationToken)
    {
        var categories = await server.GetCategoryNamesAsync(cancellationToken);
        if (!categories.IsSuccess)
        {
            return Result<string>.Failure(categories.Error);
        }

        return Result<string>.Success(categories.Value.Contains(Name)
            ? AlreadyExists
            : $"Créer la catégorie « {Name} ».");
    }

    public async Task<Result<string>> ExecuteAsync(IDiscordServer server, CancellationToken cancellationToken)
    {
        // Read again: the server may have changed since the preview.
        var categories = await server.GetCategoryNamesAsync(cancellationToken);
        if (!categories.IsSuccess)
        {
            return Result<string>.Failure(categories.Error);
        }

        if (categories.Value.Contains(Name))
        {
            return Result<string>.Success(AlreadyExists);
        }

        var created = await server.CreateCategoryAsync(Name, cancellationToken);
        return created.IsSuccess
            ? Result<string>.Success($"Catégorie « {Name} » créée (ID {created.Value}).")
            : Result<string>.Failure(created.Error);
    }

    private static Result<IBotAction> InvalidParameters =>
        Result<IBotAction>.Failure("Paramètres invalides : un seul champ texte est attendu, « name ».");

    private string AlreadyExists => $"La catégorie « {Name} » existe déjà : aucun changement.";

    private sealed record Parameters(string Name);
}
