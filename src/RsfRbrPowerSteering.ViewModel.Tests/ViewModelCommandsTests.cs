using RsfRbrPowerSteering.Model.Rsf;
using RsfRbrPowerSteering.ViewModel.Commands;
using System.ComponentModel;
using System.Reflection;
using System.Text.Json;
using System.Windows.Input;

namespace RsfRbrPowerSteering.ViewModel.Tests;

[TestClass]
public sealed class ViewModelCommandsTests
{
    public TestContext TestContext { get; set; }

    [TestInitialize]
    public void TestInitialize()
        => TestWorkingDirectory.Clear();

    [TestMethod]
    public void CanExecute_ExclusiveCommandRunningOrPreconditionsMissing_ReturnsFalse()
    {
        var fixture = new ViewModelFixture();
        MainViewModel viewModel = fixture.ViewModel;
        Commands.ViewModelCommands commands = viewModel.Commands;
        ICommand[] exclusiveCommands =
        [
            commands.Load,
            commands.ReloadCars,
            commands.ExportCars,
            commands.ImportCars,
            commands.ApplyScaling,
            commands.ResetToDefaults,
            commands.ClearFfbSens
        ];

        Assert.IsTrue(exclusiveCommands
            .Where(command => command != commands.ApplyScaling)
            .All(command => command.CanExecute(null)));
        Assert.IsFalse(commands.ApplyScaling.CanExecute(null), "Scaling requires loaded cars.");
        Assert.IsFalse(commands.SetPrimarySurfaceNull.CanExecute(null), "Requires a primary surface.");
        Assert.IsTrue(commands.ToggleDescriptionVisibility.CanExecute(null));

        var loadedFixture = ViewModelFixture.CreateLoaded();
        MainViewModel loadedViewModel = loadedFixture.ViewModel;
        loadedViewModel.Adjustments.IsPrimarySurfaceTarmac = true;
        loadedViewModel.PrimaryTemplate.FfbSensTarmac = null;

        Assert.IsTrue(loadedViewModel.Commands.SetPrimarySurfaceNull.CanExecute(null));
        Assert.IsFalse(loadedViewModel.Commands.ApplyScaling.CanExecute(null), "Requires all primary template sensitivities.");

        loadedViewModel.PrimaryTemplate.FfbSensTarmac = 300;
        loadedViewModel.SecondaryTemplate.FfbSensTarmac = null;

        Assert.IsFalse(loadedViewModel.Commands.ApplyScaling.CanExecute(null), "Requires all secondary template sensitivities.");

        loadedViewModel.SecondaryTemplate.FfbSensTarmac = 300;
        Assert.IsTrue(loadedViewModel.Commands.ApplyScaling.CanExecute(null));
        List<string?> changes = ViewModelFixture.RecordPropertyChanges(viewModel);
        viewModel.IsExclusiveCommandRunning = true;
        viewModel.IsExclusiveCommandRunning = true;

        Assert.AreSequenceEqual(
            [nameof(MainViewModel.IsExclusiveCommandRunning), nameof(MainViewModel.IsNoExclusiveCommandRunning)],
            changes,
            "Unchanged values are not notified.");
        Assert.IsFalse(viewModel.IsNoExclusiveCommandRunning);

        Assert.IsTrue(exclusiveCommands.All(command => !command.CanExecute(null)));
        Assert.IsFalse(commands.SetPrimarySurfaceNull.CanExecute(null));
        Assert.IsTrue(commands.ToggleDescriptionVisibility.CanExecute(null));
    }

    [TestMethod]
    public void CanExecuteChanged_HandlersAddedAndRemoved_ForwardsToCommandManager()
    {
        var fixture = new ViewModelFixture();
        Commands.ViewModelCommands commands = fixture.ViewModel.Commands;
        static void Handler(object? sender, EventArgs e)
        {
        }

        commands.ApplyScaling.CanExecuteChanged += Handler;
        commands.Load.CanExecuteChanged += Handler;
        commands.ToggleDescriptionVisibility.CanExecuteChanged += Handler;

        Assert.AreSequenceEqual([Handler, Handler], fixture.CommandManager.RequerySuggestedHandlers);

        commands.ApplyScaling.CanExecuteChanged -= Handler;
        commands.Load.CanExecuteChanged -= Handler;
        commands.ToggleDescriptionVisibility.CanExecuteChanged -= Handler;

        Assert.IsEmpty(fixture.CommandManager.RequerySuggestedHandlers);
    }

