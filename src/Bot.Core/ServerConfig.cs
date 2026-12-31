using System.Text;
using System.Text.Json;

namespace Bot.Core;

// The JSON reader accepts "text, forum" and combines the values as bits. With powers of two,
// no combination is a declared value, so Enum.IsDefined catches them all.
public enum ChannelType
{
    Text = 1,
    Voice = 2,
    Forum = 4,
}

/// <param name="Key">Stable name used in requests, such as PARTAGE.</param>
/// <param name="Name">Name shown in Discord, such as 🧠 PARTAGE.</param>
public sealed record CategoryConfig(string Key, string Name, IReadOnlyList<ChannelConfig> Channels);

/// <param name="ReadOnly">Members can read but not write. Text channels only.</param>
public sealed record ChannelConfig(string Name, ChannelType Type, bool ReadOnly = false)
{
    /// <summary>Forum channels only.</summary>
    public IReadOnlyList<string> Tags { get; init; } = [];
}

/// <summary>The structure the server should have.</summary>
public sealed record ServerConfig(IReadOnlyList<CategoryConfig> Categories)
{
    private const int MaxKeyLength = 32;
    private const int MaxTagLength = 20;
    private const int MaxTags = 20;

    public static Result<ServerConfig> Parse(string json)
    {
        ServerConfig? config;
        try
        {
            config = JsonSerializer.Deserialize<ServerConfig>(json, StrictJson.Options);
        }
        catch (JsonException exception)
        {
            // Unlike an agent request, this file is written by the owner: the detail helps to fix it.
            return Result<ServerConfig>.Failure($"JSON invalide dans {exception.Path ?? "$"}. {exception.Message}");
        }

        if (config is null)
        {
            return Result<ServerConfig>.Failure("JSON invalide : la configuration est vide.");
        }

        var errors = config.FindErrors().ToList();
        return errors.Count == 0
            ? Result<ServerConfig>.Success(config)
            : Result<ServerConfig>.Failure(string.Join(Environment.NewLine, errors));
    }

    private IEnumerable<string> FindErrors()
    {
        if (Categories.Count == 0)
        {
            yield return "categories : au moins une catégorie est attendue.";
        }

        var keys = NewNameSet();
        var categoryNames = NewNameSet();
        // Across the whole server: phase 1 finds an existing channel by its name.
        var channelNames = NewNameSet();

        foreach (var (i, category) in Categories.Index())
        {
            var path = $"categories[{i}]";

            // Strict JSON does not check for null inside a list.
            if (category is null)
            {
                yield return $"{path} : valeur nulle.";
                continue;
            }

            if (!IsValidKey(category.Key))
            {
                yield return $"{path}.key : 1 à {MaxKeyLength} caractères attendus parmi A-Z, 0-9, - et _.";
            }
            else if (!keys.Add(category.Key))
            {
                yield return $"{path}.key : « {category.Key} » est en double.";
            }

            if (DiscordName.FindError(category.Name) is { } nameError)
            {
                yield return $"{path}.name : {nameError}";
            }
            else if (!categoryNames.Add(category.Name))
            {
                yield return $"{path}.name : « {category.Name} » est en double.";
            }

            foreach (var (j, channel) in category.Channels.Index())
            {
                foreach (var error in FindChannelErrors($"{path}.channels[{j}]", channel, channelNames))
                {
                    yield return error;
                }
            }
        }
    }

    private static IEnumerable<string> FindChannelErrors(string path, ChannelConfig? channel, HashSet<string> usedNames)
    {
        if (channel is null)
        {
            yield return $"{path} : valeur nulle.";
            yield break;
        }

        if (DiscordName.FindError(channel.Name) is { } nameError)
        {
            yield return $"{path}.name : {nameError}";
        }
        else if (channel.Type != ChannelType.Voice && !IsKeptAsIs(channel.Name))
        {
            yield return $"{path}.name : seuls les minuscules, les chiffres, - et _ sont acceptés, car Discord réécrit les autres noms.";
        }
        else if (!usedNames.Add(channel.Name))
        {
            yield return $"{path}.name : « {channel.Name} » est en double.";
        }

        if (!Enum.IsDefined(channel.Type))
        {
            yield return $"{path}.type : une seule valeur attendue parmi text, voice et forum.";
        }

        if (channel.ReadOnly && channel.Type != ChannelType.Text)
        {
            yield return $"{path}.readOnly : réservé aux salons texte.";
        }

        if (channel.Tags.Count > 0 && channel.Type != ChannelType.Forum)
        {
            yield return $"{path}.tags : réservé aux forums.";
        }

        if (channel.Tags.Count > MaxTags)
        {
            yield return $"{path}.tags : {MaxTags} tags maximum.";
        }

        var tags = NewNameSet();
        foreach (var (i, tag) in channel.Tags.Index())
        {
            if (tag is null)
            {
                yield return $"{path}.tags[{i}] : valeur nulle.";
            }
            else if (DiscordName.FindError(tag, MaxTagLength) is { } tagError)
            {
                yield return $"{path}.tags[{i}] : {tagError}";
            }
            else if (!tags.Add(tag))
            {
                yield return $"{path}.tags[{i}] : « {tag} » est en double.";
            }
        }
    }

    private static HashSet<string> NewNameSet() => new(StringComparer.OrdinalIgnoreCase);

    private static bool IsValidKey(string key) =>
        key.Length is > 0 and <= MaxKeyLength
        && key.All(c => char.IsAsciiLetterUpper(c) || char.IsAsciiDigit(c) || c is '-' or '_');

    // Discord turns "Check in" into "check-in". The next run would not find "Check in" and would create it again.
    private static bool IsKeptAsIs(string name) =>
        name == name.ToLowerInvariant()
        && name.EnumerateRunes().All(c => Rune.IsLetterOrDigit(c) || c.Value is '-' or '_');
}
