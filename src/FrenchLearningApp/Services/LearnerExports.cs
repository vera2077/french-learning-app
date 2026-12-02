using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using FrenchLearningApp.Core.Services;
using FrenchLearningApp.ViewModels;

namespace FrenchLearningApp.Services;

/// <summary>
/// Local, offline-only notes/progress exports. UTF-8 without BOM, write-through flush,
/// atomic replacement, and temporary-file cleanup. No recordings or backup fields are added.
/// </summary>
internal static class LearnerExports
{
    internal static void WriteNotesMarkdown(string destinationPath, IReadOnlyList<NoteRow> notes)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Saved notes");
        builder.AppendLine();
        builder.AppendLine("Notes are stored locally on this device. This export is a readable copy.");
        builder.AppendLine();
        if (notes.Count == 0)
        {
            builder.AppendLine("No notes are saved yet.");
        }
        else
        {
            foreach (var note in notes.OrderBy(n => n.LessonTitle, StringComparer.Ordinal)
                         .ThenBy(n => n.BlockIndex).ThenBy(n => n.UpdatedAt))
            {
                builder.AppendLine($"## {EscapeMarkdown(note.LessonTitle)} — {EscapeMarkdown(note.BlockLabel)}");
                builder.AppendLine();
                builder.AppendLine($"Updated: {note.UpdatedAt.ToUniversalTime():yyyy-MM-dd HH:mm} UTC");
                builder.AppendLine();
                builder.AppendLine(EscapeMarkdown(note.Text));
                builder.AppendLine();
            }
        }
        WriteAtomic(destinationPath, builder.ToString());
    }

    internal static void WriteProgressCsv(
        string destinationPath,
        IReadOnlyList<ItemMasteryRow> items,
        IReadOnlyList<SkillMasteryRow> skills,
        IReadOnlyList<LevelMasteryRow> levels)
    {
        var lines = new List<string>
        {
            "Section,Key,Label,ItemId,Prompt,Lesson,Level,Confidence,Mature,Due,DueAt,Tracked,AverageConfidence",
        };
        foreach (var skill in skills)
        {
            lines.Add(CsvRow(new[]
            {
                "Skill", skill.Skill.ToString(), skill.Definition, "", "", "", "",
                "", "", "", "", skill.Tracked.ToString(CultureInfo.InvariantCulture),
                skill.AverageConfidence.ToString("0.00", CultureInfo.InvariantCulture)
            }));
        }
        foreach (var level in levels)
        {
            lines.Add(CsvRow(new[]
            {
                "Level", level.Level.ToString(), "", "", "", "", level.Level.ToString(),
                "", "", "", "", level.Tracked.ToString(CultureInfo.InvariantCulture),
                level.AverageConfidence.ToString("0.00", CultureInfo.InvariantCulture)
            }));
        }
        foreach (var item in items)
        {
            lines.Add(CsvRow(new[]
            {
                "Item", item.ItemId, "", item.ItemId, item.Prompt, item.LessonTitle, item.Level.ToString(),
                item.Confidence.ToString(CultureInfo.InvariantCulture), item.IsMature ? "yes" : "no",
                item.IsDue ? "yes" : "no", item.DueAt.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
                "", item.Skill.ToString()
            }));
        }
        WriteAtomic(destinationPath, string.Join(Environment.NewLine, lines) + Environment.NewLine);
    }

    private static string EscapeMarkdown(string? text)
        => (text ?? string.Empty)
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("`", "'", StringComparison.Ordinal)
            .Replace("|", "\\|", StringComparison.Ordinal)
            .Replace("*", "\\*", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal)
            .Replace("[", "\\[", StringComparison.Ordinal)
            .Replace("]", "\\]", StringComparison.Ordinal)
            .Replace("\r\n", "<br>", StringComparison.Ordinal)
            .Replace('\n', ' ')
            .Replace('\r', ' ');

    private static string CsvRow(IReadOnlyList<string> fields)
        => string.Join(",", fields.Select(Quote));

    /// <summary>
    /// Neutralises spreadsheet formula/control prefixes before RFC-4180 quoting. A leading
    /// apostrophe is literal text in CSV but forces Excel/Sheets/LibreOffice to treat the cell
    /// as text, so learner-controlled prompts and labels can never execute as a formula.
    /// </summary>
    private static string Quote(string? value)
    {
        var text = SanitizeCsvCell(value ?? string.Empty);
        var needsQuotes = text.Any(c => c is ',' or '"' or '\r' or '\n');
        var escaped = text.Replace("\"", "\"\"", StringComparison.Ordinal);
        return needsQuotes ? $"\"{escaped}\"" : escaped;
    }

    private static string SanitizeCsvCell(string text)
    {
        if (text.Length == 0)
            return text;
        var first = text[0];
        var dangerous = first is '=' or '+' or '-' or '@' or '\uFEFF' ||
                        char.IsWhiteSpace(first) || char.IsControl(first);
        return dangerous ? "'" + text : text;
    }

    private static void WriteAtomic(string destinationPath, string content)
        => AtomicFile.WriteAllTextUtf8NoBom(destinationPath, content);
}
