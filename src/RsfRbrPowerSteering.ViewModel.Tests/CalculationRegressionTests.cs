using RsfRbrPowerSteering.Settings;

namespace RsfRbrPowerSteering.ViewModel.Tests;

[TestClass]
public sealed class CalculationRegressionTests
{
    [TestInitialize]
    public void Initialize() => TestWorkingDirectory.Clear();

    [TestMethod]
    public void Load_OutOfRangeStoredAdjustments_ClampsEachAppliedValue()
    {
        TestRsfData.WriteStandard();
        File.WriteAllText(
            RootSettings.SettingsFile.FullName,
            """{"AdjustmentWeightRatio":-1,"AdjustmentFwd":1001,"AdjustmentGravel":5}""");
        var fixture = new ViewModelFixture();

        Assert.IsEmpty(ViewModelFixture.Execute(fixture.ViewModel.Commands.Load));

        AdjustmentsViewModel adjustments = fixture.ViewModel.Adjustments;
        Assert.AreEqual(0, adjustments.WeightRatio);
        Assert.AreEqual(1000, adjustments.Fwd);
        Assert.AreEqual(10, adjustments.Gravel);
        Assert.AreEqual(100, adjustments.Rwd);
    }

    [TestMethod]
    public void ReloadCars_ChangedPersonalRotation_RecalculatesEachSurface()
    {
        TestRsfData.WriteCars(TestRsfData.StandardCars);
        TestRsfData.WritePersonalCars(
        [
            .. TestRsfData.StandardPersonalCars
                .Select(car => car.Id == 6 ? car with { SteeringRotation = null } : car)
        ]);
        var fixture = new ViewModelFixture();
        Assert.IsEmpty(ViewModelFixture.Execute(fixture.ViewModel.Commands.Load));
        MainViewModel viewModel = fixture.ViewModel;
        viewModel.PrimaryTemplate.SelectedCarId = 1;
        viewModel.SecondaryTemplate.SelectedCarId = 3;

        TestRsfData.WritePersonalCars(
        [
            .. TestRsfData.StandardPersonalCars
                .Select(car => car.Id == 6 ? car with { SteeringRotation = 360 } : car)
        ]);
        Assert.IsEmpty(ViewModelFixture.Execute(viewModel.Commands.ReloadCars));

        FfbSensViewModel calculated = fixture.Car(6).FfbSensCalculated;
        Assert.AreEqual(360, fixture.Car(6).LockToLockRotation);
        Assert.AreEqual(50, calculated.Gravel);
        Assert.AreEqual(162, calculated.Tarmac);
        Assert.AreEqual(275, calculated.Snow);
    }

    [TestMethod]
    public void TemplateDrivetrain_Changed_RecalculatesGravelWithNewFactor()
    {
        ViewModelFixture fixture = ViewModelFixture.CreateLoaded();
        MainViewModel viewModel = fixture.ViewModel;
        viewModel.PrimaryTemplate.SelectedCarId = 1;
        viewModel.SecondaryTemplate.SelectedCarId = 3;
        viewModel.SecondaryTemplate.LockToLockRotation = 540;
        viewModel.Adjustments.Awd = 200;

        viewModel.PrimaryTemplate.IsDrivetrainAwd = true;

        Assert.AreEqual(150, fixture.Car(2).FfbSensCalculated.Gravel);
    }

    [TestMethod]
    [DataRow(null, null, 540, 200, false, DisplayName = "Changed cache rotation without a personal override")]
    [DataRow(360, 900, 540, 800, true, DisplayName = "Changed personal override takes precedence over fresh cache")]
    [DataRow(360, null, 540, 200, true, DisplayName = "Removed personal override falls back to fresh cache")]
    [DataRow(null, 360, 540, 10, true, DisplayName = "New personal override is used without reloading first")]
    public void ApplyScaling_RotationsChangedSinceLoad_UsesFreshRotationsAndEditedTemplateSensitivity(
        int? previousOverride, int? currentOverride, int currentCacheRotation, int expectedGravel, bool targetOnly)
    {
        TestRsfData.WriteCars(TestRsfData.StandardCars);
        TestRsfData.WritePersonalCars(
        [
            .. TestRsfData.StandardPersonalCars
                .Select(car => car.Id == 6 ? car with { SteeringRotation = previousOverride } : car)
        ]);
        var fixture = new ViewModelFixture();
        Assert.IsEmpty(ViewModelFixture.Execute(fixture.ViewModel.Commands.Load));
        MainViewModel viewModel = fixture.ViewModel;
        viewModel.Adjustments.WeightRatio = 0;
        viewModel.PrimaryTemplate.SelectedCarId = 1;
        viewModel.SecondaryTemplate.SelectedCarId = 3;
        viewModel.PrimaryTemplate.FfbSensGravel = 200;
        if (targetOnly)
        {
            viewModel.TargetCar = fixture.Car(6);
        }

        TestRsfData.WriteCars(
        [
            .. TestRsfData.StandardCars
                .Select(car => car.Id == 6 ? car with { LockToLockRotation = currentCacheRotation } : car)
        ]);
        TestRsfData.WritePersonalCars(
        [
            .. TestRsfData.StandardPersonalCars
                .Select(car => car.Id == 6 ? car with { SteeringRotation = currentOverride } : car)
        ]);

        Assert.IsEmpty(ViewModelFixture.Execute(viewModel.Commands.ApplyScaling));

        Assert.AreEqual(expectedGravel, TestRsfData.ReadPersonalFfbSens()[6].Gravel);
        Assert.AreEqual(expectedGravel, fixture.Car(6).FfbSensPersonal.Gravel);
        Assert.AreEqual(currentOverride ?? currentCacheRotation, fixture.Car(6).LockToLockRotation);
    }
}
