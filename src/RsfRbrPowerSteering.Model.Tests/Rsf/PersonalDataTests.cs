using RsfRbrPowerSteering.Model.Rsf;
using System.Text.Json;

namespace RsfRbrPowerSteering.Model.Tests.Rsf;

[TestClass]
public sealed class PersonalDataTests
{
    private const string PersonalIni = """
        ; Rallysimfans - Car and stage specific personal options.
        [car10]
        name=Škoda Fabia Rally2 evo
        steeringrotation=540
        forcefeedbacksensitivitytarmac=2715
        forcefeedbacksensitivitygravel=2500
        forcefeedbacksensitivitysnow=1800

        [stage72]
        name=Rally School lessons

        [car11]
        name=Empty values
        steeringrotation=
        forcefeedbacksensitivitytarmac=
        forcefeedbacksensitivitygravel=
        forcefeedbacksensitivitysnow=

        [car12]
        name=Missing keys

        [cars]
        name=Not a car section

        """;

    private static readonly (int CarId, PersonalCarFfbSens FfbSens, int? LockToLockRotation)[] PersonalIniCars =
    [
        (10, new PersonalCarFfbSens { Gravel = 2500, Tarmac = 2715, Snow = 1800 }, 540),
        (11, new PersonalCarFfbSens(), null),
        (12, new PersonalCarFfbSens(), null)
    ];

    private static string IniPath => RsfFiles.PersonalRsfIniFile.FullName;

    private static FileInfo WorkingFile(string name) => new(Path.Combine(TestWorkingDirectory.Path, name));

    [TestInitialize]
    public void Initialize() => File.WriteAllText(IniPath, PersonalIni);

    [TestCleanup]
    public void Cleanup() => TestWorkingDirectory.Clear();

