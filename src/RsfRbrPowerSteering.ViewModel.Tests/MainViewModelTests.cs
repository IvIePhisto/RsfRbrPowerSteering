using RsfRbrPowerSteering.Model;
using RsfRbrPowerSteering.Model.Rsf;
using RsfRbrPowerSteering.Settings;
using System.ComponentModel;
using System.Reflection;
using System.Text.Json;

namespace RsfRbrPowerSteering.ViewModel.Tests;

[TestClass]
public sealed class MainViewModelTests
{
    private const string ApplyScalingAllCarsQuestion = "Do you really want to apply scaling to all cars? This will overwrite any existing personal FFB settings.";
    private const string ClearQuestion = "Do you really want to clear the personal FFB sensitivity settings for all cars?";
    private const string ImportQuestion = "Do you really want to import cars? This will overwrite any existing personal FFB settings for the imported cars.";

    [TestInitialize]
    public void TestInitialize()
        => TestWorkingDirectory.Clear();

    [TestMethod]
    public void Constructor_NotLoaded_HasDefaultState()
    {
        var fixture = new ViewModelFixture();

        MainViewModel viewModel = fixture.ViewModel;
        Assert.MatchesRegex(@"^RSF RBR Power Steering \d*\.\d*\.\d*$", viewModel.WindowTitle);
        Assert.AreEqual(10, viewModel.FfbSensMinimum);
        Assert.AreEqual(5000, viewModel.FfbSensMaximum);
        Assert.AreEqual("Please enter a whole number between 10 and 5000.", viewModel.FfbSensRangeMessage);
        Assert.IsTrue(viewModel.IsDescriptionVisible);
        Assert.IsFalse(viewModel.IsDescriptionHidden);
        Assert.IsFalse(viewModel.IsExclusiveCommandRunning);
        Assert.IsTrue(viewModel.IsNoExclusiveCommandRunning);
        Assert.IsNull(viewModel.TargetCar);
        Assert.IsFalse(viewModel.TargetCarIsSelected);
        Assert.IsTrue(viewModel.TargetCarIsUnselected);
        Assert.AreEqual(0, viewModel.LockToLockRotationMinimumForComboBox);
        Assert.AreEqual(0, viewModel.LockToLockRotationMaximumForComboBox);
        Assert.AreEqual(0d, viewModel.LockToLockRotationMinimumForSlider);
        Assert.AreEqual(0d, viewModel.LockToLockRotationMaximumForSlider);
        Assert.IsEmpty(viewModel.LockToLockRotations);
        Assert.AreSame(viewModel.DefaultCar, Assert.ContainsSingle(viewModel.Cars));

        CarViewModel defaultCar = viewModel.DefaultCar;
        Assert.AreEqual(0, defaultCar.Id);
        Assert.AreEqual(string.Empty, defaultCar.Name);
        Assert.AreEqual(string.Empty, defaultCar.Description);
        Assert.AreEqual(0, defaultCar.WeightKg);
        Assert.AreEqual(0, defaultCar.LockToLockRotation);
        Assert.AreEqual(Drivetrain.Fwd, defaultCar.Drivetrain);
        Assert.IsNull(defaultCar.FfbSensPersonal.Gravel);
        Assert.IsNull(defaultCar.FfbSensCalculated.Gravel);

        foreach (CarTemplateViewModel template in new[] { viewModel.PrimaryTemplate, viewModel.SecondaryTemplate })
        {
            Assert.AreEqual(0, template.SelectedCarId);
            Assert.AreEqual(1, template.WeightKg);
            Assert.AreEqual(0, template.LockToLockRotation);
            Assert.AreEqual(0d, template.LockToLockRotationForSlider);
            Assert.IsTrue(template.IsDrivetrainFwd);
            Assert.IsFalse(template.IsDrivetrainRwd);
            Assert.IsFalse(template.IsDrivetrainAwd);
            Assert.AreEqual(300, template.FfbSensGravel);
            Assert.AreEqual(300, template.FfbSensTarmac);
            Assert.AreEqual(300, template.FfbSensSnow);
            Assert.IsTrue(template.FfbSensesHaveValue);
            Assert.IsFalse(template.HasErrors);
        }
    }

    [TestMethod]
    public void ToggleDescriptionVisibility_Executed_TogglesVisibilityAndNotifiesBothProperties()
    {
        var fixture = new ViewModelFixture();
        MainViewModel viewModel = fixture.ViewModel;
        List<string?> changes = ViewModelFixture.RecordPropertyChanges(viewModel);

        viewModel.Commands.ToggleDescriptionVisibility.Execute(null);

        Assert.IsFalse(viewModel.IsDescriptionVisible);
        Assert.IsTrue(viewModel.IsDescriptionHidden);
        Assert.AreSequenceEqual(["IsDescriptionVisible", "IsDescriptionHidden"], changes);

        changes.Clear();
        viewModel.IsDescriptionVisible = false;

        // An unchanged assignment does not notify.
        Assert.IsEmpty(changes);

        viewModel.Commands.ToggleDescriptionVisibility.Execute(null);

        Assert.IsTrue(viewModel.IsDescriptionVisible);
        Assert.IsFalse(viewModel.IsDescriptionHidden);
    }

