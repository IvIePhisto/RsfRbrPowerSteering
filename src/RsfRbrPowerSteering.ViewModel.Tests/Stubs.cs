using RsfRbrPowerSteering.ViewModel.Interfaces;

namespace RsfRbrPowerSteering.ViewModel.Tests;

/// <summary>Records the WPF command manager interactions of the commands.</summary>
internal sealed class CommandManagerStub : ICommandManager
{
    public List<EventHandler> RequerySuggestedHandlers { get; } = [];

    public int InvalidateRequerySuggestedCount { get; private set; }

    public event EventHandler RequerySuggested
    {
        add => RequerySuggestedHandlers.Add(value);
        remove => RequerySuggestedHandlers.Remove(value);
    }

    public void InvalidateRequerySuggested()
        => InvalidateRequerySuggestedCount++;
}

/// <summary>Records the dialogs requested by the commands and answers them with configured values.</summary>
internal sealed class MessageServiceStub : IMessageService
{
    public sealed record FileDialog(string InitialDirectory, string Title, string Filter, string DefaultExtension, string? FileName);

    public bool Answer { get; set; } = true;

    public FileInfo? ChosenFile { get; set; }

    public List<string> Questions { get; } = [];

    public List<FileDialog> FileDialogs { get; } = [];

    public bool Ask(string question)
    {
        Questions.Add(question);

        return Answer;
    }

    public FileInfo? ChooseExistingFile(DirectoryInfo initialDirectory, string title, string filter, string defaultExtension)
    {
        FileDialogs.Add(new FileDialog(initialDirectory.FullName, title, filter, defaultExtension, null));

        return ChosenFile;
    }

    public FileInfo? ChooseSaveFile(DirectoryInfo initialDirectory, string title, string filter, string defaultExtension, string fileName)
    {
        FileDialogs.Add(new FileDialog(initialDirectory.FullName, title, filter, defaultExtension, fileName));

        return ChosenFile;
    }

    public void ShowErrorMessage(string message)
        => throw new NotSupportedException("The view model is not expected to show error messages.");

    public void ShowExceptionError(Exception exception)
        => throw new NotSupportedException("The view model is not expected to show exceptions.");
}
