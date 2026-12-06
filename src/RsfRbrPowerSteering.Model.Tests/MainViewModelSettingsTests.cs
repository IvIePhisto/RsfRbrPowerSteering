using RsfRbrPowerSteering.Settings;
using RsfRbrPowerSteering.ViewModel;
using RsfRbrPowerSteering.ViewModel.Interfaces;

namespace RsfRbrPowerSteering.Model.Tests;

[TestClass]
public sealed class MainViewModelSettingsTests
{
    public TestContext TestContext { get; set; }

    [TestCleanup]
    public void Cleanup() => TestWorkingDirectory.Clear();

    [TestMethod]
    public async Task LoadSettingsAsync_MissingOrNullCarSection_LeavesThatTemplateUnchanged()
    {
        // Arrange
        var viewModel = new MainViewModel(new CommandManager(), new UnusedMessageService());
        string settingsPath = RootSettings.SettingsFile.FullName;
        await File.WriteAllTextAsync(
            settingsPath,
            """{ "PrimaryCar": null, "SecondaryCar": { "WeightKg": 1234, "Drivetrain": 1 } }""",
            TestContext.CancellationToken);

        // Act
        await viewModel.LoadSettingsAsync();

        // Assert
        Assert.AreEqual(CarTemplateViewModel.WeightKgMinimum, viewModel.PrimaryTemplate.WeightKg);
        Assert.IsTrue(viewModel.PrimaryTemplate.IsDrivetrainFwd);
        Assert.AreEqual(1234, viewModel.SecondaryTemplate.WeightKg);
        Assert.IsTrue(viewModel.SecondaryTemplate.IsDrivetrainRwd);

        // Arrange
        await File.WriteAllTextAsync(
            settingsPath,
            """{ "PrimaryCar": { "WeightKg": 2345, "Drivetrain": 2 } }""",
            TestContext.CancellationToken);

        // Act
        await viewModel.LoadSettingsAsync();

        // Assert
        Assert.AreEqual(2345, viewModel.PrimaryTemplate.WeightKg);
        Assert.IsTrue(viewModel.PrimaryTemplate.IsDrivetrainAwd);
        Assert.AreEqual(1234, viewModel.SecondaryTemplate.WeightKg);
        Assert.IsTrue(viewModel.SecondaryTemplate.IsDrivetrainRwd);
    }

    [TestMethod]
    public async Task LoadSettingsAsync_UndefinedDrivetrain_UsesForwardAndAppliesOtherValues()
    {
        // Arrange
        var viewModel = new MainViewModel(new CommandManager(), new UnusedMessageService());
        await File.WriteAllTextAsync(
            RootSettings.SettingsFile.FullName,
            """{ "PrimaryCar": { "WeightKg": 2345, "Drivetrain": 5 } }""",
            TestContext.CancellationToken);

        // Act
        await viewModel.LoadSettingsAsync();

        // Assert
        Assert.AreEqual(2345, viewModel.PrimaryTemplate.WeightKg);
        Assert.IsTrue(viewModel.PrimaryTemplate.IsDrivetrainFwd);
        Assert.IsFalse(viewModel.PrimaryTemplate.IsDrivetrainRwd);
        Assert.IsFalse(viewModel.PrimaryTemplate.IsDrivetrainAwd);
    }

    [TestMethod]
    public async Task LoadSettingsAsync_SurfaceNameIsCaseInsensitiveAndInvalidValuesAreIgnored()
    {
        // Arrange
        var viewModel = new MainViewModel(new CommandManager(), new UnusedMessageService());
        viewModel.Adjustments.PrimarySurface = SurfaceKind.Gravel;
        string settingsPath = RootSettings.SettingsFile.FullName;

        // Act
        await File.WriteAllTextAsync(settingsPath, """{ "PrimarySurface": "tarmac" }""", TestContext.CancellationToken);
        await viewModel.LoadSettingsAsync();

        // Assert
        Assert.AreEqual(SurfaceKind.Tarmac, viewModel.Adjustments.PrimarySurface);

        // Arrange, act, and assert
        await File.WriteAllTextAsync(settingsPath, """{ "PrimarySurface": "unknown" }""", TestContext.CancellationToken);
        await viewModel.LoadSettingsAsync();
        Assert.AreEqual(SurfaceKind.Tarmac, viewModel.Adjustments.PrimarySurface);

        await File.WriteAllTextAsync(settingsPath, """{ "PrimarySurface": "99" }""", TestContext.CancellationToken);
        await viewModel.LoadSettingsAsync();
        Assert.AreEqual(SurfaceKind.Tarmac, viewModel.Adjustments.PrimarySurface);

        await File.WriteAllTextAsync(settingsPath, """{ "PrimarySurface": "" }""", TestContext.CancellationToken);
        await viewModel.LoadSettingsAsync();
        Assert.IsNull(viewModel.Adjustments.PrimarySurface, "An empty value continues to clear the surface selection.");
    }

    private sealed class CommandManager : ICommandManager
    {
        public event EventHandler RequerySuggested
        {
            add { }
            remove { }
        }

        public void InvalidateRequerySuggested() { }
    }

    private sealed class UnusedMessageService : IMessageService
    {
        public bool Ask(string question) => throw new NotSupportedException();

        public FileInfo? ChooseExistingFile(DirectoryInfo initialDirectory, string title, string filter, string defaultExtension)
            => throw new NotSupportedException();

        public FileInfo? ChooseSaveFile(DirectoryInfo initialDirectory, string title, string filter, string defaultExtension, string fileName)
            => throw new NotSupportedException();

        public void ShowErrorMessage(string message) => throw new InvalidOperationException(message);

        public void ShowExceptionError(Exception exception) => throw new InvalidOperationException("Unexpected message-service call.", exception);
    }
}