    [TestMethod]
    public void TargetCar_Changed_UpdatesSelectionFlagsAndNotifiesOnlyOnChange()
    {
        ViewModelFixture fixture = ViewModelFixture.CreateLoaded();
        MainViewModel viewModel = fixture.ViewModel;
        List<string?> changes = ViewModelFixture.RecordPropertyChanges(viewModel);

        viewModel.TargetCar = fixture.Car(2);

        Assert.AreSame(fixture.Car(2), viewModel.TargetCar);
        Assert.IsTrue(viewModel.TargetCarIsSelected);
        Assert.IsFalse(viewModel.TargetCarIsUnselected);
        Assert.AreSequenceEqual(["TargetCar", "TargetCarIsSelected", "TargetCarIsUnselected"], changes);

        changes.Clear();
        viewModel.TargetCar = fixture.Car(3);
        viewModel.TargetCar = fixture.Car(3);
        viewModel.TargetCarIsUnselected = false;

        Assert.AreSame(fixture.Car(3), viewModel.TargetCar);
        Assert.AreSequenceEqual(["TargetCar"], changes);

        changes.Clear();
        viewModel.TargetCarIsUnselected = true;

        Assert.IsNull(viewModel.TargetCar);
        Assert.IsTrue(viewModel.TargetCarIsUnselected);
        Assert.AreSequenceEqual(["TargetCar", "TargetCarIsSelected", "TargetCarIsUnselected"], changes);

        changes.Clear();
        viewModel.TargetCarIsUnselected = true;
        viewModel.TargetCar = viewModel.DefaultCar;

        Assert.IsNull(viewModel.TargetCar);
        Assert.IsEmpty(changes);

        viewModel.TargetCar = fixture.Car(5);
        changes.Clear();
        viewModel.TargetCar = viewModel.DefaultCar;

        Assert.IsNull(viewModel.TargetCar);
        Assert.AreSequenceEqual(["TargetCar", "TargetCarIsSelected", "TargetCarIsUnselected"], changes);
    }

    [TestMethod]
    public void Load_WithoutSettingsFile_LoadsKnownPersonalCarsAndRotations()
    {
        TestRsfData.WriteStandard();
        var fixture = new ViewModelFixture();
        MainViewModel viewModel = fixture.ViewModel;
        var loadCommand = (INotifyPropertyChanged)viewModel.Commands.Load;
        List<string?> commandChanges = ViewModelFixture.RecordPropertyChanges(loadCommand);
        List<string?> changes = ViewModelFixture.RecordPropertyChanges(viewModel);
        int rotationsChangedCount = 0;
        viewModel.LockToLockRotationsChanged += () => rotationsChangedCount++;

        IReadOnlyList<Exception> exceptions = ViewModelFixture.Execute(viewModel.Commands.Load);

        Assert.IsEmpty(exceptions);
        Assert.AreSequenceEqual([0, 1, 2, 3, 5, 6], viewModel.Cars.Select(car => car.Id));
        Assert.AreSame(viewModel.DefaultCar, viewModel.Cars[0]);
        Assert.AreSequenceEqual([360, 540, 720, 900], viewModel.LockToLockRotations.Select(rotation => rotation.IntValue));
        Assert.AreSequenceEqual([360d, 540d, 720d, 900d], viewModel.LockToLockRotations.Select(rotation => rotation.DoubleValue));
        Assert.AreSequenceEqual(["360", "540", "720", "900"], viewModel.LockToLockRotations.Select(rotation => rotation.Text));
        Assert.AreEqual(360, viewModel.LockToLockRotationMinimumForComboBox);
        Assert.AreEqual(900, viewModel.LockToLockRotationMaximumForComboBox);
        Assert.AreEqual(360d, viewModel.LockToLockRotationMinimumForSlider);
        Assert.AreEqual(900d, viewModel.LockToLockRotationMaximumForSlider);
        Assert.AreEqual(1, rotationsChangedCount);
        Assert.AreEqual(800, viewModel.PrimaryTemplate.WeightKg, "Missing settings use the lightest known car.");
        Assert.AreEqual(360, viewModel.PrimaryTemplate.LockToLockRotation, "Missing settings use the minimum rotation.");
        Assert.AreEqual(1400, viewModel.SecondaryTemplate.WeightKg, "Missing settings use the heaviest known car.");
        Assert.AreEqual(900, viewModel.SecondaryTemplate.LockToLockRotation, "Missing settings use the maximum rotation.");

        CarViewModel car2 = fixture.Car(2);
        Assert.AreEqual("Car 2", car2.Name);
        Assert.AreEqual(1200, car2.WeightKg);
        Assert.AreEqual(900, car2.LockToLockRotation);
        Assert.AreEqual(Drivetrain.Rwd, car2.Drivetrain);
        Assert.AreEqual("Car 2 [900° 1200kg RWD]", car2.Description);
        Assert.IsNull(car2.FfbSensPersonal.Gravel);
        Assert.IsNull(car2.FfbSensPersonal.Tarmac);
        Assert.IsNull(car2.FfbSensPersonal.Snow);

        CarViewModel car6 = fixture.Car(6);
        Assert.AreEqual(360, car6.LockToLockRotation, "The personal steering rotation overrides the RSF value.");
        Assert.AreEqual("Car 6 [360° 1300kg AWD]", car6.Description);
        Assert.AreEqual(600, car6.FfbSensPersonal.Gravel);
        Assert.AreEqual(600, car6.FfbSensPersonal.Tarmac);
        Assert.AreEqual(600, car6.FfbSensPersonal.Snow);

        CarViewModel car1 = fixture.Car(1);
        Assert.AreEqual(100, car1.FfbSensPersonal.Gravel);
        Assert.AreEqual(200, car1.FfbSensPersonal.Tarmac);
        Assert.AreEqual(300, car1.FfbSensPersonal.Snow);
        Assert.AreEqual(300, car1.FfbSensCalculated.Gravel, "With no settings, startup resets defaults and calculates.");
        Assert.AreEqual(300, car1.FfbSensCalculated.Tarmac);
        Assert.AreEqual(300, car1.FfbSensCalculated.Snow);

        Assert.IsFalse(viewModel.Commands.Load.CanExecute(null));
        Assert.IsTrue(viewModel.Commands.ReloadCars.CanExecute(null));
        Assert.IsFalse(viewModel.IsExclusiveCommandRunning);
        Assert.AreEqual(1, fixture.CommandManager.InvalidateRequerySuggestedCount);
        Assert.AreSequenceEqual(["IsRunning", "IsRunning"], commandChanges);
        Assert.AreSequenceEqual(
            [
                "IsExclusiveCommandRunning",
                "IsNoExclusiveCommandRunning",
                "LockToLockRotationMinimumForComboBox",
                "LockToLockRotationMinimumForSlider",
                "LockToLockRotationMaximumForComboBox",
                "LockToLockRotationMaximumForSlider",
                "IsExclusiveCommandRunning",
                "IsNoExclusiveCommandRunning"
            ],
            changes);
    }

