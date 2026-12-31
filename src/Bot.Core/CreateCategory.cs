using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Bot.Core;

public sealed class CreateCategory : IBotAction
{
    private const int MaxNameLength = 100;

    // Strict rejects unknown fields, duplicate fields, missing fields and nulls.
    private static readonly JsonSerializerOptions StrictJson = new(JsonSerializerOptions.Strict)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private CreateCategory(string name) => Name = name;

    public string Name { get; }

    public RiskLevel Risk => RiskLevel.Write;

    public static Result<CreateCategory> Create(string name)
    {
        if (name.Length is 0 or > MaxNameLength)
        {
            return Result<CreateCategory>.Failure($"Le nom de la catégorie doit faire entre 1 et {MaxNameLength} caractères.");
        }

        // With spaces around it, the name could differ from the one Discord stores, and the next run would create a duplicate.
        if (name != name.Trim())
        {
            return Result<CreateCategory>.Failure("Le nom de la catégorie ne doit pas commencer ni finir par une espace.");
        }

        if (name.EnumerateRunes().Any(IsInvisible))
        {
            return Result<CreateCategory>.Failure("Le nom de la catégorie contient un caractère invisible interdit.");
        }

        return Result<CreateCategory>.Success(new CreateCategory(name));
    }

    internal static Result<IBotAction> FromJson(JsonElement json)
    {
        if (json.ValueKind != JsonValueKind.Object)
        {
            return InvalidParameters;
        }

        Parameters parameters;
        try
        {
            parameters = json.Deserialize<Parameters>(StrictJson)!;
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

    // These characters can make the approver read something else than what will be created.
    private static bool IsInvisible(Rune character) => Rune.GetUnicodeCategory(character)
        is UnicodeCategory.Control
        or UnicodeCategory.Format
        or UnicodeCategory.LineSeparator
        or UnicodeCategory.ParagraphSeparator;

    private sealed record Parameters(string Name);
}
