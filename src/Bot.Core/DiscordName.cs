using System.Globalization;
using System.Text;

namespace Bot.Core;

/// <summary>Rules for a name shown in Discord.</summary>
internal static class DiscordName
{
    public const int MaxLength = 100;

    /// <summary>Returns what is wrong, as the end of a sentence that starts with the name of the field, or null.</summary>
    public static string? FindError(string name, int maxLength = MaxLength)
    {
        if (name.Length == 0 || name.Length > maxLength)
        {
            return $"doit faire entre 1 et {maxLength} caractères.";
        }

        // With spaces around it, the name could differ from the one Discord stores, and the next run would create a duplicate.
        if (name != name.Trim())
        {
            return "ne doit pas commencer ni finir par une espace.";
        }

        return name.EnumerateRunes().Any(IsInvisible)
            ? "contient un caractère invisible interdit."
            : null;
    }

    // These characters can make the approver read something else than what will be created.
    private static bool IsInvisible(Rune character) => Rune.GetUnicodeCategory(character)
        is UnicodeCategory.Control
        or UnicodeCategory.Format
        or UnicodeCategory.LineSeparator
        or UnicodeCategory.ParagraphSeparator;
}