    [TestMethod]
    [DataRow("tarmac", "99", SurfaceKind.Tarmac)]
    [DataRow("SNOW", "99", SurfaceKind.Snow)]
    [DataRow("Mud", "99", null)]
    [DataRow("7", "99", null)]
    [DataRow("", "null", null)]
    public void Load_WithPartialSettings_AppliesParsableSurfaceAndClampedAdjustments(string primarySurface, string targetCarIdJson, SurfaceKind? expectedPrimarySurface)
    {
        TestRsfData.WriteStandard();
        File.WriteAllText(
            RootSettings.SettingsFile.FullName,
            $$"""{ "IsDescriptionVisible": false, "TargetCarId": {{targetCarIdJson}}, "PrimarySurface": "{{primarySurface}}" }""");
        var fixture = new ViewModelFixture();
        MainViewModel viewModel = fixture.ViewModel;

        IReadOnlyList<Exception> exceptions = ViewModelFixture.Execute(viewModel.Commands.Load);

        Assert.IsEmpty(exceptions);
        Assert.AreEqual(expectedPrimarySurface, viewModel.Adjustments.PrimarySurface);
        Assert.IsNull(viewModel.TargetCar, "Unknown target car ids are ignored.");
        Assert.IsFalse(viewModel.IsDescriptionVisible);
        Assert.AreEqual(50, viewModel.Adjustments.WeightRatio, "Missing adjustment keys preserve the ViewModel's default.");
        Assert.AreEqual(100, viewModel.Adjustments.Fwd, "Missing adjustment keys preserve the ViewModel's default.");
        Assert.AreEqual(100, viewModel.Adjustments.Rwd);
        Assert.AreEqual(100, viewModel.Adjustments.Awd);
        Assert.AreEqual(100, viewModel.Adjustments.Gravel);
        Assert.AreEqual(100, viewModel.Adjustments.Tarmac);
        Assert.AreEqual(100, viewModel.Adjustments.Snow);
        Assert.AreEqual(0, viewModel.PrimaryTemplate.SelectedCarId, "Missing car settings leave the templates unchanged.");
        Assert.AreEqual(0, viewModel.PrimaryTemplate.LockToLockRotation);
        Assert.AreEqual(1, viewModel.SecondaryTemplate.WeightKg);
    }

    [TestMethod]
    public void Exit_AfterChanges_SavesSettingsThatAreRestoredByNextLoad()
    {
        ViewModelFixture fixture = ViewModelFixture.CreateLoaded();
        MainViewModel viewModel = fixture.ViewModel;
        viewModel.PrimaryTemplate.SelectedCarId = 1;
        viewModel.SecondaryTemplate.SelectedCarId = 3;
        viewModel.Adjustments.IsPrimarySurfaceSnow = true;
        viewModel.Adjustments.WeightRatio = 30;
        viewModel.Adjustments.Fwd = 90;
        viewModel.Adjustments.Rwd = 80;
        viewModel.Adjustments.Awd = 70;
        viewModel.Adjustments.Gravel = 60;
        viewModel.Adjustments.Tarmac = 50;
        viewModel.TargetCar = fixture.Car(2);
        viewModel.IsDescriptionVisible = false;

        IReadOnlyList<Exception> exitExceptions = ViewModelFixture.Execute(viewModel.Commands.Exit);

        Assert.IsEmpty(exitExceptions);
        string settingsJson = File.ReadAllText(RootSettings.SettingsFile.FullName);
        RootSettings? settings = JsonSerializer.Deserialize<RootSettings>(settingsJson);
        Assert.IsNotNull(settings);
        Assert.IsFalse(settings.IsDescriptionVisible);
        Assert.AreEqual(2, settings.TargetCarId);
        Assert.AreEqual("Snow", settings.PrimarySurface);
        Assert.AreEqual(30, settings.AdjustmentWeightRatio);
        Assert.AreEqual(90, settings.AdjustmentFwd);
        Assert.AreEqual(80, settings.AdjustmentRwd);
        Assert.AreEqual(70, settings.AdjustmentAwd);
        Assert.AreEqual(60, settings.AdjustmentGravel);
        Assert.AreEqual(50, settings.AdjustmentTarmac);
        Assert.AreEqual(100, settings.AdjustmentSnow);
        Assert.IsNotNull(settings.PrimaryCar);
        Assert.AreEqual(1, settings.PrimaryCar.SelectedCarId);
        Assert.AreEqual(Drivetrain.Fwd, settings.PrimaryCar.Drivetrain);
        Assert.AreEqual(1000, settings.PrimaryCar.WeightKg);
        Assert.AreEqual(540, settings.PrimaryCar.LockToLockRotation);
        Assert.AreEqual(180, settings.PrimaryCar.FfbSensGravel);
        Assert.AreEqual(150, settings.PrimaryCar.FfbSensTarmac);
        Assert.AreEqual(300, settings.PrimaryCar.FfbSensSnow);
        Assert.IsNotNull(settings.SecondaryCar);
        Assert.AreEqual(3, settings.SecondaryCar.SelectedCarId);
        Assert.AreEqual(Drivetrain.Awd, settings.SecondaryCar.Drivetrain);
        Assert.AreEqual(1400, settings.SecondaryCar.WeightKg);
        Assert.AreEqual(720, settings.SecondaryCar.LockToLockRotation);
        Assert.AreEqual(300, settings.SecondaryCar.FfbSensGravel);
        Assert.AreEqual(250, settings.SecondaryCar.FfbSensTarmac);
        Assert.AreEqual(500, settings.SecondaryCar.FfbSensSnow);

        var restored = new ViewModelFixture();
        IReadOnlyList<Exception> loadExceptions = ViewModelFixture.Execute(restored.ViewModel.Commands.Load);

        Assert.IsEmpty(loadExceptions);
        MainViewModel restoredViewModel = restored.ViewModel;
        Assert.AreSame(restored.Car(2), restoredViewModel.TargetCar);
        Assert.IsFalse(restoredViewModel.IsDescriptionVisible);
        Assert.AreEqual(SurfaceKind.Snow, restoredViewModel.Adjustments.PrimarySurface);
        Assert.AreEqual(30, restoredViewModel.Adjustments.WeightRatio);
        Assert.AreEqual(90, restoredViewModel.Adjustments.Fwd);
        Assert.AreEqual(80, restoredViewModel.Adjustments.Rwd);
        Assert.AreEqual(70, restoredViewModel.Adjustments.Awd);
        Assert.AreEqual(60, restoredViewModel.Adjustments.Gravel);
        Assert.AreEqual(50, restoredViewModel.Adjustments.Tarmac);
        Assert.AreEqual(100, restoredViewModel.Adjustments.Snow);
        Assert.AreEqual(1, restoredViewModel.PrimaryTemplate.SelectedCarId);
        Assert.AreEqual(180, restoredViewModel.PrimaryTemplate.FfbSensGravel);
        Assert.AreEqual(150, restoredViewModel.PrimaryTemplate.FfbSensTarmac);
        Assert.AreEqual(300, restoredViewModel.PrimaryTemplate.FfbSensSnow);
        Assert.AreEqual(3, restoredViewModel.SecondaryTemplate.SelectedCarId);
        Assert.IsTrue(restoredViewModel.SecondaryTemplate.IsDrivetrainAwd);
        Assert.AreEqual(720, restoredViewModel.SecondaryTemplate.LockToLockRotation);
        Assert.AreEqual(500, restoredViewModel.SecondaryTemplate.FfbSensSnow);
        Assert.AreEqual(fixture.Car(2).FfbSensCalculated.Gravel, restored.Car(2).FfbSensCalculated.Gravel, "Loading settings recalculates the same values.");
        Assert.AreEqual(fixture.Car(2).FfbSensCalculated.Tarmac, restored.Car(2).FfbSensCalculated.Tarmac);
        Assert.AreEqual(fixture.Car(2).FfbSensCalculated.Snow, restored.Car(2).FfbSensCalculated.Snow);
        Assert.AreNotEqual(restored.Car(2).FfbSensCalculated.Gravel, restored.Car(2).FfbSensCalculated.Snow, "The surface adjustments are applied.");
    }

