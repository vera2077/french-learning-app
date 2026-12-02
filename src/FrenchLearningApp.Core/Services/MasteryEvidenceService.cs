using System.Text.Json;
using System.Text.Json.Serialization;
using FrenchLearningApp.Core.Models;

namespace FrenchLearningApp.Core.Services;

/// <summary>Versioned mastery event detail. Malformed or unknown detail is ignored safely.</summary>
internal sealed record MasteryEventDetail(
    [property: JsonPropertyName("schemaVersion")] int SchemaVersion = 0,
    [property: JsonPropertyName("canDoIds")] IReadOnlyList<string>? CanDoIds = null,
    [property: JsonPropertyName("sessionKind")] string? SessionKind = null,
    [property: JsonPropertyName("outcome")] string? Outcome = null,
    [property: JsonPropertyName("previousReviewedAt")] DateTime? PreviousReviewedAt = null,
    [property: JsonPropertyName("artefactRef")] string? ArtefactRef = null,
    [property: JsonPropertyName("rubricVersion")] string? RubricVersion = null);

/// <summary>
/// Projects retained local learner state into per-can-do evidence. Read-only: no store writes,
/// no scheduler calls, and no CEFR or certification claims.
/// </summary>
public sealed class MasteryEvidenceService : IMasteryEvidenceService
{
    private readonly IMasteryCatalog _catalog;
    private readonly ILearnerStore _store;

    public MasteryEvidenceService(IMasteryCatalog catalog, ILearnerStore store)
    {
        _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
        _store = store ?? throw new ArgumentNullException(nameof(store));
    }

    public UnitMasteryEvidence Evaluate(string unitId, DateTime now, IReadOnlyList<RecordingEvidence> recordings)
    {
        var unit = _catalog.FindUnit(unitId)
            ?? throw new ArgumentException($"Unknown unit id: '{unitId}'.", nameof(unitId));
        var utcNow = now.Kind == DateTimeKind.Utc ? now
            : now.Kind == DateTimeKind.Local ? now.ToUniversalTime()
            : DateTime.SpecifyKind(now, DateTimeKind.Utc);

        var events = _store.GetRecentEvents(5000);
        var progress = _store.GetAllItemProgress();
        var notes = _store.GetNotes();
        var recordingList = recordings ?? Array.Empty<RecordingEvidence>();
        var noteIds = new HashSet<string>(
            notes.Where(n => n is not null && !string.IsNullOrEmpty(n.Id)).Select(n => n!.Id),
            StringComparer.Ordinal);
        var recordingIds = new HashSet<string>(
            recordingList.Where(r => r is not null && !string.IsNullOrEmpty(r.Id)).Select(r => r!.Id),
            StringComparer.Ordinal);

        var results = new List<CanDoEvidence>();
        foreach (var descriptor in unit.CanDoGraph ?? Array.Empty<CanDoDescriptor>())
        {
            if (descriptor is null || string.IsNullOrEmpty(descriptor.Id))
                continue;

            var rule = descriptor.EvidenceRule ?? new EvidenceRule();
            int firstAttempt = 0, delayed = 0, cumulative = 0, artefacts = 0;
            DateTime? latest = null;
            var fallbackItems = new HashSet<string>(StringComparer.Ordinal);

            foreach (var reviewEvent in events)
            {
                if (reviewEvent is null)
                    continue;
                var detail = ParseDetail(reviewEvent.Detail);
                if (detail is null)
                    continue;

                var canDoIds = detail.CanDoIds is { Count: > 0 }
                    ? detail.CanDoIds
                    : _catalog.CanDoIdsForItem(reviewEvent.ItemId ?? string.Empty);
                if (canDoIds is null || !canDoIds.Contains(descriptor.Id, StringComparer.Ordinal))
                    continue;

                var outcome = NormalizeOutcome(detail.Outcome);
                var qualified = false;

                if (IsSuccessEvent(reviewEvent.Type) && outcome == "passed-first")
                {
                    firstAttempt++;
                    qualified = true;
                    if (string.Equals(reviewEvent.Type, "cumulative.review", StringComparison.Ordinal))
                        cumulative++;
                }

                if (outcome == "passed-first" &&
                    detail.PreviousReviewedAt is DateTime previous &&
                    (reviewEvent.CreatedAt.ToUniversalTime() - previous.ToUniversalTime()).TotalDays >= 7)
                {
                    delayed++;
                    qualified = true;
                }

                if (IsArtefactEvent(reviewEvent.Type) &&
                    HasValidArtefact(reviewEvent.Type, descriptor.Mode, detail.ArtefactRef, noteIds, recordingIds))
                {
                    artefacts++;
                    qualified = true;
                }

                if (qualified && (!latest.HasValue || reviewEvent.CreatedAt.ToUniversalTime() > latest.Value))
                    latest = reviewEvent.CreatedAt.ToUniversalTime();
            }

            // Delayed fallback: a currently mature row counts at most once per item.
            foreach (var row in progress)
            {
                if (row is null || string.IsNullOrEmpty(row.ItemId) ||
                    !_catalog.CanDoIdsForItem(row.ItemId).Contains(descriptor.Id, StringComparer.Ordinal))
                    continue;
                if (row.Repetitions >= 3 && row.Confidence >= 4 && row.LastReviewedAt is DateTime reviewed)
                {
                    var reviewedUtc = reviewed.Kind == DateTimeKind.Utc ? reviewed
                        : reviewed.Kind == DateTimeKind.Local ? reviewed.ToUniversalTime()
                        : DateTime.SpecifyKind(reviewed, DateTimeKind.Utc);
                    if (reviewedUtc >= utcNow.AddDays(-rule.RecencyDays) && fallbackItems.Add(row.ItemId))
                    {
                        delayed++;
                        if (!latest.HasValue || reviewedUtc > latest.Value)
                            latest = reviewedUtc;
                    }
                }
            }

            var counts = new EvidenceCounts(firstAttempt, delayed, cumulative, artefacts);
            var any = firstAttempt + delayed + cumulative + artefacts > 0;
            var meetsAll = firstAttempt >= rule.MinFirstAttemptSuccesses &&
                           delayed >= rule.MinDelayedSuccesses &&
                           cumulative >= rule.MinCumulativeSuccesses &&
                           artefacts >= rule.MinArtefacts;
            var status = !any ? MasteryEvidenceStatus.NeedsEvidence
                : meetsAll ? MasteryEvidenceStatus.SecureInThisApp
                : MasteryEvidenceStatus.Developing;
            var needsRefresh = status != MasteryEvidenceStatus.NeedsEvidence &&
                               latest.HasValue && latest.Value < utcNow.AddDays(-rule.RecencyDays);

            results.Add(new CanDoEvidence(
                descriptor.Id,
                descriptor.Text,
                descriptor.Mode,
                descriptor.Skills,
                counts,
                rule,
                status,
                needsRefresh,
                Explain(descriptor.Id, counts, rule, status, needsRefresh)));
        }

        return new UnitMasteryEvidence(unit.Id, results);
    }

