using System;
using System.Linq;
using System.Text;
using FrenchLearningApp.Core.Models;

namespace FrenchLearningApp.Services;

/// <summary>
/// Case/whitespace/punctuation-insensitive comparison with reasonable French accent folding.
/// Accent folding is deliberately permissive so a learner is not failed for a missing accent.
/// </summary>
internal static class AnswerNormalizer
{
    internal static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        var folded = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(folded.Length);
        foreach (var c in folded)
        {
            var category = System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c);
            if (category == System.Globalization.UnicodeCategory.NonSpacingMark)
                continue;
            switch (c)
            {
                case '’':
                case '‘':
                case '´':
                case '`':
                    builder.Append(' ');
                    break;
                case 'œ':
                case 'Œ':
                    builder.Append("oe");
                    break;
                case 'æ':
                case 'Æ':
                    builder.Append("ae");
                    break;
                default:
                    if (char.IsLetterOrDigit(c))
                        builder.Append(char.ToLowerInvariant(c));
                    else
                        builder.Append(' ');
                    break;
            }
        }
        return string.Join(' ', builder.ToString().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    internal static bool Matches(string? candidate, Exercise exercise)
    {
        var expected = Normalize(exercise.Answer);
        var actual = Normalize(candidate);
        if (actual.Length == 0)
            return false;
        if (string.Equals(actual, expected, StringComparison.Ordinal))
            return true;
        return exercise.AcceptableAnswers is not null &&
               exercise.AcceptableAnswers.Any(a => string.Equals(actual, Normalize(a), StringComparison.Ordinal));
    }
}
