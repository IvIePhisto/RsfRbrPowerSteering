using RsfRbrPowerSteering.Model.Rsf;
using RsfRbrPowerSteering.ViewModel;
using RsfRbrPowerSteering.ViewModel.Commands;
using RsfRbrPowerSteering.ViewModel.Interfaces;

namespace RsfRbrPowerSteering.Model.Tests.Rsf;

[TestClass]
public sealed class ImportCarsCommandTests
{
    public TestContext TestContext { get; set; }

    [TestCleanup]
    public void Cleanup() => TestWorkingDirectory.Clear();

    [TestMethod]
    public async Task ExecuteAsync_ConfirmedImport_SavesAndRefreshesSensitivitiesWithoutOverwritingOtherCars()
    {
        // Arrange
        TestWorkingDirectory.CopyStandardData();
        var importFile = new FileInfo(Path.Combine(TestWorkingDirectory.Path, "import.json"));
        await File.WriteAllTextAsync(importFile.FullName, """{"10":{"Gravel":3333,"Tarmac":2222,"Snow":null}}""", TestContext.CancellationToken);
        var viewModel = new MainViewModel(new CommandManager(), new ConfirmingMessageService(importFile));
        await viewModel.LoadCarsAsync();

        var onDisk = new PersonalData();
        onDisk.ReadFile();
        (int otherCarId, PersonalCarFfbSens otherCarFfbSens, _) = onDisk.GetCars().Single(car => car.CarId == 102);
        var updatedOtherCar = new PersonalCarFfbSens
        {
            Gravel = 4321,
            Tarmac = otherCarFfbSens.Tarmac,
            Snow = otherCarFfbSens.Snow
        };
        onDisk.ApplyFfbSens([(otherCarId, updatedOtherCar)]);
        onDisk.WriteFile();

        // Act
        var command = (ImportCarsCommand)viewModel.Commands.ImportCars;
        await command.ExecuteAsync(null);

        // Assert
        onDisk.ReadFile();
        var savedCars = onDisk.GetCars().ToDictionary(car => car.CarId, car => car.FfbSens);
        (int? Gravel, int? Tarmac, int? Snow) expected = (3333, 2222, null);
        PersonalCarFfbSens imported = savedCars[10];
        Assert.AreEqual(expected, (imported.Gravel, imported.Tarmac, imported.Snow), "Imported car on disk.");

        PersonalCarFfbSens untouched = savedCars[otherCarId];
        Assert.AreEqual((updatedOtherCar.Gravel, updatedOtherCar.Tarmac, updatedOtherCar.Snow),
            (untouched.Gravel, untouched.Tarmac, untouched.Snow), "Unrelated car on disk.");

        FfbSensViewModel displayed = viewModel.Cars.Single(car => car.Id == 10).FfbSensPersonal;
        Assert.AreEqual(expected, (displayed.Gravel, displayed.Tarmac, displayed.Snow), "Imported car in the refreshed view.");
    }

    private sealed class CommandManager : ICommandManager
    {
        public event EventHandler RequerySuggested { add { } remove { } }

        public void InvalidateRequerySuggested() { }
    }

    private sealed class ConfirmingMessageService(FileInfo importFile) : IMessageService
    {
        public bool Ask(string question) => true;

        public FileInfo ChooseExistingFile(DirectoryInfo initialDirectory, string title, string filter, string defaultExtension)
            => importFile;

        public FileInfo? ChooseSaveFile(DirectoryInfo initialDirectory, string title, string filter, string defaultExtension, string fileName)
            => throw new NotSupportedException();

        public void ShowErrorMessage(string message) => throw new InvalidOperationException(message);

        public void ShowExceptionError(Exception exception) => throw new InvalidOperationException("Unexpected command error.", exception);
    }
}
