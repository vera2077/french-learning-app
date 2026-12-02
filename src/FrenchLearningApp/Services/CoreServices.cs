using System;
using System.IO;
using FrenchLearningApp.Core.Services;

namespace FrenchLearningApp.Services;

/// <summary>
/// Explicit composition root for the Core services used by the WPF app. Replaces the old
/// reflection-based bootstrap: every implementation is constructed here exactly once and
/// the Content/Store instances are shared with the validator and backup service.
/// </summary>
internal sealed class CoreServices : IDisposable
{
    public CoreServices(string? databasePath = null, string? contentRoot = null)
    {
        ContentRoot = Path.GetFullPath(contentRoot ?? Path.Combine(AppContext.BaseDirectory, "content"));
        DatabasePath = Path.GetFullPath(databasePath ?? LearnerDataPaths.ResolveDatabasePath());

        Content = new ContentService(ContentRoot);
        Store = new SqliteLearnerStore(DatabasePath);
        Scheduler = new ReviewScheduler();
        Validator = new ContentValidator();
        Backup = new BackupService(Content, Store);
        MasteryCatalog = new MasteryCatalog(Content);
        Evidence = new MasteryEvidenceService(MasteryCatalog, Store);
        CumulativeSelector = new CumulativeSessionSelector(MasteryCatalog);
        StudyPlan = new StudyPlanService(MasteryCatalog, Store);
    }

    public string ContentRoot { get; }
    public string DatabasePath { get; }
    public IContentService Content { get; }
    public ILearnerStore Store { get; }
    public IReviewScheduler Scheduler { get; }
    public IContentValidator Validator { get; }
    public IBackupService Backup { get; }
    public IMasteryCatalog MasteryCatalog { get; }
    public IMasteryEvidenceService Evidence { get; }
    public ICumulativeSessionSelector CumulativeSelector { get; }
    public IStudyPlanService StudyPlan { get; }

    public void Dispose()
    {
        if (Store is IDisposable disposable)
            disposable.Dispose();
    }
}
