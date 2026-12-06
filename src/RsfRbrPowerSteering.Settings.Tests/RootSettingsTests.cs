using RsfRbrPowerSteering.Model;
using System.Text.Json;

namespace RsfRbrPowerSteering.Settings.Tests;

[TestClass]
public sealed class RootSettingsTests
{
    public TestContext TestContext { get; set; }

    [TestInitialize]
    public void Initialize() => TestWorkingDirectory.Clear();

    [TestCleanup]
    public void Cleanup() => TestWorkingDirectory.Clear();

    [TestMethod]
    [DataRow(null, DisplayName = "Settings file is missing")]
    [DataRow("null", DisplayName = "Settings file contains JSON null")]
    public async Task LoadAsync_NoSettingsStored_ReturnsNull(string? fileContent)
    {
        // Arrange
        if (fileContent != null)
        {
            await File.WriteAllTextAsync(SettingsFilePath, fileContent, TestContext.CancellationToken);
            RootSettings.SettingsFile.Refresh();
        }

        // Act
        RootSettings? settings = await RootSettings.LoadAsync();

        // Assert
        Assert.IsNull(settings);
        Assert.AreEqual(SettingsFilePath, RootSettings.SettingsFile.FullName);
        Assert.AreEqual(fileContent != null, File.Exists(SettingsFilePath), "Loading must not create or delete the settings file.");
    }

    [TestMethod]
    public async Task LoadAsync_FileCreatedAndDeletedAfterPreviousLoads_RefreshesFileState()
    {
        // Arrange
        Assert.IsNull(await RootSettings.LoadAsync(), "A missing settings file should load as null.");
        await File.WriteAllTextAsync(SettingsFilePath, """{ "TargetCarId": 7 }""", TestContext.CancellationToken);

        // Act
        RootSettings? createdSettings = await RootSettings.LoadAsync();
        File.Delete(SettingsFilePath);
        RootSettings? deletedSettings = await RootSettings.LoadAsync();

        // Assert
        Assert.IsNotNull(createdSettings);
        Assert.AreEqual(7, createdSettings.TargetCarId);
        Assert.IsNull(deletedSettings, "A settings file deleted after a previous load should be treated as missing.");
    }

    [TestMethod]
    public async Task LoadAsync_StandardSettingsFile_ReturnsAllStoredValues()
    {
        // Arrange
        File.Copy(TestWorkingDirectory.StandardSettingsFilePath, SettingsFilePath);
        RootSettings.SettingsFile.Refresh();

        // Act
        RootSettings? settings = await RootSettings.LoadAsync();

        // Assert
        Assert.IsNotNull(settings);
        Assert.IsFalse(settings.IsDescriptionVisible);
        Assert.IsNull(settings.TargetCarId);
        Assert.AreEqual("Tarmac", settings.PrimarySurface);
        Assert.AreEqual(20, settings.AdjustmentWeightRatio);
        Assert.AreEqual(100, settings.AdjustmentFwd);
        Assert.AreEqual(100, settings.AdjustmentRwd);
        Assert.AreEqual(100, settings.AdjustmentAwd);
        Assert.AreEqual(100, settings.AdjustmentGravel);
        Assert.AreEqual(100, settings.AdjustmentTarmac);
        Assert.AreEqual(100, settings.AdjustmentSnow);
        AssertCarSettings(
            new CarSettings { SelectedCarId = 59, WeightKg = 939, LockToLockRotation = 900, Drivetrain = Drivetrain.Fwd, FfbSensGravel = 800, FfbSensTarmac = 800, FfbSensSnow = 800 },
            settings.PrimaryCar);
        AssertCarSettings(
            new CarSettings { SelectedCarId = 106, WeightKg = 1430, LockToLockRotation = 428, Drivetrain = Drivetrain.Awd, FfbSensGravel = 3200, FfbSensTarmac = 3200, FfbSensSnow = 3200 },
            settings.SecondaryCar);
    }

    [TestMethod]
    public async Task LoadAsync_IncompleteJsonWithRelaxedFormatting_UsesCaseInsensitiveNamesAndKeepsDefaults()
    {
        // Arrange
        await File.WriteAllTextAsync(
            SettingsFilePath,
            """
            {
                // Property matching ignores casing, and comments and trailing commas are permitted.
                "targetcarid": 7,
                "primarycar": { "weightkg": 1000, },
                "secondarycar": {},
                "unknownproperty": true,
            }
            """, TestContext.CancellationToken);
        RootSettings.SettingsFile.Refresh();

        // Act
        RootSettings? settings = await RootSettings.LoadAsync();

        // Assert
        Assert.IsNotNull(settings);
        Assert.AreEqual(7, settings.TargetCarId);
        AssertCarSettings(
            new CarSettings { SelectedCarId = null, WeightKg = 1000, LockToLockRotation = 0, Drivetrain = Drivetrain.Fwd, FfbSensGravel = null, FfbSensTarmac = null, FfbSensSnow = null },
            settings.PrimaryCar);
        AssertCarSettings(
            new CarSettings { SelectedCarId = null, WeightKg = 0, LockToLockRotation = 0, Drivetrain = Drivetrain.Fwd, FfbSensGravel = null, FfbSensTarmac = null, FfbSensSnow = null },
            settings.SecondaryCar);
        Assert.AreEqual(string.Empty, settings.PrimarySurface);
        Assert.IsFalse(settings.IsDescriptionVisible);
        Assert.IsNull(settings.AdjustmentWeightRatio);
        Assert.IsNull(settings.AdjustmentFwd);
        Assert.IsNull(settings.AdjustmentRwd);
        Assert.IsNull(settings.AdjustmentAwd);
        Assert.IsNull(settings.AdjustmentGravel);
        Assert.IsNull(settings.AdjustmentTarmac);
        Assert.IsNull(settings.AdjustmentSnow);
    }

