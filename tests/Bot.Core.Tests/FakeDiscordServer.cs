namespace Bot.Core.Tests;

// A hand-written fake rather than a mock: running an action twice needs state that survives between calls.
internal sealed class FakeDiscordServer : IDiscordServer
{
    public List<string> Categories { get; } = [];

    public string? ReadError { get; set; }

    public string? WriteError { get; set; }

    public Task<Result<IReadOnlyList<string>>> GetCategoryNamesAsync(CancellationToken cancellationToken) =>
        Task.FromResult(ReadError is null
            ? Result<IReadOnlyList<string>>.Success([.. Categories])
            : Result<IReadOnlyList<string>>.Failure(ReadError));

    public Task<Result<ulong>> CreateCategoryAsync(string name, CancellationToken cancellationToken)
    {
        if (WriteError is not null)
        {
            return Task.FromResult(Result<ulong>.Failure(WriteError));
        }

        Categories.Add(name);
        return Task.FromResult(Result<ulong>.Success(42));
    }
}
