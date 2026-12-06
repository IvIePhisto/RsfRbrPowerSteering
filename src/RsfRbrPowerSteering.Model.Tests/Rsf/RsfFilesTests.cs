using RsfRbrPowerSteering.Model.Rsf;

namespace RsfRbrPowerSteering.Model.Tests.Rsf;

[TestClass]
public sealed class RsfFilesTests
{
    [TestCleanup]
    public void Cleanup() => TestWorkingDirectory.Clear();

    [TestMethod]
    [DataRow(false, false, false, DisplayName = "No file exists")]
    [DataRow(true, false, true, DisplayName = "Only cars.json is missing")]
    [DataRow(false, true, false, DisplayName = "Only cars.json exists")]
    [DataRow(true, true, true, DisplayName = "All files exist")]
    public void Check_ExistingFiles_ReturnsWhetherAllExistAndListsMissingRelativePaths(
        bool personalIniExists,
        bool carsExists,
        bool carsDataExists)
    {
        // Arrange
        (FileInfo File, bool Exists)[] files =
        [
            (RsfFiles.PersonalRsfIniFile, personalIniExists),
            (RsfFiles.CarsFile, carsExists),
            (RsfFiles.CarsDataFile, carsDataExists)
        ];

        foreach ((FileInfo file, bool _) in files.Where(entry => entry.Exists))
        {
            string path = Path.Combine(TestWorkingDirectory.Path, file.ToString());
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, string.Empty);
        }

        foreach ((FileInfo file, bool _) in files)
        {
            file.Refresh();
        }

        string[] expectedMissingFiles = [.. files.Where(entry => !entry.Exists).Select(entry => entry.File.ToString())];

        // Act
        bool isValid = RsfFiles.Check(out IReadOnlyList<string> missingFilePaths);

        // Assert
        Assert.AreEqual(expectedMissingFiles.Length == 0, isValid);
        Assert.AreSequenceEqual(expectedMissingFiles, missingFilePaths, "Missing files are listed by their relative path.");

        foreach ((FileInfo file, bool _) in files)
        {
            Assert.AreEqual(Path.Combine(TestWorkingDirectory.Path, file.ToString()), file.FullName);
        }
    }
}