    private static MasteryEventDetail? ParseDetail(string? detail)
    {
        if (string.IsNullOrWhiteSpace(detail))
            return null;
        if (detail.TrimStart().StartsWith('{'))
        {
            try
            {
                return JsonSerializer.Deserialize<MasteryEventDetail>(detail, BackupJson.CreateOptions());
            }
            catch (JsonException)
            {
                return null;
            }
        }

        // Conservative legacy parsing: no canDoIds and no artefactRef, outcome tokens only.
        string? outcome = null;
        if (detail.Contains("PassedFirstAttempt", StringComparison.Ordinal)) outcome = "passed-first";
        else if (detail.Contains("PassedAfterRetry", StringComparison.Ordinal)) outcome = "passed-retry";
        else if (detail.Contains("Failed", StringComparison.Ordinal)) outcome = "failed";
        else if (detail.Contains("completed", StringComparison.OrdinalIgnoreCase)) outcome = "completed";
        return new MasteryEventDetail(0, null, null, outcome, null, null, null);
    }

    private static string? NormalizeOutcome(string? outcome) => outcome switch
    {
        "passed-first" or "PassedFirstAttempt" => "passed-first",
        "passed-retry" or "PassedAfterRetry" => "passed-retry",
        "failed" or "Failed" => "failed",
        "completed" or "Completed" => "completed",
        _ => null
    };

    private static bool IsSuccessEvent(string type) => type is
        "practice.review" or "practice.checkpoint" or "review.answer" or "input.check" or "cumulative.review";

    private static bool IsArtefactEvent(string type) => type is
        "input.completed" or "task.completed" or "revision.saved" or "speaking.assessment";

    private static bool HasValidArtefact(
        string type,
        CanDoActivityMode mode,
        string? artefactRef,
        HashSet<string> noteIds,
        HashSet<string> recordingIds)
    {
        // A library completion with no artefact is receptive evidence only. Productive and
        // mediation outcomes require a real note or recording artefact.
        if (string.Equals(type, "input.completed", StringComparison.Ordinal))
            return mode == CanDoActivityMode.Reception && string.IsNullOrWhiteSpace(artefactRef);

        if (string.IsNullOrWhiteSpace(artefactRef) || Path.IsPathRooted(artefactRef) ||
            artefactRef.StartsWith("\\\\", StringComparison.Ordinal) ||
            artefactRef.StartsWith("//", StringComparison.Ordinal))
            return false;
        return noteIds.Contains(artefactRef) || recordingIds.Contains(artefactRef);
    }

    private static string Explain(
        string canDoId,
        EvidenceCounts counts,
        EvidenceRule rule,
        MasteryEvidenceStatus status,
        bool needsRefresh) =>
        $"Based on retained local evidence for {canDoId}: {counts.FirstAttempt} first-attempt, " +
        $"{counts.Delayed} delayed, {counts.Cumulative} cumulative, {counts.Artefacts} artefacts. " +
        $"Minima {rule.MinFirstAttemptSuccesses}/{rule.MinDelayedSuccesses}/" +
        $"{rule.MinCumulativeSuccesses}/{rule.MinArtefacts}; status {status}." +
        (needsRefresh ? " Recent evidence is older than the recency window; revisit suggested." : string.Empty);
}