    [TestMethod]
    public void SetPrimarySurfaceNull_Executed_ClearsPrimarySurfaceAndRequestsRequery()
    {
        var fixture = new ViewModelFixture();
        AdjustmentsViewModel adjustments = fixture.ViewModel.Adjustments;
        adjustments.IsPrimarySurfaceGravel = true;
        adjustments.Tarmac = 50;

        IReadOnlyList<Exception> exceptions = ViewModelFixture.Execute(fixture.ViewModel.Commands.SetPrimarySurfaceNull);

        Assert.IsEmpty(exceptions);
        Assert.IsNull(adjustments.PrimarySurface);
        Assert.AreEqual(AdjustmentsViewModel.AdjustmentDefault, adjustments.Tarmac);
        Assert.IsFalse(fixture.ViewModel.Commands.SetPrimarySurfaceNull.CanExecute(null));
        Assert.AreEqual(1, fixture.CommandManager.InvalidateRequerySuggestedCount);
    }

    [TestMethod]
    public void ExclusiveCommand_Exception_ResetsRunningFlagsAndRequestsRequeryBeforeSurfacing()
    {
        var fixture = ViewModelFixture.CreateLoaded();
        fixture.MessageService.ChosenFile = new FileInfo(Path.Combine(TestWorkingDirectory.Path, "missing-directory", "export.json"));
        int initialRequeryCount = fixture.CommandManager.InvalidateRequerySuggestedCount;
        ICommand command = fixture.ViewModel.Commands.ExportCars;
        List<string?> commandChanges = ViewModelFixture.RecordPropertyChanges((INotifyPropertyChanged)command);
        List<string?> viewModelChanges = ViewModelFixture.RecordPropertyChanges(fixture.ViewModel);
        MethodInfo setIsRunning = command.GetType().GetProperty(nameof(AsyncCommandBase.IsRunning))!.GetSetMethod(nonPublic: true)!;
        setIsRunning.Invoke(command, [false]);
        Assert.IsEmpty(commandChanges);
        setIsRunning.Invoke(command, [true]);
        setIsRunning.Invoke(command, [true]);
        Assert.AreSequenceEqual([nameof(AsyncCommandBase.IsRunning)], commandChanges, "Setting IsRunning to the same value does not notify.");
        setIsRunning.Invoke(command, [false]);
        commandChanges.Clear();

        IReadOnlyList<Exception> exceptions = ViewModelFixture.Execute(command);

        PersonalDataException exception = Assert.IsInstanceOfType<PersonalDataException>(Assert.ContainsSingle(exceptions));
        Assert.IsInstanceOfType<DirectoryNotFoundException>(exception.InnerException);
        Assert.IsFalse((bool?)command.GetType().GetProperty(nameof(AsyncCommandBase.IsRunning))!.GetValue(command));
        Assert.IsFalse(fixture.ViewModel.IsExclusiveCommandRunning);
        Assert.IsTrue(fixture.ViewModel.IsNoExclusiveCommandRunning);
        Assert.AreSequenceEqual([nameof(AsyncCommandBase.IsRunning), nameof(AsyncCommandBase.IsRunning)], commandChanges);
        Assert.AreSequenceEqual(
            [
                nameof(MainViewModel.IsExclusiveCommandRunning),
                nameof(MainViewModel.IsNoExclusiveCommandRunning),
                nameof(MainViewModel.IsExclusiveCommandRunning),
                nameof(MainViewModel.IsNoExclusiveCommandRunning)
            ],
            viewModelChanges);
        Assert.AreEqual(initialRequeryCount + 1, fixture.CommandManager.InvalidateRequerySuggestedCount);
    }

    [TestMethod]
    [DataRow(null, DisplayName = "Missing import file")]
    [DataRow("{", DisplayName = "Malformed import JSON")]
    public void ImportCars_InvalidFile_PreservesDiskDataAndResetsRunningFlags(string? contents)
    {
        var fixture = ViewModelFixture.CreateLoaded();
        var importFile = new FileInfo(Path.Combine(TestWorkingDirectory.Path, "import.json"));
        if (contents != null)
        {
            File.WriteAllText(importFile.FullName, contents);
        }

        fixture.MessageService.ChosenFile = importFile;
        string iniBefore = TestRsfData.ReadPersonalIniText();
        ICommand command = fixture.ViewModel.Commands.ImportCars;

        IReadOnlyList<Exception> exceptions = ViewModelFixture.Execute(command);

        Assert.IsInstanceOfType<PersonalDataException>(Assert.ContainsSingle(exceptions));
        Assert.AreEqual(iniBefore, TestRsfData.ReadPersonalIniText());
        Assert.IsFalse(fixture.ViewModel.IsExclusiveCommandRunning);
        Assert.IsFalse((bool?)command.GetType().GetProperty(nameof(AsyncCommandBase.IsRunning))!.GetValue(command));
        Assert.IsTrue(command.CanExecute(null));
    }

