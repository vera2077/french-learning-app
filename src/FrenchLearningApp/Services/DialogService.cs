using System;
using System.Windows;
using Microsoft.Win32;

namespace FrenchLearningApp.Services;

public interface IDialogService
{
    string? ShowSaveFile(string defaultFileName, string filter);
    string? ShowOpenFile(string filter);
    bool Confirm(string title, string message);
}

/// <summary>The only place that touches WPF dialogs; route views stay code-behind free.</summary>
public sealed class DialogService : IDialogService
{
    public string? ShowSaveFile(string defaultFileName, string filter)
    {
        var dialog = new SaveFileDialog
        {
            FileName = defaultFileName,
            Filter = filter,
            AddExtension = true,
            OverwritePrompt = true
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? ShowOpenFile(string filter)
    {
        var dialog = new OpenFileDialog
        {
            Filter = filter,
            CheckFileExists = true,
            Multiselect = false
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public bool Confirm(string title, string message)
        => MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Warning,
               MessageBoxResult.No) == MessageBoxResult.Yes;
}
