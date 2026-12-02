using FrenchLearningApp.Core.Models;

namespace FrenchLearningApp.Core.Services;

public interface IContentService
{
    string ContentRoot { get; }
    Curriculum Curriculum { get; }
    string ContentVersion { get; }
    Curriculum Load();
}

public interface IContentValidator
{
    ContentValidationResult Validate(Curriculum curriculum, string contentRoot);
}

public sealed record ContentValidationResult(
    bool IsValid,
    IReadOnlyList<string> Errors,
    int LevelCount,
    int LessonCount,
    int AudioReferenceCount);

public interface ILearnerStore
{
    string DatabasePath { get; }
    AppSettings GetSettings();
    void SaveSettings(AppSettings settings);
    IReadOnlyList<LessonProgressRecord> GetLessonProgress();
    LessonProgressRecord? GetLessonProgress(string lessonId);
    void SaveLessonProgress(LessonProgressRecord progress);
    void SaveLessonProgressPosition(string lessonId, int lastBlockIndex, LessonStatus requestedStatus, DateTime now);
    IReadOnlyList<ItemProgressRecord> GetDueItems(DateTime now);
    IReadOnlyList<ItemProgressRecord> GetAllItemProgress();
    ItemProgressRecord? GetItemProgress(string itemId);
    void SaveItemProgress(ItemProgressRecord progress);
    void ResetItemProgress(string itemId, DateTime now);
    void RecordReview(ItemProgressRecord progress, EventRecord reviewEvent, LessonProgressRecord? lessonProgress = null);
    IReadOnlyList<SavedVocabularyRecord> GetSavedVocabulary();
    void SaveVocabulary(string vocabularyId);
    void RemoveVocabulary(string vocabularyId);
    IReadOnlyList<NoteRecord> GetNotes();
    void SaveNote(NoteRecord note);
    void SaveArtefactNote(NoteRecord note);
    void DeleteNote(string noteId);
    void DeleteAllNotes();
    IReadOnlyList<BookmarkRecord> GetBookmarks();
    void SaveBookmark(BookmarkRecord bookmark);
    void DeleteBookmark(string bookmarkId);
    void RecordEvent(EventRecord record);
    IReadOnlyList<EventRecord> GetRecentEvents(int limit = 100);
    ProgressSummary GetProgressSummary(DateTime now);
    BackupSnapshot CreateSnapshot();
    void RestoreSnapshot(BackupSnapshot snapshot);
    void ResetAll();
}

public interface IReviewScheduler
{
    ItemProgressRecord Apply(ItemProgressRecord? current, Skill skill, ReviewOutcome outcome, DateTime now);
    bool IsMature(ItemProgressRecord progress);
}

public interface IBackupService
{
    void Export(string destinationPath);
    void Restore(string sourcePath);
}
