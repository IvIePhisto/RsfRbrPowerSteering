using System.Windows.Input;

namespace RsfRbrPowerSteering.ViewModel.Tests;

[TestClass]
public sealed class ViewModelCommandsTests
{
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
            commands.Exit,
            commands.ApplyScaling,
            commands.ResetToDefaults,
            commands.ClearFfbSens
        ];

        Assert.IsTrue(exclusiveCommands.All(command => command.CanExecute(null)));
        Assert.IsFalse(commands.SetPrimarySurfaceNull.CanExecute(null), "Requires a primary surface.");
        Assert.IsTrue(commands.ToggleDescriptionVisibility.CanExecute(null));

        viewModel.Adjustments.IsPrimarySurfaceTarmac = true;
        viewModel.PrimaryTemplate.FfbSensTarmac = null;

        Assert.IsTrue(commands.SetPrimarySurfaceNull.CanExecute(null));
        Assert.IsFalse(commands.ApplyScaling.CanExecute(null), "Requires all primary template sensitivities.");

        viewModel.PrimaryTemplate.FfbSensTarmac = 300;
        viewModel.SecondaryTemplate.FfbSensTarmac = null;

        Assert.IsFalse(commands.ApplyScaling.CanExecute(null), "Requires all secondary template sensitivities.");

        viewModel.SecondaryTemplate.FfbSensTarmac = 300;
        List<string?> changes = ViewModelFixture.RecordPropertyChanges(viewModel);
        viewModel.IsExclusiveCommandRunning = true;
        viewModel.IsExclusiveCommandRunning = true;

        Assert.AreSequenceEqual(["IsExclusiveCommandRunning", "IsNoExclusiveCommandRunning"], changes, "Unchanged values are not notified.");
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
        EventHandler handler = (_, _) => { };

        commands.ApplyScaling.CanExecuteChanged += handler;
        commands.Exit.CanExecuteChanged += handler;
        commands.ToggleDescriptionVisibility.CanExecuteChanged += handler;

        Assert.AreSequenceEqual([handler, handler], fixture.CommandManager.RequerySuggestedHandlers);

        commands.ApplyScaling.CanExecuteChanged -= handler;
        commands.Exit.CanExecuteChanged -= handler;
        commands.ToggleDescriptionVisibility.CanExecuteChanged -= handler;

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
        Assert.AreEqual(100, adjustments.Tarmac);
        Assert.IsFalse(fixture.ViewModel.Commands.SetPrimarySurfaceNull.CanExecute(null));
        Assert.AreEqual(1, fixture.CommandManager.InvalidateRequerySuggestedCount);
    }
}
