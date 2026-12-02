using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace FrenchLearningApp.Services;

/// <summary>UI-thread marshalling helpers. All slow I/O is started from Task.Run by callers.</summary>
internal static class UiDispatcher
{
    internal static Dispatcher Dispatcher
        => Application.Current?.Dispatcher ?? System.Windows.Threading.Dispatcher.CurrentDispatcher;

    internal static bool CheckAccess() => Dispatcher.CheckAccess();

    internal static void Run(Action action)
    {
        if (CheckAccess())
            action();
        else
            Dispatcher.Invoke(action);
    }

    internal static void RunAsync(Action action)
    {
        if (CheckAccess())
            action();
        else
            _ = Dispatcher.BeginInvoke(action);
    }

    /// <summary>
    /// Starts an async route load ON the UI dispatcher so its synchronous prefix (IsBusy,
    /// StatusText, generation/active flags, selected lesson) is set on the UI thread before any
    /// background I/O. The delegate itself must use Task.Run for slow work; unlike
    /// FireAndForget it is not wrapped in Task.Run. Failures/success are published on the UI thread.
    /// </summary>
    internal static void RunLoadAsync(Func<Task> work, Action<Exception>? onError = null, Action? onSuccess = null)
    {
        async Task InvokeAsync()
        {
            try
            {
                await work().ConfigureAwait(true);
            }
            catch (Exception ex)
            {
                if (onError is not null)
                    Run(() => onError(ex));
                return;
            }
            if (onSuccess is not null)
                Run(onSuccess);
        }

        if (CheckAccess())
            _ = InvokeAsync();
        else
            _ = Dispatcher.BeginInvoke(new Action(() => _ = InvokeAsync()));
    }

    /// <summary>Starts background work and publishes failures back on the UI thread.</summary>
    internal static void FireAndForget(Func<Task> work, Action<Exception>? onError = null, Action? onSuccess = null)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                await work().ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                if (onError is not null)
                    Run(() => onError(ex));
                return;
            }
            if (onSuccess is not null)
                Run(onSuccess);
        });
    }
}
