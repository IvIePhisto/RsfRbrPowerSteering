using RsfRbrPowerSteering.Model.Rsf;
using RsfRbrPowerSteering.Settings;
using System.Text.Json;

namespace RsfRbrPowerSteering.ViewModel.Tests;

[TestClass]
public sealed class ReloadRecoveryTests
{
    [TestInitialize]
    public void Initialize() => TestWorkingDirectory.Clear();

    [TestMethod]
    public void Load_MalformedSettings_PreservesFileWhenShutdownInterruptsStartup()
    {
        TestRsfData.WriteStandard();
        const string malformedSettings = "{\"TargetCarId\":";
        File.WriteAllText(RootSettings.SettingsFile.FullName, malformedSettings);
        var fixture = new ViewModelFixture();

        Exception exception = Assert.ContainsSingle(ViewModelFixture.Execute(fixture.ViewModel.Commands.Load));

        Assert.IsInstanceOfType<SettingsException>(exception);
        Assert.IsFalse(fixture.ViewModel.HandleShutdown(), "Shutdown must skip persistence after settings initialization fails.");
        Assert.AreEqual(malformedSettings, File.ReadAllText(RootSettings.SettingsFile.FullName));
    }

    [TestMethod]
    public void Load_MalformedSettings_ResetAndEdited_ReplacesBrokenFileOnShutdown()
    {
        TestRsfData.WriteStandard();
        File.WriteAllText(RootSettings.SettingsFile.FullName, "{\"TargetCarId\":");
        var fixture = new ViewModelFixture();
        MainViewModel viewModel = fixture.ViewModel;
        Exception loadException = Assert.ContainsSingle(ViewModelFixture.Execute(viewModel.Commands.Load));
        Assert.IsInstanceOfType<SettingsException>(loadException);

        Assert.IsEmpty(ViewModelFixture.Execute(viewModel.Commands.ResetToDefaults));
        viewModel.IsDescriptionVisible = false;
        viewModel.Adjustments.WeightRatio = 37;

        Assert.IsTrue(viewModel.HandleShutdown(), "An explicit reset establishes settings that are safe to persist.");
        RootSettings? savedSettings = JsonSerializer.Deserialize<RootSettings>(File.ReadAllText(RootSettings.SettingsFile.FullName));
        Assert.IsNotNull(savedSettings);
        Assert.IsFalse(savedSettings.IsDescriptionVisible);
        Assert.AreEqual(37, savedSettings.AdjustmentWeightRatio);
    }

    [TestMethod]
    public void Load_MalformedCache_LeavesLoadRetryableAndSucceedsAfterRepair()
    {
        TestRsfData.WriteStandard();
        File.WriteAllText(RsfFiles.CarsFile.FullName, "{");
        var fixture = new ViewModelFixture();
        MainViewModel viewModel = fixture.ViewModel;

        Exception exception = Assert.ContainsSingle(ViewModelFixture.Execute(viewModel.Commands.Load));
        Assert.IsInstanceOfType<JsonException>(exception);
        Assert.IsFalse(viewModel.IsExclusiveCommandRunning);
        Assert.IsTrue(viewModel.Commands.Load.CanExecute(null));
        Assert.IsFalse(viewModel.Commands.ApplyScaling.CanExecute(null));

        TestRsfData.WriteCars(TestRsfData.StandardCars);
        Assert.IsEmpty(ViewModelFixture.Execute(viewModel.Commands.Load));
        Assert.AreSequenceEqual([0, 1, 2, 3, 5, 6], viewModel.Cars.Select(car => car.Id));
        Assert.IsFalse(viewModel.Commands.Load.CanExecute(null));
        Assert.IsTrue(viewModel.Commands.ApplyScaling.CanExecute(null));
    }

