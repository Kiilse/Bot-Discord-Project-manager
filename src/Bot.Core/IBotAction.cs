namespace Bot.Core;

/// <summary>One action with its parameters already validated. An instance cannot hold invalid parameters.</summary>
public interface IBotAction
{
    RiskLevel Risk { get; }

    /// <summary>Says what would change. Writes nothing.</summary>
    Task<Result<string>> PreviewAsync(IDiscordServer server, CancellationToken cancellationToken);

    /// <summary>Makes the change and says what was done. Running it twice changes nothing more.</summary>
    Task<Result<string>> ExecuteAsync(IDiscordServer server, CancellationToken cancellationToken);
}
