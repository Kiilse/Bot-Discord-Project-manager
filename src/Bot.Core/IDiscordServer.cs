namespace Bot.Core;

/// <summary>
/// What the actions need from the Discord server. The adapter turns Discord errors into failures,
/// with a message that contains no secret.
/// </summary>
public interface IDiscordServer
{
    Task<Result<IReadOnlyList<string>>> GetCategoryNamesAsync(CancellationToken cancellationToken);

    /// <summary>Returns the ID of the new category.</summary>
    Task<Result<ulong>> CreateCategoryAsync(string name, CancellationToken cancellationToken);
}
