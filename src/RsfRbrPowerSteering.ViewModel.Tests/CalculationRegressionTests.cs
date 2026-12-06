using RsfRbrPowerSteering.Model;
using RsfRbrPowerSteering.Model.Rsf;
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
        Assert.AreEqual(adjustments.MinimumRatio, adjustments.WeightRatio);
        Assert.AreEqual(adjustments.MaximumDefault, adjustments.Fwd);
        Assert.AreEqual(adjustments.MinimumDefault, adjustments.Gravel);
        Assert.AreEqual(AdjustmentsViewModel.AdjustmentDefault, adjustments.Rwd);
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
        var fixture = ViewModelFixture.CreateLoaded();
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
    [DataRow(null, 360, 540, CarFfbSens.MinimumSensitivity, true, DisplayName = "New personal override extrapolates below the range and clamps")]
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

    [TestMethod]
    [DataRow(1, true, false, 200, DisplayName = "Selected primary template with a new personal rotation")]
    [DataRow(1, false, false, 200, DisplayName = "Selected primary template with a new cache rotation")]
    [DataRow(3, true, false, 600, DisplayName = "Selected secondary template with a new personal rotation")]
    [DataRow(3, false, false, 600, DisplayName = "Selected secondary template with a new cache rotation")]
    [DataRow(1, true, true, 800, DisplayName = "Manually edited rotation keeps the template independent of its former car")]
    public void ApplyScaling_TemplateRotationChanged_UsesFreshSelectionButPreservesCustomInputs(
        int changedCarId, bool personalOverride, bool customTemplate, int expectedGravel)
    {
        var fixture = ViewModelFixture.CreateLoaded();
        MainViewModel viewModel = fixture.ViewModel;
        viewModel.Adjustments.WeightRatio = 0;
        viewModel.PrimaryTemplate.SelectedCarId = 1;
        viewModel.SecondaryTemplate.SelectedCarId = 3;
        viewModel.PrimaryTemplate.FfbSensGravel = 200;
        viewModel.SecondaryTemplate.FfbSensGravel = 600;
        viewModel.TargetCar = fixture.Car(2);
        CarTemplateViewModel changedTemplate = changedCarId == 1 ? viewModel.PrimaryTemplate : viewModel.SecondaryTemplate;
        if (customTemplate)
        {
            changedTemplate.LockToLockRotation = 360;
        }

        Assert.AreEqual(customTemplate ? 0 : changedCarId, changedTemplate.SelectedCarId);

        if (personalOverride)
        {
            TestRsfData.WritePersonalCars(
            [
                .. TestRsfData.StandardPersonalCars
                    .Select(car => car.Id == changedCarId ? car with { SteeringRotation = 900 } : car)
            ]);
        }
        else
        {
            TestRsfData.WriteCars(
            [
                .. TestRsfData.StandardCars
                    .Select(car => car.Id == changedCarId ? car with { LockToLockRotation = 900 } : car)
            ]);
        }

        Assert.IsEmpty(ViewModelFixture.Execute(viewModel.Commands.ApplyScaling));

        IReadOnlyDictionary<int, PersonalCarFfbSens> saved = TestRsfData.ReadPersonalFfbSens();
        Assert.AreEqual(expectedGravel, saved[2].Gravel);
        Assert.AreEqual(100, saved[1].Gravel, "Applying to the target does not overwrite the template car's saved values.");
        Assert.AreEqual(500, saved[3].Gravel);
    }

    [TestMethod]
    [DataRow(false, DisplayName = "Reset defaults with extreme parsed rotation options")]
    [DataRow(true, DisplayName = "Load stored templates with extreme parsed rotation options")]
    public void Load_ExtremeRotationOptions_DoesNotOverflowWhenLoadingSettingsOrResetting(bool hasSettings)
    {
        TestRsfData.WriteCars(
            new TestRsfData.Car(1, -1, 1000, Drivetrain.Fwd),
            new TestRsfData.Car(3, int.MaxValue, 1400, Drivetrain.Fwd));
        TestRsfData.WritePersonalCars(
            new TestRsfData.PersonalCar(1, 300, 300, 300),
            new TestRsfData.PersonalCar(3, 300, 300, 300));
        if (hasSettings)
        {
            TestRsfData.WriteSettings(new RootSettings
            {
                PrimaryCar = new CarSettings
                {
                    LockToLockRotation = -1,
                    WeightKg = 1000,
                    FfbSensGravel = 300,
                    FfbSensTarmac = 300,
                    FfbSensSnow = 300
                },
                SecondaryCar = new CarSettings
                {
                    LockToLockRotation = int.MaxValue,
                    WeightKg = 1400,
                    FfbSensGravel = 300,
                    FfbSensTarmac = 300,
                    FfbSensSnow = 300
                }
            });
        }

        var fixture = new ViewModelFixture();

        IReadOnlyList<Exception> exceptions = ViewModelFixture.Execute(fixture.ViewModel.Commands.Load);
        Assert.IsEmpty(exceptions, string.Join(Environment.NewLine, exceptions));

        Assert.AreEqual(-1, fixture.ViewModel.PrimaryTemplate.LockToLockRotation);
        Assert.AreEqual(int.MaxValue, fixture.ViewModel.SecondaryTemplate.LockToLockRotation);
        Assert.AreEqual(300, fixture.Car(1).FfbSensCalculated.Gravel);
        Assert.IsTrue(fixture.ViewModel.Commands.ApplyScaling.CanExecute(null));
    }
}