    [TestMethod]
    public async Task Members_BeforeReadFile_ThrowInvalidOperationException()
    {
        // Arrange
        var personalData = new PersonalData();

        // Act & Assert
        Assert.IsFalse(personalData.WasLoaded);
        Assert.AreEqual(
            ModelTexts.PersonalDataNotLoadedError,
            Assert.ThrowsExactly<InvalidOperationException>(() => personalData.GetCars().ToList()).Message);
        Assert.AreEqual(
            ModelTexts.PersonalDataNotLoadedError,
            Assert.ThrowsExactly<InvalidOperationException>(() => personalData.ApplyFfbSens([(10, new PersonalCarFfbSens())])).Message);
        Assert.AreEqual(
            ModelTexts.PersonalDataNotLoadedError,
            (await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => personalData.ExportCarsAsync(WorkingFile("export.json")))).Message);
        Assert.IsFalse(WorkingFile("export.json").Exists, "No export file must be created for unloaded data.");
    }

    [TestMethod]
    public void GetCars_AfterReadFile_ReturnsParsedCarSectionsOnly()
    {
        // Arrange
        File.AppendAllText(IniPath, """
            [car010]
            forcefeedbacksensitivitygravel=invalid

            [car020]
            forcefeedbacksensitivitygravel=invalid

            [car00]
            forcefeedbacksensitivitygravel=invalid

            [car0]
            forcefeedbacksensitivitygravel=123

            """);
        var personalData = new PersonalData();

        // Act
        personalData.ReadFile();
        var cars = personalData.GetCars().ToList();

        // Assert
        Assert.IsTrue(personalData.WasLoaded);
        (int CarId, PersonalCarFfbSens FfbSens, int? LockToLockRotation)[] expected =
        [
            .. PersonalIniCars,
            (0, new PersonalCarFfbSens { Gravel = 123 }, null)
        ];
        Assert.AreSequenceEqual(
            expected,
            cars,
            "Stage, non-numeric and zero-padded car sections are skipped; ordinary car IDs, including zero, remain readable.");
    }

    [TestMethod]
    [DataRow("forcefeedbacksensitivitygravel", "high", DisplayName = "Non-numeric sensitivity")]
    [DataRow("steeringrotation", "540.5", DisplayName = "Non-integer lock-to-lock rotation")]
    public void GetCars_InvalidCarValue_ThrowsPersonalDataExceptionWithCarId(string key, string value)
    {
        // Arrange
        File.AppendAllText(IniPath, $"[car20]\n{key}={value}\n");
        var personalData = new PersonalData();
        personalData.ReadFile();

        // Act & Assert
        PersonalDataException exception = Assert.ThrowsExactly<PersonalDataException>(() => personalData.GetCars().ToList());
        FormatException innerException = Assert.IsInstanceOfType<FormatException>(exception.InnerException);
        Assert.AreEqual(string.Format(ModelTexts.PersonalDataReadCarErrorExceptionFormat, 20, innerException.Message), exception.Message);
    }

    [TestMethod]
    public void ApplyFfbSens_ThenWriteFile_PersistsSensitivitiesOfKnownCarsAndKeepsOtherContent()
    {
        // Arrange
        var personalData = new PersonalData();
        personalData.ReadFile();

        // Act
        personalData.ApplyFfbSens(
        [
            (10, new PersonalCarFfbSens { Gravel = 1, Tarmac = 2, Snow = null }),
            (12, new PersonalCarFfbSens { Gravel = 3, Tarmac = null, Snow = 4 }),
            (99, new PersonalCarFfbSens { Gravel = 5, Tarmac = 5, Snow = 5 })
        ]);
        personalData.WriteFile();

        // Assert
        var reloaded = new PersonalData();
        reloaded.ReadFile();
        (int CarId, PersonalCarFfbSens FfbSens, int? LockToLockRotation)[] expected =
        [
            (10, new PersonalCarFfbSens { Gravel = 1, Tarmac = 2, Snow = null }, 540),
            (11, new PersonalCarFfbSens(), null),
            (12, new PersonalCarFfbSens { Gravel = 3, Tarmac = null, Snow = 4 }, null)
        ];
        Assert.AreSequenceEqual(expected, reloaded.GetCars().ToList());

        string[] lines = File.ReadAllLines(IniPath);
        Assert.Contains("name=Škoda Fabia Rally2 evo", lines, "Non-ASCII text must survive the UTF-8 round trip.");
        Assert.Contains("forcefeedbacksensitivitygravel=1", lines, "Values are written without spaces around '='.");
        Assert.Contains("forcefeedbacksensitivitysnow=", lines, "A null sensitivity is written as an empty value.");
        Assert.Contains("[stage72]", lines);
        Assert.Contains("[cars]", lines);
        Assert.DoesNotContain("[car99]", lines, "Cars missing in the personal file must not be added.");
    }

    [TestMethod]
    [DataRow(false, DisplayName = "New file")]
    [DataRow(true, DisplayName = "Overwrites longer existing file")]
    public async Task ExportCarsAsync_AfterReadFile_WritesSensitivitiesByCarIdAsJson(bool existingLongerFile)
    {
        // Arrange
        var personalData = new PersonalData();
        personalData.ReadFile();
        FileInfo exportFile = WorkingFile("export.json");
        if (existingLongerFile)
        {
            File.WriteAllText(exportFile.FullName, new string('x', 1000));
        }

        // Act
        await personalData.ExportCarsAsync(exportFile);

        // Assert
        Assert.AreEqual(
            """{"10":{"Gravel":2500,"Tarmac":2715,"Snow":1800},"11":{"Gravel":null,"Tarmac":null,"Snow":null},"12":{"Gravel":null,"Tarmac":null,"Snow":null}}""",
            File.ReadAllText(exportFile.FullName));
    }

    [TestMethod]
    public async Task ExportCarsAsync_UnwritableFile_ThrowsPersonalDataException()
    {
        // Arrange
        var personalData = new PersonalData();
        personalData.ReadFile();
        FileInfo exportFile = WorkingFile(Path.Combine("missing-directory", "export.json"));

        // Act & Assert
        PersonalDataException exception = await Assert.ThrowsExactlyAsync<PersonalDataException>(
            () => personalData.ExportCarsAsync(exportFile));
        DirectoryNotFoundException innerException = Assert.IsInstanceOfType<DirectoryNotFoundException>(exception.InnerException);
        Assert.AreEqual(string.Format(ModelTexts.PersonalDataExportCarsErrorFormat, innerException.Message), exception.Message);
    }

    [TestMethod]
    public async Task ImportCarsAsync_ValidFile_AppliesSensitivitiesOfKnownCarsInMemoryOnly()
    {
        // Arrange
        var personalData = new PersonalData();
        personalData.ReadFile();
        FileInfo importFile = WorkingFile("import.json");
        File.WriteAllText(
            importFile.FullName,
            """{"11":{"Gravel":5,"Tarmac":null,"Snow":7},"99":{"Gravel":1,"Tarmac":1,"Snow":1}}""");

        // Act
        await personalData.ImportCarsAsync(importFile);

        // Assert
        (int CarId, PersonalCarFfbSens FfbSens, int? LockToLockRotation)[] expected =
        [
            PersonalIniCars[0],
            (11, new PersonalCarFfbSens { Gravel = 5, Tarmac = null, Snow = 7 }, null),
            PersonalIniCars[2]
        ];
        Assert.AreSequenceEqual(expected, personalData.GetCars().ToList(), "Only car 11 changes; unknown car 99 is ignored.");
        Assert.AreEqual(PersonalIni, File.ReadAllText(IniPath), "Importing must not write the personal file.");
    }

    [TestMethod]
    [DataRow(nameof(ModelTexts.PersonalDataImportCarsNotFoundFormat), null, null, DisplayName = "File does not exist")]
    [DataRow(nameof(ModelTexts.PersonalDataImportCarsErrorFormat), "{ not json", nameof(JsonException), DisplayName = "File is not valid JSON")]
    [DataRow(nameof(ModelTexts.PersonalDataImportCarsNullFormat), "null", null, DisplayName = "File contains JSON null")]
    public async Task ImportCarsAsync_InvalidFile_ThrowsPersonalDataException(
        string expectedMessageFormatName,
        string? content,
        string? expectedInnerExceptionTypeName)
    {
        // Arrange
        var personalData = new PersonalData();
        personalData.ReadFile();
        FileInfo importFile = WorkingFile("import.json");

        if (content != null)
        {
            File.WriteAllText(importFile.FullName, content);
        }

        string expectedMessageFormat = ModelTexts.ResourceManager.GetString(expectedMessageFormatName, ModelTexts.Culture)
            ?? throw new InvalidOperationException($"Missing resource {expectedMessageFormatName}.");

        // Act & Assert
        PersonalDataException exception = await Assert.ThrowsExactlyAsync<PersonalDataException>(
            () => personalData.ImportCarsAsync(importFile));
        Assert.AreEqual(expectedInnerExceptionTypeName, exception.InnerException?.GetType().Name);
        Assert.AreEqual(
            string.Format(expectedMessageFormat, importFile.FullName, exception.InnerException?.Message),
            exception.Message);
        Assert.AreSequenceEqual(PersonalIniCars, personalData.GetCars().ToList(), "A failed import must not change any car.");
    }
}