    [TestMethod]
    public void ImportCars_PersonalIniWriteBlocked_PreservesDiskDataResetsFlagsAndAllowsRetry()
    {
        var fixture = ViewModelFixture.CreateLoaded();
        var importFile = new FileInfo(Path.Combine(TestWorkingDirectory.Path, "import.json"));
        File.WriteAllText(importFile.FullName, """{"2":{"Gravel":111,"Tarmac":222,"Snow":333}}""");
        fixture.MessageService.ChosenFile = importFile;
        string iniBefore = TestRsfData.ReadPersonalIniText();
        ICommand command = fixture.ViewModel.Commands.ImportCars;
        IReadOnlyList<Exception> exceptions;

        using (var lockedIni = new FileStream(RsfFiles.PersonalRsfIniFile.FullName, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            exceptions = ViewModelFixture.Execute(command);
        }

        Assert.IsInstanceOfType<IOException>(Assert.ContainsSingle(exceptions));
        Assert.AreEqual(iniBefore, TestRsfData.ReadPersonalIniText());
        Assert.IsFalse(fixture.ViewModel.IsExclusiveCommandRunning);
        Assert.IsFalse((bool?)command.GetType().GetProperty(nameof(AsyncCommandBase.IsRunning))!.GetValue(command));
        Assert.IsTrue(command.CanExecute(null));
        Assert.IsNull(fixture.Car(2).FfbSensPersonal.Gravel);

        var exportFile = new FileInfo(Path.Combine(TestWorkingDirectory.Path, "after-failed-import.json"));
        fixture.MessageService.ChosenFile = exportFile;
        Assert.IsEmpty(ViewModelFixture.Execute(fixture.ViewModel.Commands.ExportCars));
        Dictionary<int, PersonalCarFfbSens>? exported = JsonSerializer.Deserialize<Dictionary<int, PersonalCarFfbSens>>(File.ReadAllText(exportFile.FullName));
        Assert.IsNotNull(exported);
        Assert.AreEqual(default, exported[2], "Export must not expose the unsaved import.");
        Assert.AreEqual(TestRsfData.FfbSens(100, 200, 300), exported[1]);

        fixture.MessageService.ChosenFile = importFile;
        Assert.IsEmpty(ViewModelFixture.Execute(command));
        Assert.AreEqual(TestRsfData.FfbSens(111, 222, 333), TestRsfData.ReadPersonalFfbSens()[2]);
        Assert.AreEqual(111, fixture.Car(2).FfbSensPersonal.Gravel);
    }

    [TestMethod]
    public void ImportCars_PersistedButReloadFails_ExportsPersistedValues()
    {
        var fixture = ViewModelFixture.CreateLoaded();
        var importFile = new FileInfo(Path.Combine(TestWorkingDirectory.Path, "import.json"));
        File.WriteAllText(importFile.FullName, """{"2":{"Gravel":111,"Tarmac":222,"Snow":333}}""");
        fixture.MessageService.ChosenFile = importFile;
        File.WriteAllText(RsfFiles.CarsFile.FullName, "{");

        IReadOnlyList<Exception> exceptions = ViewModelFixture.Execute(fixture.ViewModel.Commands.ImportCars);

        Assert.IsInstanceOfType<JsonException>(Assert.ContainsSingle(exceptions));
        Assert.AreEqual(TestRsfData.FfbSens(111, 222, 333), TestRsfData.ReadPersonalFfbSens()[2]);
        Assert.IsNull(fixture.Car(2).FfbSensPersonal.Gravel, "The failed reload has not refreshed the displayed data.");
        Assert.IsFalse(fixture.ViewModel.IsExclusiveCommandRunning);

        var exportFile = new FileInfo(Path.Combine(TestWorkingDirectory.Path, "after-persisted-import.json"));
        fixture.MessageService.ChosenFile = exportFile;
        Assert.IsEmpty(ViewModelFixture.Execute(fixture.ViewModel.Commands.ExportCars));
        Dictionary<int, PersonalCarFfbSens>? exported = JsonSerializer.Deserialize<Dictionary<int, PersonalCarFfbSens>>(File.ReadAllText(exportFile.FullName));
        Assert.IsNotNull(exported);
        Assert.AreEqual(TestRsfData.FfbSens(111, 222, 333), exported[2]);
    }
}
