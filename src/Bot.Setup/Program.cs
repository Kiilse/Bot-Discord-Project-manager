using System.Globalization;
using System.Text;
using Bot.Adapters;
using Bot.Core;

// Without this, the Windows console replaces the emojis of the category names.
Console.OutputEncoding = Encoding.UTF8;

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cancellation.Cancel();
};

try
{
    return await RunAsync(args, cancellation.Token);
}
catch (OperationCanceledException)
{
    return Fail("Annulé.");
}

static async Task<int> RunAsync(string[] args, CancellationToken cancellationToken)
{
    if (args.Length > 0)
    {
        return Fail("Aucune option n'est acceptée pour l'instant : seule la simulation existe.");
    }

    var token = Environment.GetEnvironmentVariable("DISCORD_BOT_TOKEN");
    if (string.IsNullOrEmpty(token))
    {
        return Fail("La variable DISCORD_BOT_TOKEN est absente.");
    }

    if (!ulong.TryParse(Environment.GetEnvironmentVariable("DISCORD_SERVER_ID"), NumberStyles.None, CultureInfo.InvariantCulture, out var serverId))
    {
        return Fail("La variable DISCORD_SERVER_ID est absente ou n'est pas un nombre.");
    }

    var json = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "server.json"), cancellationToken);
    var config = ServerConfig.Parse(json);
    if (!config.IsSuccess)
    {
        return Fail(config.Error);
    }

    var connection = await DiscordServer.ConnectAsync(token, serverId, cancellationToken);
    if (!connection.IsSuccess)
    {
        return Fail(connection.Error);
    }

    await using var server = connection.Value;
    var lines = await DryRun.RunAsync(config.Value, server, cancellationToken);
    if (!lines.IsSuccess)
    {
        return Fail(lines.Error);
    }

    Console.WriteLine($"Simulation sur le serveur « {server.Name} » ({serverId}). Rien n'est modifié.");
    foreach (var line in lines.Value)
    {
        Console.WriteLine($"- {line}");
    }

    var channelCount = config.Value.Categories.Sum(c => c.Channels.Count);
    Console.WriteLine($"Les {channelCount} salons de la configuration ne sont pas encore pris en charge.");
    return 0;
}

static int Fail(string message)
{
    Console.Error.WriteLine(message);
    return 1;
}