    [TestMethod]
    public void ReloadCars_MalformedCache_DisablesScalingUntilSuccessfulReload()
    {
        var fixture = ViewModelFixture.CreateLoaded();
        MainViewModel viewModel = fixture.ViewModel;
        Assert.IsTrue(viewModel.Commands.ApplyScaling.CanExecute(null));
        File.WriteAllText(RsfFiles.CarsFile.FullName, "{");

        Exception exception = Assert.ContainsSingle(ViewModelFixture.Execute(viewModel.Commands.ReloadCars));
        Assert.IsInstanceOfType<JsonException>(exception);
        Assert.IsFalse(viewModel.Commands.ApplyScaling.CanExecute(null));
        Assert.IsTrue(viewModel.Commands.ReloadCars.CanExecute(null));

        Assert.IsEmpty(ViewModelFixture.Execute(viewModel.Commands.ResetToDefaults));
        Assert.IsFalse(viewModel.Commands.ApplyScaling.CanExecute(null), "Resetting defaults does not validate a failed reload.");

        TestRsfData.WriteCars(TestRsfData.StandardCars);
        Assert.IsEmpty(ViewModelFixture.Execute(viewModel.Commands.ReloadCars));
        Assert.IsTrue(viewModel.Commands.ApplyScaling.CanExecute(null));
    }

    [TestMethod]
    public void ReloadCars_AfterNoKnownPersonalCars_RecoversScalingAndUpdatedValues()
    {
        var fixture = ViewModelFixture.CreateLoaded();
        MainViewModel viewModel = fixture.ViewModel;
        TestRsfData.WritePersonalCars(new TestRsfData.PersonalCar(99, 100, 100, 100));

        Assert.IsEmpty(ViewModelFixture.Execute(viewModel.Commands.ReloadCars));
        Assert.IsFalse(viewModel.Commands.ApplyScaling.CanExecute(null));

        TestRsfData.WritePersonalCars(
            new TestRsfData.PersonalCar(1, 123, 234, 345),
            new TestRsfData.PersonalCar(3, 500, 500, 500));

        Assert.IsEmpty(ViewModelFixture.Execute(viewModel.Commands.ReloadCars));
        Assert.AreSequenceEqual([0, 1, 3], viewModel.Cars.Select(car => car.Id));
        Assert.AreEqual(123, fixture.Car(1).FfbSensPersonal.Gravel);
        Assert.AreEqual(234, fixture.Car(1).FfbSensPersonal.Tarmac);
        Assert.AreEqual(345, fixture.Car(1).FfbSensPersonal.Snow);
        Assert.IsTrue(viewModel.Commands.ApplyScaling.CanExecute(null));
        Assert.IsFalse(viewModel.IsExclusiveCommandRunning);
    }

    [TestMethod]
    public void Load_NoKnownPersonalCars_CanRecoverWhenPersonalCarsBecomeKnown()
    {
        TestRsfData.WriteCars(TestRsfData.StandardCars);
        TestRsfData.WritePersonalCars(new TestRsfData.PersonalCar(99, 100, 100, 100));
        var fixture = new ViewModelFixture();
        MainViewModel viewModel = fixture.ViewModel;

        Assert.IsEmpty(ViewModelFixture.Execute(viewModel.Commands.Load));
        Assert.AreSequenceEqual([ViewModelTexts.NoPersonalCarsKnownToRsfError], fixture.MessageService.Errors);
        Assert.IsFalse(viewModel.Commands.ApplyScaling.CanExecute(null));

        TestRsfData.WritePersonalCars(new TestRsfData.PersonalCar(1, 100, 200, 300));
        Assert.IsEmpty(ViewModelFixture.Execute(viewModel.Commands.ReloadCars));

        Assert.AreSequenceEqual([0, 1], viewModel.Cars.Select(car => car.Id));
        Assert.AreSequenceEqual([540], viewModel.LockToLockRotations.Select(rotation => rotation.IntValue));
        Assert.AreEqual(100, fixture.Car(1).FfbSensPersonal.Gravel);
        Assert.IsTrue(viewModel.Commands.ApplyScaling.CanExecute(null));
        Assert.AreEqual(CarTemplateViewModel.FfbSensDefault, fixture.Car(1).FfbSensCalculated.Gravel, "Defaults flow through to the calculation.");

        viewModel.PrimaryTemplate.FfbSensGravel = 400;
        viewModel.SecondaryTemplate.FfbSensGravel = 400;

        Assert.AreEqual(400, fixture.Car(1).FfbSensCalculated.Gravel, "Recalculation resumes after the first successful reload.");
    }
}
