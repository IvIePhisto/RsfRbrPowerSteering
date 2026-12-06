using RsfRbrPowerSteering.Model.Rsf;

[assembly: DoNotParallelize] // Tests share the process-wide working directory that RsfFiles resolves against.

namespace RsfRbrPowerSteering.Model.Tests;

/// <summary>
/// <see cref="RsfFiles"/> resolves its relative paths against the current directory exactly once (static initialization),
/// so all file-based tests use a single temporary working directory that is set up before any test runs.
/// </summary>
[TestClass]
public static class TestWorkingDirectory
{
    private static string? _originalDirectory;

    public static string Path { get; private set; } = string.Empty;

    public static string StandardDataPath { get; } = System.IO.Path.Combine(AppContext.BaseDirectory, "TestData", "standard");

    [AssemblyInitialize]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE0060", Justification = "MSTest requires the TestContext parameter.")]
    public static void Initialize(TestContext context)
    {
        _originalDirectory = Environment.CurrentDirectory;
        Path = Directory.CreateTempSubdirectory("RsfRbrPowerSteering.Model.Tests_").FullName;
        Environment.CurrentDirectory = Path;

        // Force RsfFiles to resolve its paths against the temporary working directory.
        _ = RsfFiles.PersonalRsfIniFile;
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

    /// <summary>Copies the repository's standard RSF data (ini and cache files) into the working directory.</summary>
    public static void CopyStandardData()
    {
        foreach (string sourceFile in Directory.EnumerateFiles(StandardDataPath, "*", SearchOption.AllDirectories))
        {
            string targetFile = System.IO.Path.Combine(Path, System.IO.Path.GetRelativePath(StandardDataPath, sourceFile));
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(targetFile)!);
            File.Copy(sourceFile, targetFile, overwrite: true);
        }
    }

    /// <summary>Removes all files and directories from the working directory and refreshes the cached RSF file states.</summary>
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
    }
}
