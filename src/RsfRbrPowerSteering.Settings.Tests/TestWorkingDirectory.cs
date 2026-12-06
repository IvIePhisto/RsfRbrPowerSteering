[assembly: DoNotParallelize] // Tests share the process-wide working directory that RootSettings resolves against.

namespace RsfRbrPowerSteering.Settings.Tests;

/// <summary>
/// <see cref="RootSettings.SettingsFile"/> is resolved against the current directory exactly once (static initialization),
/// so all tests use a single temporary working directory that is set up before any test runs.
/// </summary>
[TestClass]
public static class TestWorkingDirectory
{
    private static string? _originalDirectory;

    public static string Path { get; private set; } = string.Empty;

    public static string StandardSettingsFilePath { get; } =
        System.IO.Path.Combine(AppContext.BaseDirectory, "TestData", "standard", "RsfRbrPowerSteering.json");

    [AssemblyInitialize]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE0060", Justification = "MSTest requires the TestContext parameter.")]
    public static void Initialize(TestContext context)
    {
        _originalDirectory = Environment.CurrentDirectory;
        Path = Directory.CreateTempSubdirectory("RsfRbrPowerSteering.Settings.Tests_").FullName;
        Environment.CurrentDirectory = Path;

        // Force RootSettings to resolve its settings file against the temporary working directory.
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

    /// <summary>Removes all files and directories from the working directory and refreshes the cached settings file state.</summary>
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

        RootSettings.SettingsFile.Refresh();
    }
}
