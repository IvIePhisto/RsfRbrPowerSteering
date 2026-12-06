using RsfRbrPowerSteering.Model.Rsf;
using RsfRbrPowerSteering.Settings;

[assembly: DoNotParallelize] // Tests share the process-wide working directory that RsfFiles and RootSettings resolve against.

namespace RsfRbrPowerSteering.ViewModel.Tests;

/// <summary>
/// <see cref="RsfFiles"/> and <see cref="RootSettings.SettingsFile"/> resolve their relative paths against the current
/// directory exactly once (static initialization), so all tests use a single temporary working directory that is set up
/// before any test runs and emptied before each test.
/// </summary>
[TestClass]
public static class TestWorkingDirectory
{
    private static string? _originalDirectory;

    public static string Path { get; private set; } = string.Empty;

    [AssemblyInitialize]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE0060", Justification = "MSTest requires the TestContext parameter.")]
    public static void Initialize(TestContext context)
    {
        _originalDirectory = Environment.CurrentDirectory;
        Path = Directory.CreateTempSubdirectory("RsfRbrPowerSteering.ViewModel.Tests_").FullName;
        Environment.CurrentDirectory = Path;

        // Force the static file paths to resolve against the temporary working directory.
        _ = RsfFiles.PersonalRsfIniFile;
        _ = RootSettings.SettingsFile;
    }

    [AssemblyCleanup]
    public static void Cleanup()
    {
        if (_originalDirectory != null)
        {
            Environment.CurrentDirectory = _originalDirectory;
        }

        Directory.Delete(Path, recursive: true);
    }

    /// <summary>Removes all files and directories from the working directory and refreshes the cached file states.</summary>
    public static void Clear()
    {
        foreach (FileSystemInfo entry in new DirectoryInfo(Path).EnumerateFileSystemInfos())
        {
            if (entry is DirectoryInfo directory)
            {
                directory.Delete(recursive: true);
            }
            else
            {
                entry.Delete();
            }
        }

        RsfFiles.PersonalRsfIniFile.Refresh();
        RsfFiles.CarsFile.Refresh();
        RsfFiles.CarsDataFile.Refresh();
        RootSettings.SettingsFile.Refresh();
    }
}