    [TestMethod]
    public void ReCalculate_AdjustmentsAndTemplatesChanged_UpdatesCalculatedFfbSens()
    {
        ViewModelFixture fixture = ViewModelFixture.CreateLoaded();
        MainViewModel viewModel = fixture.ViewModel;
        viewModel.Adjustments.WeightRatio = 0;
        viewModel.PrimaryTemplate.SelectedCarId = 1;
        viewModel.SecondaryTemplate.SelectedCarId = 3;

        viewModel.Adjustments.Rwd = 50;

        FfbSensViewModel car2 = fixture.Car(2).FfbSensCalculated;
        Assert.AreEqual(450, car2.Gravel);
        Assert.AreEqual(400, car2.Tarmac);
        Assert.AreEqual(350, car2.Snow);
        Assert.AreEqual(100, fixture.Car(1).FfbSensCalculated.Gravel);
        Assert.AreEqual(300, fixture.Car(5).FfbSensCalculated.Snow);
        Assert.AreEqual(10, fixture.Car(6).FfbSensCalculated.Tarmac,
            "The personal rotation override extrapolates below the minimum and is clamped.");
        Assert.IsNull(viewModel.DefaultCar.FfbSensCalculated.Gravel);

        viewModel.Adjustments.WeightRatio = 100;

        Assert.AreEqual(150, car2.Gravel);
        Assert.AreEqual(175, car2.Tarmac);
        Assert.AreEqual(200, car2.Snow);

        viewModel.PrimaryTemplate.FfbSensGravel = 300;

        Assert.AreEqual(200, car2.Gravel, "Changing a template sensitivity recalculates.");

        viewModel.Adjustments.WeightRatio = 0;

        Assert.AreEqual(400, car2.Tarmac);

        viewModel.SecondaryTemplate.LockToLockRotation = 900;

        Assert.AreEqual(250, car2.Tarmac, "Changing the rotation via the combo box recalculates.");

        viewModel.SecondaryTemplate.LockToLockRotationForSlider = 540;

        Assert.AreEqual(175, car2.Tarmac, "Changing the rotation via the slider recalculates.");
    }

    [TestMethod]
    public void PersonalRotationOverride_IsListedSelectedAndUsedForCalculation()
    {
        TestRsfData.WriteCars(TestRsfData.StandardCars);
        TestRsfData.WritePersonalCars(
        [
            .. TestRsfData.StandardPersonalCars
                .Select(car => car.Id == 6 ? car with { SteeringRotation = 630 } : car)
        ]);
        var fixture = new ViewModelFixture();
        MainViewModel viewModel = fixture.ViewModel;

        IReadOnlyList<Exception> exceptions = ViewModelFixture.Execute(viewModel.Commands.Load);

        Assert.IsEmpty(exceptions);
        Assert.IsTrue(viewModel.LockToLockRotations.Any(rotation => rotation.IntValue == 630));
        viewModel.PrimaryTemplate.SelectedCarId = 6;
        Assert.AreEqual(630, viewModel.PrimaryTemplate.LockToLockRotation);
        Assert.AreEqual(630d, viewModel.PrimaryTemplate.LockToLockRotationForSlider);
        viewModel.SecondaryTemplate.SelectedCarId = 1;
        viewModel.Adjustments.WeightRatio = 0;

        Assert.AreEqual(2100, fixture.Car(2).FfbSensCalculated.Gravel,
            "The 630-degree personal override determines the rotation interpolation.");
    }

    [TestMethod]
    public void PersonalRotationOverride_ChangesThatCarsCalculatedSensitivity()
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
        var sensitivityAtRsfRotation = (
            fixture.Car(6).FfbSensCalculated.Gravel,
            fixture.Car(6).FfbSensCalculated.Tarmac,
            fixture.Car(6).FfbSensCalculated.Snow);

        TestRsfData.WritePersonalCars(
        [
            .. TestRsfData.StandardPersonalCars
                .Select(car => car.Id == 6 ? car with { SteeringRotation = 360 } : car)
        ]);
        IReadOnlyList<Exception> exceptions = ViewModelFixture.Execute(viewModel.Commands.ReloadCars);

