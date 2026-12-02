using System;
using System.IO;
using System.Linq;
using FrenchLearningApp.Core.Services;
using FrenchLearningApp.ViewModels;

namespace FrenchLearningApp.Services;

/// <summary>
/// Composition root: eight visible routes plus hidden Placement, Speaking, Library, Tasks and
/// Diagnostics. Core mastery services are registered explicitly through CoreServices.
/// </summary>
public sealed class AppServices : IDisposable
{
    internal AppServices(CoreServices? bootstrap = null, string? startupNotice = null)
    {
        Bootstrap = bootstrap ?? new CoreServices();
        Content = Bootstrap.Content;
        Store = Bootstrap.Store;
        Scheduler = Bootstrap.Scheduler;
        Backup = Bootstrap.Backup;
        Validator = Bootstrap.Validator;
        EnsureContentValid(Content, Validator);
        CurriculumIndex.ConfigureMasteryCatalog(Bootstrap.MasteryCatalog);

        Audio = new AudioPlaybackService(Bootstrap.ContentRoot);
        // Recordings must live beside the store that was actually composed.
        var dataRoot = Path.GetDirectoryName(Bootstrap.DatabasePath) ?? AppContext.BaseDirectory;
        Recordings = new AudioRecordingService(Path.Combine(dataRoot, "recordings"));
        Dialogs = new DialogService();
        Navigation = new NavigationService(Audio, Recordings);

        var path = new PathViewModel(Content, Store, Navigation);
        var lecture = new LectureViewModel(Content, Store, Audio, Dialogs, Navigation);
        var practice = new PracticeViewModel(Content, Store, Scheduler, Audio, Navigation,
            Bootstrap.MasteryCatalog, Bootstrap.CumulativeSelector);
        var review = new ReviewViewModel(Content, Store, Scheduler, Audio, Navigation, Bootstrap.MasteryCatalog);
        var vocabulary = new VocabularyViewModel(Content, Store, Audio);
        var progress = new ProgressViewModel(Content, Store, Scheduler, Navigation, Dialogs);
        var search = new SearchViewModel(Content, Store, Navigation, Audio);
        var settings = new SettingsViewModel(Store, Backup, Dialogs, Audio, Recordings);
        var placement = new PlacementViewModel(Content, Navigation);
        var speaking = new SpeakingViewModel(Content, Store, Audio, Recordings, Navigation, Dialogs);
        var library = new LibraryViewModel(Bootstrap.MasteryCatalog, Navigation, Audio);
        var tasks = new TasksViewModel(Bootstrap.MasteryCatalog, Store, Navigation, Recordings, Audio);
        var diagnostics = new DiagnosticsViewModel(Bootstrap.MasteryCatalog, Bootstrap.Evidence,
            Bootstrap.StudyPlan, Recordings, Navigation);

        Navigation.Register("Path", path.Title, path);
        Navigation.Register("Lecture", lecture.Title, lecture);
        Navigation.Register("Practice", practice.Title, practice);
        Navigation.Register("Review", review.Title, review);
        Navigation.Register("Vocabulary", vocabulary.Title, vocabulary);
        Navigation.Register("Progress", progress.Title, progress);
        Navigation.Register("Search", search.Title, search);
        Navigation.Register("Settings", settings.Title, settings);
        Navigation.Register("Placement", placement.Title, placement, showInNavigation: false);
        Navigation.Register("Speaking", speaking.Title, speaking, showInNavigation: false);
        Navigation.Register("Library", library.Title, library, showInNavigation: false);
        Navigation.Register("Tasks", tasks.Title, tasks, showInNavigation: false);
        Navigation.Register("Diagnostics", diagnostics.Title, diagnostics, showInNavigation: false);
        Main = new MainViewModel(Navigation, startupNotice);
    }

    public static AppServices? Current { get; private set; }

    /// <summary>
    /// Validates the bundled curriculum against the content service's own root before any
    /// route is created, so malformed content fails startup with an actionable error.
    /// Exposed internally so the headless --smoke diagnostic exercises the same gate.
    /// </summary>
    internal static void EnsureContentValid(IContentService content, IContentValidator validator)
    {
        var result = validator.Validate(content.Curriculum, content.ContentRoot);
        if (result.IsValid)
            return;
        var detail = string.Join("; ", result.Errors.Take(8));
        if (result.Errors.Count > 8)
            detail += $"; (+{result.Errors.Count - 8} more)";
        throw new InvalidOperationException(
            $"The bundled learning content is invalid and the app cannot start safely: {detail}");
    }

    internal CoreServices Bootstrap { get; }
    public IContentService Content { get; }
    public ILearnerStore Store { get; }
    public IReviewScheduler Scheduler { get; }
    public IBackupService Backup { get; }
    public IContentValidator Validator { get; }
    public IAudioPlaybackService Audio { get; }
    public IAudioRecordingService Recordings { get; }
    public IDialogService Dialogs { get; }
    public NavigationService Navigation { get; }
    public MainViewModel Main { get; }

    public static AppServices Create(string? startupNotice = null)
    {
        Current = new AppServices(null, startupNotice);
        return Current;
    }

    public void Start() => Main.Start();

    private bool _disposed;

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        Recordings.Dispose();
        Audio.Dispose();
        Bootstrap.Dispose();
        if (ReferenceEquals(Current, this))
            Current = null;
    }
}