    [TestMethod]
    [DataRow("", DisplayName = "Empty file")]
    [DataRow("{ \"TargetCarId\": 1", DisplayName = "Truncated JSON")]
    [DataRow("[]", DisplayName = "Array instead of object")]
    [DataRow("{ \"AdjustmentFwd\": \"100\" }", DisplayName = "Number stored as string")]
    [DataRow("{ \"PrimaryCar\": { \"Drivetrain\": \"Awd\" } }", DisplayName = "Drivetrain stored as name")]
    public async Task LoadAsync_InvalidJson_ThrowsSettingsExceptionWrappingJsonException(string fileContent)
    {
        // Arrange
        await File.WriteAllTextAsync(SettingsFilePath, fileContent, TestContext.CancellationToken);
        RootSettings.SettingsFile.Refresh();

        // Act
        SettingsException exception = await Assert.ThrowsExactlyAsync<SettingsException>(RootSettings.LoadAsync);

        // Assert
        Assert.IsInstanceOfType<JsonException>(exception.InnerException);
        Assert.AreEqual(string.Format(SettingsTexts.RootSettingsLoadErrorFormat, exception.InnerException.Message), exception.Message);
    }

    [TestMethod]
    [DataRow(false, false, DisplayName = "Save: settings file is missing")]
    [DataRow(false, true, DisplayName = "Save: longer settings file exists")]
    [DataRow(true, false, DisplayName = "SaveAsync: settings file is missing")]
    [DataRow(true, true, DisplayName = "SaveAsync: longer settings file exists")]
    public async Task Save_AnyPreviousFileState_WritesIndentedJsonThatLoadsIdentically(bool useAsync, bool previousFileExists)
    {
        // Arrange
        if (previousFileExists)
        {
            await File.WriteAllTextAsync(SettingsFilePath, new string(' ', 10_000) + "{}", TestContext.CancellationToken);
        }

        RootSettings.SettingsFile.Refresh();
        var expected = new RootSettings
        {
            IsDescriptionVisible = true,
            TargetCarId = 42,
            PrimaryCar = new CarSettings { SelectedCarId = null, WeightKg = 1100, LockToLockRotation = 540, Drivetrain = Drivetrain.Rwd },
            SecondaryCar = new CarSettings { SelectedCarId = 3, WeightKg = 1350, LockToLockRotation = 720, Drivetrain = Drivetrain.Awd, FfbSensGravel = 1, FfbSensTarmac = 2, FfbSensSnow = 3 },
            PrimarySurface = "Gravel",
            AdjustmentWeightRatio = 11,
            AdjustmentFwd = 12,
            AdjustmentRwd = 13,
            AdjustmentAwd = 14,
            AdjustmentGravel = 15,
            AdjustmentTarmac = 16,
            AdjustmentSnow = 17
        };

        // Act
        if (useAsync)
        {
            await expected.SaveAsync();
        }
        else
        {
            expected.Save();
        }

        RootSettings? actual = await RootSettings.LoadAsync();

        // Assert
        string json = (await File.ReadAllTextAsync(SettingsFilePath, TestContext.CancellationToken)).ReplaceLineEndings("\n");
        Assert.StartsWith("{\n  \"", json, "Settings are written indented without leftovers of a previous file.");
        Assert.Contains("\n  \"IsDescriptionVisible\": true,", json);
        Assert.Contains("\"Drivetrain\": 1,", json, "Drivetrain is stored as number.");
        Assert.Contains("\"SelectedCarId\": null,", json, "Unset nullable values are written explicitly.");
        Assert.IsNotNull(actual);
        Assert.AreEqual(expected.IsDescriptionVisible, actual.IsDescriptionVisible);
        Assert.AreEqual(expected.TargetCarId, actual.TargetCarId);
        Assert.AreEqual(expected.PrimarySurface, actual.PrimarySurface);
        Assert.AreEqual(expected.AdjustmentWeightRatio, actual.AdjustmentWeightRatio);
        Assert.AreEqual(expected.AdjustmentFwd, actual.AdjustmentFwd);
        Assert.AreEqual(expected.AdjustmentRwd, actual.AdjustmentRwd);
        Assert.AreEqual(expected.AdjustmentAwd, actual.AdjustmentAwd);
        Assert.AreEqual(expected.AdjustmentGravel, actual.AdjustmentGravel);
        Assert.AreEqual(expected.AdjustmentTarmac, actual.AdjustmentTarmac);
        Assert.AreEqual(expected.AdjustmentSnow, actual.AdjustmentSnow);
        AssertCarSettings(expected.PrimaryCar, actual.PrimaryCar);
        AssertCarSettings(expected.SecondaryCar, actual.SecondaryCar);
    }

