namespace Bot.Core;

/// <summary>Says what applying the config would do. Writes nothing.</summary>
public static class DryRun
{
    public static async Task<Result<IReadOnlyList<string>>> RunAsync(
        ServerConfig config, IDiscordServer server, CancellationToken cancellationToken)
    {
        var lines = new List<string>();

        foreach (var category in config.Categories)
        {
            var action = CreateCategory.Create(category.Name);
            if (!action.IsSuccess)
            {
                return Result<IReadOnlyList<string>>.Failure(action.Error);
            }

            var preview = await action.Value.PreviewAsync(server, cancellationToken);
            if (!preview.IsSuccess)
            {
                return Result<IReadOnlyList<string>>.Failure(preview.Error);
            }

            lines.Add(preview.Value);
        }

        var existing = await server.GetCategoryNamesAsync(cancellationToken);
        if (!existing.IsSuccess)
        {
            return Result<IReadOnlyList<string>>.Failure(existing.Error);
        }

        foreach (var (name, count) in existing.Value.CountBy(name => name))
        {
            if (!config.Categories.Any(c => c.Name == name))
            {
                lines.Add($"Attention : la catégorie « {name} » est absente de la configuration. Elle ne sera pas modifiée.");
            }
            else if (count > 1)
            {
                lines.Add($"Attention : la catégorie « {name} » existe en {count} exemplaires sur le serveur.");
            }
        }

        return Result<IReadOnlyList<string>>.Success(lines);
    }
}