        Assert.IsEmpty(exceptions);
        Assert.AreEqual(360, fixture.Car(6).LockToLockRotation);
        Assert.AreNotEqual(sensitivityAtRsfRotation, (
            fixture.Car(6).FfbSensCalculated.Gravel,
            fixture.Car(6).FfbSensCalculated.Tarmac,
            fixture.Car(6).FfbSensCalculated.Snow));
    }

    [TestMethod]
    public void ReloadCars_RemovedPersonalRotationOverride_RevertsSelectedCarToRsfRotation()
    {
        ViewModelFixture fixture = ViewModelFixture.CreateLoaded();
        MainViewModel viewModel = fixture.ViewModel;
        viewModel.PrimaryTemplate.SelectedCarId = 6;
        Assert.AreEqual(360, viewModel.PrimaryTemplate.LockToLockRotation);
        TestRsfData.WritePersonalCars(
        [
            .. TestRsfData.StandardPersonalCars
                .Select(car => car.Id == 6 ? car with { SteeringRotation = null } : car)
        ]);

        IReadOnlyList<Exception> exceptions = ViewModelFixture.Execute(viewModel.Commands.ReloadCars);

        Assert.IsEmpty(exceptions);
        Assert.AreEqual(720, fixture.Car(6).LockToLockRotation);
        Assert.AreEqual(6, viewModel.PrimaryTemplate.SelectedCarId);
        Assert.AreEqual(720, viewModel.PrimaryTemplate.LockToLockRotation);
        Assert.AreSequenceEqual([540, 720, 900], viewModel.LockToLockRotations.Select(rotation => rotation.IntValue));
    }

    [TestMethod]
    public void SelectedCarsRotationComboAndDrivetrainChanges_RecalculateSensitivities()
    {
        ViewModelFixture fixture = ViewModelFixture.CreateLoaded();
        MainViewModel viewModel = fixture.ViewModel;
        FfbSensViewModel car2 = fixture.Car(2).FfbSensCalculated;
        Assert.AreEqual(300, car2.Gravel);

        viewModel.PrimaryTemplate.SelectedCarId = 1;
        viewModel.SecondaryTemplate.SelectedCarId = 3;
        Assert.AreEqual(600, car2.Gravel, "Selecting template cars recalculates.");

        viewModel.SecondaryTemplate.LockToLockRotation = 540;
        Assert.AreEqual(300, car2.Gravel, "Changing the rotation combo box recalculates.");

        viewModel.Adjustments.Awd = 200;
        int beforeDrivetrainChange = car2.Gravel!.Value;
        viewModel.PrimaryTemplate.IsDrivetrainAwd = true;
        Assert.AreNotEqual(beforeDrivetrainChange, car2.Gravel,
            "Changing a template drivetrain recalculates with the new drivetrain factor.");
    }

    [TestMethod]
    public void ReloadCars_PersonalCarsChanged_SynchronizesCarsRotationsAndSelectedTemplates()
    {
        ViewModelFixture fixture = ViewModelFixture.CreateLoaded();
        MainViewModel viewModel = fixture.ViewModel;
        viewModel.PrimaryTemplate.SelectedCarId = 2;
        viewModel.SecondaryTemplate.SelectedCarId = 1;
        viewModel.TargetCar = fixture.Car(1);
        CarViewModel car2 = fixture.Car(2);
        int rotationsChangedCount = 0;
        viewModel.LockToLockRotationsChanged += () => rotationsChangedCount++;
        TestRsfData.WritePersonalCars(
            new TestRsfData.PersonalCar(2, 400, 500, 600),
            new TestRsfData.PersonalCar(5, 100, 200, 300),
            new TestRsfData.PersonalCar(7, 700, 800, 900, 400));

        IReadOnlyList<Exception> exceptions = ViewModelFixture.Execute(viewModel.Commands.ReloadCars);

        Assert.IsEmpty(exceptions);
        Assert.AreSequenceEqual([0, 2, 5, 7], viewModel.Cars.Select(car => car.Id));
        Assert.AreSame(car2, fixture.Car(2), "Existing car view models are reused.");
        Assert.AreEqual(400, car2.FfbSensPersonal.Gravel);
        Assert.AreEqual(500, car2.FfbSensPersonal.Tarmac);
        Assert.AreEqual(600, car2.FfbSensPersonal.Snow);
        Assert.AreEqual("Car 7 [400° 800kg RWD]", fixture.Car(7).Description);

        Assert.AreSequenceEqual([400, 540, 900], viewModel.LockToLockRotations.Select(rotation => rotation.IntValue));
        var rotationsByValue = (IReadOnlyDictionary<int, LockToLockRotationViewModel>)typeof(MainViewModel)
            .GetField("_lockToLockRotationsByIntValue", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(viewModel)!;
        foreach (LockToLockRotationViewModel rotation in viewModel.LockToLockRotations)
        {
            Assert.AreSame(rotation, rotationsByValue[rotation.IntValue]);
        }
        Assert.AreEqual(400, viewModel.LockToLockRotationMinimumForComboBox);
        Assert.AreEqual(900, viewModel.LockToLockRotationMaximumForComboBox);
        Assert.AreEqual(1, rotationsChangedCount);

        Assert.AreEqual(400, viewModel.PrimaryTemplate.FfbSensGravel);
        Assert.AreEqual(500, viewModel.PrimaryTemplate.FfbSensTarmac);
        Assert.AreEqual(600, viewModel.PrimaryTemplate.FfbSensSnow);
        Assert.AreEqual(0, viewModel.SecondaryTemplate.SelectedCarId, "A removed selected car falls back to the default id.");
        Assert.AreEqual(1000, viewModel.SecondaryTemplate.WeightKg, "Falling back preserves template values.");
        Assert.AreEqual(540, viewModel.SecondaryTemplate.LockToLockRotation);
        Assert.IsNull(viewModel.TargetCar, "A removed target resets to all cars.");
        Assert.AreEqual(10, fixture.Car(7).FfbSensCalculated.Gravel, "Calculated values clamp to the supported minimum.");
    }

    [TestMethod]
    public void ReloadCars_NoKnownPersonalCars_ShowsLocalizedErrorAndResetsCommandStateWithoutWriting()
    {
        ViewModelFixture fixture = ViewModelFixture.CreateLoaded();
        MainViewModel viewModel = fixture.ViewModel;
        var reloadCommand = (INotifyPropertyChanged)viewModel.Commands.ReloadCars;
        List<string?> commandChanges = ViewModelFixture.RecordPropertyChanges(reloadCommand);
        TestRsfData.WritePersonalCars(new TestRsfData.PersonalCar(99, 100, 100, 100));
        string iniBefore = TestRsfData.ReadPersonalIniText();

        IReadOnlyList<Exception> exceptions = ViewModelFixture.Execute(viewModel.Commands.ReloadCars);

        Assert.IsEmpty(exceptions);
        Assert.AreSequenceEqual(["No personal cars were found in the current RSF data."], fixture.MessageService.Errors);
        Assert.AreEqual(iniBefore, TestRsfData.ReadPersonalIniText());
        Assert.AreSequenceEqual([0, 1, 2, 3, 5, 6], viewModel.Cars.Select(car => car.Id));
        Assert.IsFalse(viewModel.IsExclusiveCommandRunning);
        Assert.IsTrue(viewModel.Commands.ReloadCars.CanExecute(null), "Reload remains available to retry after fixing RSF data.");
        Assert.IsTrue(viewModel.Commands.Exit.CanExecute(null));
        Assert.IsFalse(viewModel.Commands.ApplyScaling.CanExecute(null), "Scaling is disabled when the latest car load failed.");
        Assert.AreSequenceEqual(["IsRunning", "IsRunning"], commandChanges);
        Assert.AreEqual(2, fixture.CommandManager.InvalidateRequerySuggestedCount);
    }

    [TestMethod]
    public void ResetToDefaults_NotLoaded_UsesFallbackWeightsAndResetsAdjustments()
    {
        var fixture = new ViewModelFixture();
        MainViewModel viewModel = fixture.ViewModel;
        viewModel.Adjustments.IsPrimarySurfaceGravel = true;
        viewModel.Adjustments.WeightRatio = 20;
        viewModel.Adjustments.Fwd = 200;
        viewModel.Adjustments.Rwd = 300;
        viewModel.Adjustments.Awd = 400;
        viewModel.Adjustments.Tarmac = 500;
        viewModel.Adjustments.Snow = 600;
        viewModel.PrimaryTemplate.FfbSensGravel = 1000;
        viewModel.PrimaryTemplate.IsDrivetrainAwd = true;

        IReadOnlyList<Exception> exceptions = ViewModelFixture.Execute(viewModel.Commands.ResetToDefaults);

        Assert.IsEmpty(exceptions);
        Assert.IsNull(viewModel.Adjustments.PrimarySurface);
        Assert.AreEqual(50, viewModel.Adjustments.WeightRatio);
        Assert.AreEqual(100, viewModel.Adjustments.Fwd);
        Assert.AreEqual(100, viewModel.Adjustments.Rwd);
        Assert.AreEqual(100, viewModel.Adjustments.Awd);
        Assert.AreEqual(100, viewModel.Adjustments.Gravel);
        Assert.AreEqual(100, viewModel.Adjustments.Tarmac);
        Assert.AreEqual(100, viewModel.Adjustments.Snow);
        Assert.AreEqual(500, viewModel.PrimaryTemplate.WeightKg);
        Assert.AreEqual(1000, viewModel.SecondaryTemplate.WeightKg);
        Assert.AreEqual(0, viewModel.PrimaryTemplate.LockToLockRotation);
        Assert.AreEqual(0, viewModel.SecondaryTemplate.LockToLockRotation);
        Assert.IsTrue(viewModel.PrimaryTemplate.IsDrivetrainFwd);
        Assert.IsFalse(viewModel.PrimaryTemplate.IsDrivetrainAwd);
        Assert.AreEqual(300, viewModel.PrimaryTemplate.FfbSensGravel);
        Assert.AreEqual(300, viewModel.PrimaryTemplate.FfbSensTarmac);
        Assert.AreEqual(300, viewModel.PrimaryTemplate.FfbSensSnow);
    }

    [TestMethod]
    public void ResetToDefaults_Loaded_UsesLightestAndHeaviestCarsAndRotationRangeAndRecalculates()
    {
        ViewModelFixture fixture = ViewModelFixture.CreateLoaded();
        MainViewModel viewModel = fixture.ViewModel;
        viewModel.PrimaryTemplate.SelectedCarId = 3;
        viewModel.SecondaryTemplate.SelectedCarId = 1;

        IReadOnlyList<Exception> exceptions = ViewModelFixture.Execute(viewModel.Commands.ResetToDefaults);

        Assert.IsEmpty(exceptions);
        Assert.AreEqual(0, viewModel.PrimaryTemplate.SelectedCarId);
        Assert.AreEqual(360, viewModel.PrimaryTemplate.LockToLockRotation);
        Assert.AreEqual(360d, viewModel.PrimaryTemplate.LockToLockRotationForSlider);
        Assert.AreEqual(800, viewModel.PrimaryTemplate.WeightKg);
        Assert.IsTrue(viewModel.PrimaryTemplate.IsDrivetrainFwd);
        Assert.AreEqual(0, viewModel.SecondaryTemplate.SelectedCarId);
        Assert.AreEqual(900, viewModel.SecondaryTemplate.LockToLockRotation);
        Assert.AreEqual(1400, viewModel.SecondaryTemplate.WeightKg);
        Assert.AreEqual(300, viewModel.SecondaryTemplate.FfbSensTarmac);
        Assert.AreEqual(300, fixture.Car(2).FfbSensCalculated.Gravel);
        Assert.AreEqual(300, fixture.Car(6).FfbSensCalculated.Snow);
    }

    [TestMethod]
    public void ApplyScaling_NoTargetCarConfirmed_WritesCalculatedFfbSensForAllPersonalCars()
    {
        ViewModelFixture fixture = ViewModelFixture.CreateLoaded();
        MainViewModel viewModel = fixture.ViewModel;
        viewModel.Adjustments.WeightRatio = 0;
        viewModel.Adjustments.Rwd = 50;
        viewModel.PrimaryTemplate.SelectedCarId = 1;
        viewModel.SecondaryTemplate.SelectedCarId = 3;
        CarFfbSens expectedCar6 = new()
        {
            Gravel = fixture.Car(6).FfbSensCalculated.Gravel,
            Tarmac = fixture.Car(6).FfbSensCalculated.Tarmac,
            Snow = fixture.Car(6).FfbSensCalculated.Snow
        };

        IReadOnlyList<Exception> exceptions = ViewModelFixture.Execute(viewModel.Commands.ApplyScaling);

        Assert.IsEmpty(exceptions);
        Assert.AreSequenceEqual([ApplyScalingAllCarsQuestion], fixture.MessageService.Questions);
        IReadOnlyDictionary<int, PersonalCarFfbSens> ini = TestRsfData.ReadPersonalFfbSens();
        Assert.AreEqual(TestRsfData.FfbSens(100, 200, 300), ini[1]);
        Assert.AreEqual(TestRsfData.FfbSens(450, 400, 350), ini[2]);
        Assert.AreEqual(TestRsfData.FfbSens(500, 500, 500), ini[3]);
        Assert.AreEqual(TestRsfData.FfbSens(100, 200, 300), ini[5]);
        Assert.AreEqual(
            TestRsfData.FfbSens(expectedCar6.Gravel, expectedCar6.Tarmac, expectedCar6.Snow),
            ini[6]);
        Assert.AreEqual(TestRsfData.FfbSens(700, 700, 700), ini[99], "Cars unknown to RSF are not scaled.");
        Assert.AreEqual(450, fixture.Car(2).FfbSensPersonal.Gravel);
        Assert.AreEqual(expectedCar6.Snow, fixture.Car(6).FfbSensPersonal.Snow);
        Assert.AreEqual(1, viewModel.PrimaryTemplate.SelectedCarId);
        Assert.AreEqual(3, viewModel.SecondaryTemplate.SelectedCarId);
        Assert.IsFalse(viewModel.IsExclusiveCommandRunning);
    }

    [TestMethod]
    public void ApplyScaling_TargetCarConfirmed_WritesCalculatedFfbSensOnlyForTargetCar()
    {
        ViewModelFixture fixture = ViewModelFixture.CreateLoaded();
        MainViewModel viewModel = fixture.ViewModel;
        viewModel.Adjustments.WeightRatio = 0;
        viewModel.Adjustments.Rwd = 50;
        viewModel.PrimaryTemplate.SelectedCarId = 1;
        viewModel.SecondaryTemplate.SelectedCarId = 3;
        viewModel.TargetCar = fixture.Car(2);

        IReadOnlyList<Exception> exceptions = ViewModelFixture.Execute(viewModel.Commands.ApplyScaling);

        Assert.IsEmpty(exceptions);
        Assert.AreSequenceEqual(
            ["Do you really want to apply scaling to Car 2? This will overwrite any existing personal FFB settings for this car."],
            fixture.MessageService.Questions);
        IReadOnlyDictionary<int, PersonalCarFfbSens> ini = TestRsfData.ReadPersonalFfbSens();
        Assert.AreEqual(TestRsfData.FfbSens(450, 400, 350), ini[2]);
        Assert.AreEqual(TestRsfData.FfbSens(600, 600, 600), ini[6]);
        Assert.AreEqual(TestRsfData.FfbSens(100, 200, 300), ini[1]);
    }

    [TestMethod]
    public void ApplyScaling_TargetCarNoLongerKnownToRsf_ShowsLocalizedErrorAndAbortsWithoutWriting()
    {
        ViewModelFixture fixture = ViewModelFixture.CreateLoaded();
        MainViewModel viewModel = fixture.ViewModel;
        viewModel.TargetCar = fixture.Car(2);
        string iniBefore = TestRsfData.ReadPersonalIniText();
        TestRsfData.WriteCars([.. TestRsfData.StandardCars.Where(car => car.Id != 2)]);

        IReadOnlyList<Exception> exceptions = ViewModelFixture.Execute(viewModel.Commands.ApplyScaling);

        Assert.IsEmpty(exceptions);
        Assert.AreEqual(iniBefore, TestRsfData.ReadPersonalIniText());
        Assert.AreSequenceEqual(
            ["The selected target car is no longer available in the current RSF data."],
            fixture.MessageService.Errors);
        Assert.IsNull(viewModel.TargetCar, "A removed target resets to all cars.");
        Assert.IsFalse(viewModel.IsExclusiveCommandRunning);
    }

    [TestMethod]
    public void ClearFfbSens_Confirmed_ClearsAllPersonalSensitivitiesAndInvalidatesTemplates()
    {
        ViewModelFixture fixture = ViewModelFixture.CreateLoaded();
        MainViewModel viewModel = fixture.ViewModel;
        viewModel.PrimaryTemplate.SelectedCarId = 1;

        IReadOnlyList<Exception> exceptions = ViewModelFixture.Execute(viewModel.Commands.ClearFfbSens);

        Assert.IsEmpty(exceptions);
        Assert.AreSequenceEqual([ClearQuestion], fixture.MessageService.Questions);
        IReadOnlyDictionary<int, PersonalCarFfbSens> ini = TestRsfData.ReadPersonalFfbSens();
        Assert.AreSequenceEqual([1, 2, 3, 5, 6, 99], ini.Keys);
        Assert.IsTrue(ini.Values.All(ffbSens => ffbSens.Equals(default(PersonalCarFfbSens))));
        Assert.IsNull(fixture.Car(1).FfbSensPersonal.Gravel);
        Assert.IsNull(fixture.Car(6).FfbSensPersonal.Snow);
        CarTemplateViewModel template = viewModel.PrimaryTemplate;
        Assert.IsNull(template.FfbSensGravel);
        Assert.IsNull(template.FfbSensTarmac);
        Assert.IsNull(template.FfbSensSnow);
        Assert.IsFalse(template.FfbSensesHaveValue);
        Assert.IsTrue(template.HasErrors);
        Assert.AreSequenceEqual(["Please enter a value."], template.GetErrors(nameof(CarTemplateViewModel.FfbSensSnow)).Cast<string>());
        Assert.IsFalse(viewModel.Commands.ApplyScaling.CanExecute(null));
    }

    [TestMethod]
    public void ExportCars_FileChosen_WritesPersonalSensitivitiesOfAllCarSections()
    {
        ViewModelFixture fixture = ViewModelFixture.CreateLoaded();
        var exportFile = new FileInfo(Path.Combine(TestWorkingDirectory.Path, "export.json"));
        fixture.MessageService.ChosenFile = exportFile;

        IReadOnlyList<Exception> exceptions = ViewModelFixture.Execute(fixture.ViewModel.Commands.ExportCars);

        Assert.IsEmpty(exceptions);
        MessageServiceStub.FileDialog dialog = Assert.ContainsSingle(fixture.MessageService.FileDialogs);
        Assert.AreEqual(TestWorkingDirectory.Path, dialog.InitialDirectory.TrimEnd(Path.DirectorySeparatorChar));

        Assert.AreEqual("Export cars into…", dialog.Title);
        Assert.AreEqual("Personal Car Settings.json", dialog.FileName);
        Assert.AreEqual("JSON File (*.json)|*.json", dialog.Filter);
        Assert.AreEqual(".json", dialog.DefaultExtension);
        Dictionary<int, PersonalCarFfbSens>? exported = JsonSerializer.Deserialize<Dictionary<int, PersonalCarFfbSens>>(File.ReadAllText(exportFile.FullName));
        Assert.IsNotNull(exported);
        Assert.AreSequenceEqual([1, 2, 3, 5, 6, 99], exported.Keys);
        Assert.AreEqual(TestRsfData.FfbSens(100, 200, 300), exported[1]);
        Assert.AreEqual(default, exported[2]);
        Assert.AreEqual(TestRsfData.FfbSens(700, 700, 700), exported[99]);
        Assert.IsEmpty(fixture.MessageService.Questions);
    }

    [TestMethod]
    public void ImportCars_FileChosenAndConfirmed_AppliesSensitivitiesOfExistingCarSections()
    {
        ViewModelFixture fixture = ViewModelFixture.CreateLoaded();
        var importFile = new FileInfo(Path.Combine(TestWorkingDirectory.Path, "import.json"));
        File.WriteAllText(
            importFile.FullName,
            """{ "2": { "Gravel": 111, "Tarmac": 222, "Snow": 333 }, "4": { "Gravel": 444, "Tarmac": 444, "Snow": 444 } }""");
        fixture.MessageService.ChosenFile = importFile;

        IReadOnlyList<Exception> exceptions = ViewModelFixture.Execute(fixture.ViewModel.Commands.ImportCars);

        Assert.IsEmpty(exceptions);
        MessageServiceStub.FileDialog dialog = Assert.ContainsSingle(fixture.MessageService.FileDialogs);
        Assert.AreEqual("Import cars from…", dialog.Title);
        Assert.AreEqual("JSON File (*.json)|*.json", dialog.Filter);
        Assert.AreEqual(".json", dialog.DefaultExtension);
        Assert.IsNull(dialog.FileName);
        Assert.AreSequenceEqual([ImportQuestion], fixture.MessageService.Questions);
        IReadOnlyDictionary<int, PersonalCarFfbSens> ini = TestRsfData.ReadPersonalFfbSens();
        Assert.AreEqual(TestRsfData.FfbSens(111, 222, 333), ini[2]);
        Assert.IsFalse(ini.ContainsKey(4), "Cars without personal section are not added.");
        Assert.AreEqual(TestRsfData.FfbSens(100, 200, 300), ini[1]);
        Assert.AreEqual(111, fixture.Car(2).FfbSensPersonal.Gravel);
        Assert.AreEqual(222, fixture.Car(2).FfbSensPersonal.Tarmac);
        Assert.AreEqual(333, fixture.Car(2).FfbSensPersonal.Snow);
    }

    [TestMethod]
    public void FileCommands_CanceledOrDeclined_DoNotChangePersonalData()
    {
        ViewModelFixture fixture = ViewModelFixture.CreateLoaded();
        MainViewModel viewModel = fixture.ViewModel;
        string iniBefore = TestRsfData.ReadPersonalIniText();
        fixture.MessageService.Answer = false;

        IReadOnlyList<Exception> canceledExceptions =
        [
            .. ViewModelFixture.Execute(viewModel.Commands.ApplyScaling),
            .. ViewModelFixture.Execute(viewModel.Commands.ClearFfbSens),
            .. ViewModelFixture.Execute(viewModel.Commands.ExportCars),
            .. ViewModelFixture.Execute(viewModel.Commands.ImportCars)
        ];
        fixture.MessageService.ChosenFile = new FileInfo(Path.Combine(TestWorkingDirectory.Path, "missing.json"));
        IReadOnlyList<Exception> declinedExceptions = ViewModelFixture.Execute(viewModel.Commands.ImportCars);

        Assert.IsEmpty(canceledExceptions);
        Assert.IsEmpty(declinedExceptions);
        Assert.AreEqual(iniBefore, TestRsfData.ReadPersonalIniText());
        Assert.AreSequenceEqual([ApplyScalingAllCarsQuestion, ClearQuestion, ImportQuestion], fixture.MessageService.Questions);
        Assert.HasCount(3, fixture.MessageService.FileDialogs);
        Assert.AreEqual(100, fixture.Car(1).FfbSensPersonal.Gravel);
        Assert.IsFalse(viewModel.IsExclusiveCommandRunning);
        Assert.AreEqual(6, fixture.CommandManager.InvalidateRequerySuggestedCount);
    }

    [TestMethod]
    public void ApplyScaling_NotLoaded_CannotExecute()
    {
        TestRsfData.WriteStandard();
        var fixture = new ViewModelFixture();
        MainViewModel viewModel = fixture.ViewModel;
        Assert.IsFalse(viewModel.Commands.ApplyScaling.CanExecute(null));
        Assert.IsEmpty(fixture.MessageService.Questions);
        Assert.AreSame(viewModel.DefaultCar, Assert.ContainsSingle(viewModel.Cars));
    }
}
