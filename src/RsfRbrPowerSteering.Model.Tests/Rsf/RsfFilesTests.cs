using RsfRbrPowerSteering.Model.Rsf;

namespace RsfRbrPowerSteering.Model.Tests.Rsf;

[TestClass]
public sealed class RsfFilesTests
{
    private const string PersonalIni = "rallysimfans_personal.ini";
    private const string CarsJson = @"rsfdata\cache\cars.json";
    private const string CarsDataJson = @"rsfdata\cache\cars_data.json";

    [TestCleanup]
    public void Cleanup() => TestWorkingDirectory.Clear();

    [TestMethod]
    [DataRow(new string[0], new[] { PersonalIni, CarsJson, CarsDataJson }, DisplayName = "No file exists")]
    [DataRow(new[] { PersonalIni, CarsDataJson }, new[] { CarsJson }, DisplayName = "Only cars.json is missing")]
    [DataRow(new[] { CarsJson }, new[] { PersonalIni, CarsDataJson }, DisplayName = "Only cars.json exists")]
    [DataRow(new[] { PersonalIni, CarsJson, CarsDataJson }, new string[0], DisplayName = "All files exist")]
    public void Check_ExistingFiles_ReturnsWhetherAllExistAndListsMissingRelativePaths(
        string[] existingFiles,
        string[] expectedMissingFiles)
    {
        // Arrange
        foreach (string relativePath in existingFiles)
        {
            string path = Path.Combine(TestWorkingDirectory.Path, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, string.Empty);
        }

        RsfFiles.PersonalRsfIniFile.Refresh();
        RsfFiles.CarsFile.Refresh();
        RsfFiles.CarsDataFile.Refresh();

        // Act
        bool isValid = RsfFiles.Check(out IReadOnlyList<string> missingFilePaths);

        // Assert
        Assert.AreEqual(expectedMissingFiles.Length == 0, isValid);
        CollectionAssert.AreEqual(expectedMissingFiles, missingFilePaths.ToArray());
        Assert.AreEqual(Path.Combine(TestWorkingDirectory.Path, PersonalIni), RsfFiles.PersonalRsfIniFile.FullName);
        Assert.AreEqual(Path.Combine(TestWorkingDirectory.Path, CarsJson), RsfFiles.CarsFile.FullName);
        Assert.AreEqual(Path.Combine(TestWorkingDirectory.Path, CarsDataJson), RsfFiles.CarsDataFile.FullName);
    }
}
