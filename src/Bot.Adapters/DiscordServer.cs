using System.Net;
using Bot.Core;
using Discord;
using Discord.Net;
using Discord.Net.Rest;
using Discord.Rest;

namespace Bot.Adapters;

/// <summary>The Discord server, reached with plain HTTP calls: no gateway connection, so no intent.</summary>
public sealed class DiscordServer : IDiscordServer, IAsyncDisposable
{
    private static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(30);

    private readonly DiscordRestClient client;
    private readonly RestGuild guild;

    private DiscordServer(DiscordRestClient client, RestGuild guild)
    {
        this.client = client;
        this.guild = guild;
    }

    public string Name => guild.Name;

    public static Task<Result<DiscordServer>> ConnectAsync(string token, ulong serverId, CancellationToken cancellationToken) =>
        ConnectAsync(token, serverId, DefaultRestClientProvider.Instance, cancellationToken);

    internal static async Task<Result<DiscordServer>> ConnectAsync(
        string token, ulong serverId, RestClientProvider http, CancellationToken cancellationToken)
    {
        if (!IsWellFormed(token))
        {
            return Result<DiscordServer>.Failure("Le token du bot est mal formé. Vérifiez DISCORD_BOT_TOKEN.");
        }

        var client = new DiscordRestClient(new DiscordRestConfig { RestClientProvider = http });
        var guild = await ReadAsync(
            async () =>
            {
                await client.LoginAsync(TokenType.Bot, token);
                return CheckGuild(await client.GetGuildAsync(serverId, OneTry(cancellationToken)));
            },
            cancellationToken);

        if (!guild.IsSuccess)
        {
            await client.DisposeAsync();
            return Result<DiscordServer>.Failure(guild.Error);
        }

        return Result<DiscordServer>.Success(new DiscordServer(client, guild.Value));
    }

    public Task<Result<IReadOnlyList<string>>> GetCategoryNamesAsync(CancellationToken cancellationToken) =>
        ReadAsync(
            async () =>
            {
                var categories = await guild.GetCategoryChannelsAsync(OneTry(cancellationToken));
                return Result<IReadOnlyList<string>>.Success([.. categories.Select(c => c.Name)]);
            },
            cancellationToken);

    // Writing comes with --apply, in its own ticket. Until then this must fail, not pretend.
    public Task<Result<ulong>> CreateCategoryAsync(string name, CancellationToken cancellationToken) =>
        Task.FromResult(Result<ulong>.Failure("L'écriture sur Discord n'est pas encore disponible."));

    public ValueTask DisposeAsync() => client.DisposeAsync();

    // .NET repeats the value of an invalid HTTP header in its exception. Checking first keeps the token out of errors.
    private static bool IsWellFormed(string token)
    {
        if (!token.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_'))
        {
            return false;
        }

        try
        {
            TokenUtils.ValidateToken(TokenType.Bot, token);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static Result<RestGuild> CheckGuild(RestGuild? guild)
    {
        if (guild is null)
        {
            return Result<RestGuild>.Failure("Serveur introuvable. Vérifiez DISCORD_SERVER_ID et que le bot est invité sur ce serveur.");
        }

        return guild.Features.HasFeature(GuildFeature.Community)
            ? Result<RestGuild>.Success(guild)
            : Result<RestGuild>.Failure("Le mode Community est désactivé sur ce serveur, et les forums en ont besoin. Activez-le dans les paramètres du serveur.");
    }

    // By default, Discord.Net sends a request again after a timeout or a 502 error, even if Discord handled it.
    // DiscordRestConfig.DefaultRetryMode would be the natural place, but DiscordRestClient 3.20.2 ignores it.
    private static RequestOptions OneTry(CancellationToken cancellationToken) => new()
    {
        RetryMode = RetryMode.RetryRatelimit,
        CancelToken = cancellationToken,
    };

    // For reads only: after the timeout, a write could still reach Discord.
    // The messages are ours, never those of the exceptions, which could contain a secret.
    private static async Task<Result<T>> ReadAsync<T>(Func<Task<Result<T>>> read, CancellationToken cancellationToken)
        where T : notnull
    {
        try
        {
            // Discord.Net retries a login that times out without any limit, hence our own.
            return await read().WaitAsync(ReadTimeout, cancellationToken);
        }
        catch (HttpException exception) when (exception.HttpCode == HttpStatusCode.Unauthorized)
        {
            return Result<T>.Failure("Discord refuse le token du bot (erreur 401). Vérifiez DISCORD_BOT_TOKEN.");
        }
        catch (HttpException exception)
        {
            return Result<T>.Failure($"Discord a répondu par une erreur {(int)exception.HttpCode} (code Discord {(int?)exception.DiscordCode ?? 0}).");
        }
        catch (HttpRequestException)
        {
            return Result<T>.Failure("Discord est injoignable. Vérifiez la connexion réseau.");
        }
        catch (TimeoutException)
        {
            return Result<T>.Failure("Discord n'a pas répondu à temps.");
        }
    }
}