    [TestMethod]
    public async Task LoadAsync_SettingsFileLocked_ThrowsSettingsExceptionWrappingIOException()
    {
        // Arrange
        await File.WriteAllTextAsync(SettingsFilePath, "{}", TestContext.CancellationToken);
        RootSettings.SettingsFile.Refresh();

        using (new FileStream(SettingsFilePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            // Act
            SettingsException exception = await Assert.ThrowsExactlyAsync<SettingsException>(RootSettings.LoadAsync);

            // Assert
            Assert.IsInstanceOfType<IOException>(exception.InnerException);
            Assert.AreEqual(string.Format(SettingsTexts.RootSettingsLoadErrorFormat, exception.InnerException.Message), exception.Message);
        }
    }

    // On Unix, file locks are advisory and do not prevent replacing the file by renaming the temporary file over it.
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow(false, DisplayName = "Save: settings file is locked")]
    [DataRow(true, DisplayName = "SaveAsync: settings file is locked")]
    public async Task Save_SettingsFileLocked_ThrowsSettingsExceptionAndKeepsFile(bool useAsync)
    {
        // Arrange
        await File.WriteAllTextAsync(SettingsFilePath, "{}", TestContext.CancellationToken);
        RootSettings.SettingsFile.Refresh();

        using (new FileStream(SettingsFilePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            // Act
            var settings = new RootSettings();
            SettingsException saveException = useAsync
                ? await Assert.ThrowsExactlyAsync<SettingsException>(settings.SaveAsync)
                : Assert.ThrowsExactly<SettingsException>(settings.Save);

            // Assert
            Assert.IsTrue(saveException.InnerException is IOException or UnauthorizedAccessException);
            Assert.AreEqual(string.Format(SettingsTexts.RootSettingsSaveErrorFormat, saveException.InnerException.Message), saveException.Message);
        }

        Assert.AreEqual(
            "{}",
            await File.ReadAllTextAsync(SettingsFilePath, TestContext.CancellationToken),
            "A failed save must not modify the settings file.");
        string[] expectedFiles = [SettingsFilePath];
        Assert.AreSequenceEqual(expectedFiles, Directory.GetFiles(TestWorkingDirectory.Path), "A failed save must remove its temporary file.");
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Save: settings path is a directory")]
    [DataRow(true, DisplayName = "SaveAsync: settings path is a directory")]
    public async Task Save_SettingsPathIsDirectory_ThrowsSettingsExceptionAndLoadAsyncReturnsNull(bool useAsync)
    {
        // Arrange
        Directory.CreateDirectory(SettingsFilePath);
        RootSettings.SettingsFile.Refresh();

        // Act
        var settings = new RootSettings();
        SettingsException exception = useAsync
            ? await Assert.ThrowsExactlyAsync<SettingsException>(settings.SaveAsync)
            : Assert.ThrowsExactly<SettingsException>(settings.Save);
        RootSettings? loaded = await RootSettings.LoadAsync();

        // Assert
        Assert.IsTrue(
            exception.InnerException is UnauthorizedAccessException or IOException,
            "Windows reports UnauthorizedAccessException, Unix reports IOException.");
        Assert.AreEqual(string.Format(SettingsTexts.RootSettingsSaveErrorFormat, exception.InnerException.Message), exception.Message);
        Assert.IsNull(loaded, "A directory is not treated as an existing settings file.");
        Assert.IsEmpty(Directory.GetFiles(TestWorkingDirectory.Path), "A failed save must remove its temporary file.");
    }

    private static string SettingsFilePath => Path.Combine(TestWorkingDirectory.Path, RootSettings.SettingsFile.Name);

    private static void AssertCarSettings(CarSettings expected, CarSettings? actual)
    {
        Assert.IsNotNull(actual);
        Assert.AreEqual(expected.SelectedCarId, actual.SelectedCarId);
        Assert.AreEqual(expected.WeightKg, actual.WeightKg);
        Assert.AreEqual(expected.LockToLockRotation, actual.LockToLockRotation);
        Assert.AreEqual(expected.Drivetrain, actual.Drivetrain);
        Assert.AreEqual(expected.FfbSensGravel, actual.FfbSensGravel);
        Assert.AreEqual(expected.FfbSensTarmac, actual.FfbSensTarmac);
        Assert.AreEqual(expected.FfbSensSnow, actual.FfbSensSnow);
    }
}
