using RsfRbrPowerSteering.Model;
using RsfRbrPowerSteering.Model.Calculation;
using RsfRbrPowerSteering.Settings;

namespace RsfRbrPowerSteering.ViewModel.Tests;

[TestClass]
public sealed class CarTemplateViewModelTests
{
    [TestInitialize]
    public void TestInitialize()
        => TestWorkingDirectory.Clear();

    [TestMethod]
    public void SelectedCarId_CarsSelected_CopiesCarValuesAndNotifiesOnlyChangedProperties()
    {
        var fixture = ViewModelFixture.CreateLoaded();
        CarTemplateViewModel template = fixture.ViewModel.PrimaryTemplate;
        List<string?> changes = ViewModelFixture.RecordPropertyChanges(template);

        template.SelectedCarId = 1;

        Assert.AreEqual(1, template.SelectedCarId);
        Assert.AreEqual(1000, template.WeightKg);
        Assert.AreEqual(540, template.LockToLockRotation);
        Assert.AreEqual(540d, template.LockToLockRotationForSlider);
        Assert.IsTrue(template.IsDrivetrainFwd);
        Assert.AreEqual(100, template.FfbSensGravel);
        Assert.AreEqual(200, template.FfbSensTarmac);
        Assert.AreEqual(300, template.FfbSensSnow);
        Assert.AreSequenceEqual(
            [
                nameof(CarTemplateViewModel.SelectedCarId),
                nameof(CarTemplateViewModel.WeightKg),
                nameof(CarTemplateViewModel.LockToLockRotation),
                nameof(CarTemplateViewModel.LockToLockRotationForSlider),
                nameof(CarTemplateViewModel.FfbSensGravel),
                nameof(CarTemplateViewModel.FfbSensTarmac)
            ],
            changes,
            "Car 1's snow value equals the template default, so it is not notified.");

        changes.Clear();
        template.SelectedCarId = 1;
        template.SelectedCarId = 5;

        Assert.AreEqual(1100, template.WeightKg);
        Assert.AreSequenceEqual([nameof(CarTemplateViewModel.SelectedCarId), nameof(CarTemplateViewModel.WeightKg)], changes);

        changes.Clear();
        template.SelectedCarId = 2;

        Assert.AreEqual(900, template.LockToLockRotation);
        Assert.IsFalse(template.IsDrivetrainFwd);
        Assert.IsTrue(template.IsDrivetrainRwd);
        Assert.IsNull(template.FfbSensGravel);
        Assert.IsFalse(template.FfbSensesHaveValue);
        Assert.IsTrue(template.HasErrors);
        Assert.AreSequenceEqual(
            [
                nameof(CarTemplateViewModel.SelectedCarId),
                nameof(CarTemplateViewModel.WeightKg),
                nameof(CarTemplateViewModel.LockToLockRotation),
                nameof(CarTemplateViewModel.LockToLockRotationForSlider),
                nameof(CarTemplateViewModel.IsDrivetrainFwd),
                nameof(CarTemplateViewModel.IsDrivetrainRwd),
                nameof(CarTemplateViewModel.FfbSensGravel),
                nameof(CarTemplateViewModel.FfbSensTarmac),
                nameof(CarTemplateViewModel.FfbSensSnow),
                nameof(CarTemplateViewModel.FfbSensesHaveValue)
            ],
            changes);

        changes.Clear();
        template.SelectedCarId = 3;

        Assert.AreEqual(Drivetrain.Awd, template.ToCalculationCar().Drivetrain);
        Assert.IsFalse(template.IsDrivetrainRwd);
        Assert.IsTrue(template.IsDrivetrainAwd);
        Assert.IsFalse(template.HasErrors);
        Assert.AreSequenceEqual(
            [
                nameof(CarTemplateViewModel.SelectedCarId),
                nameof(CarTemplateViewModel.WeightKg),
                nameof(CarTemplateViewModel.LockToLockRotation),
                nameof(CarTemplateViewModel.LockToLockRotationForSlider),
                nameof(CarTemplateViewModel.IsDrivetrainRwd),
                nameof(CarTemplateViewModel.IsDrivetrainAwd),
                nameof(CarTemplateViewModel.FfbSensGravel),
                nameof(CarTemplateViewModel.FfbSensTarmac),
                nameof(CarTemplateViewModel.FfbSensSnow),
                nameof(CarTemplateViewModel.FfbSensesHaveValue)
            ],
            changes);

        changes.Clear();
        template.SelectedCarId = 1;

        Assert.IsTrue(template.IsDrivetrainFwd);
        Assert.IsFalse(template.IsDrivetrainAwd);
        Assert.AreSequenceEqual(
            [
                nameof(CarTemplateViewModel.SelectedCarId),
                nameof(CarTemplateViewModel.WeightKg),
                nameof(CarTemplateViewModel.LockToLockRotation),
                nameof(CarTemplateViewModel.LockToLockRotationForSlider),
                nameof(CarTemplateViewModel.IsDrivetrainFwd),
                nameof(CarTemplateViewModel.IsDrivetrainAwd),
                nameof(CarTemplateViewModel.FfbSensGravel),
                nameof(CarTemplateViewModel.FfbSensTarmac),
                nameof(CarTemplateViewModel.FfbSensSnow)
            ],
            changes);

        changes.Clear();
        template.SelectedCarId = 0;

        Assert.AreEqual(1000, template.WeightKg, "Selecting the default car keeps the values.");
        Assert.AreSequenceEqual([nameof(CarTemplateViewModel.SelectedCarId)], changes);
        Assert.AreEqual(250, fixture.Car(2).FfbSensCalculated.Gravel, "Selecting cars recalculates.");
    }

    [TestMethod]
    public void WeightAndRotation_Edited_ResetSelectionAndSynchronizeSliderAndComboBox()
    {
        var fixture = ViewModelFixture.CreateLoaded();
        CarTemplateViewModel template = fixture.ViewModel.PrimaryTemplate;
        template.SelectedCarId = 1;
        List<string?> changes = ViewModelFixture.RecordPropertyChanges(template);

        template.WeightKg = 1234;
        template.WeightKg = 1234;

        Assert.AreEqual(1234, template.WeightKg);
        Assert.AreEqual(0, template.SelectedCarId);
        Assert.AreSequenceEqual([nameof(CarTemplateViewModel.WeightKg), nameof(CarTemplateViewModel.SelectedCarId)], changes);

        template.SelectedCarId = 1;
        changes.Clear();
        template.LockToLockRotationForSlider = 900;

        Assert.AreEqual(900, template.LockToLockRotation);
        Assert.AreEqual(0, template.SelectedCarId);
        Assert.AreSequenceEqual(
            [
                nameof(CarTemplateViewModel.LockToLockRotationForSlider),
                nameof(CarTemplateViewModel.SelectedCarId),
                nameof(CarTemplateViewModel.LockToLockRotation)
            ],
            changes);

        changes.Clear();
        template.LockToLockRotationForSlider = 2000;
        template.LockToLockRotation = 2000;

        Assert.AreEqual(900d, template.LockToLockRotationForSlider, "Values above the maximum are clamped.");
        Assert.IsEmpty(changes);

        template.LockToLockRotation = 720;

        Assert.AreEqual(720d, template.LockToLockRotationForSlider);
        Assert.AreSequenceEqual([nameof(CarTemplateViewModel.LockToLockRotation), nameof(CarTemplateViewModel.LockToLockRotationForSlider)], changes);

        template.LockToLockRotationForSlider = 100;

        Assert.AreEqual(360, template.LockToLockRotation, "Values below the minimum are clamped to the minimum available rotation.");

        template.LockToLockRotationForSlider = 900;
        template.LockToLockRotation = 100;

        Assert.AreEqual(360d, template.LockToLockRotationForSlider);
    }

    [TestMethod]
    [DataRow(CarTemplateViewModel.WeightKgMinimum - 1, CarTemplateViewModel.WeightKgMinimum)]
    [DataRow(CarTemplateViewModel.WeightKgMinimum, CarTemplateViewModel.WeightKgMinimum)]
    [DataRow(CarTemplateViewModel.WeightKgMaximum, CarTemplateViewModel.WeightKgMaximum)]
    [DataRow(CarTemplateViewModel.WeightKgMaximum + 1, CarTemplateViewModel.WeightKgMaximum)]
    public void WeightKg_Set_ClampsToFourDigitRange(int value, int expected)
    {
        CarTemplateViewModel template = new ViewModelFixture().ViewModel.PrimaryTemplate;

        template.WeightKg = value;

        Assert.AreEqual(expected, template.WeightKg);
    }

    [TestMethod]
    public void Rotation_OffListValues_SnapToNearestAvailableAndEmptyListPreservesInput()
    {
        var fixture = ViewModelFixture.CreateLoaded();
        CarTemplateViewModel template = fixture.ViewModel.PrimaryTemplate;

        template.LockToLockRotation = 650;
        Assert.AreEqual(720, template.LockToLockRotation);
        Assert.AreEqual(720d, template.LockToLockRotationForSlider);

        template.LockToLockRotationForSlider = 650;
        Assert.AreEqual(720, template.LockToLockRotation);

        CarTemplateViewModel unloadedTemplate = new ViewModelFixture().ViewModel.PrimaryTemplate;
        unloadedTemplate.LockToLockRotation = 650;
        Assert.AreEqual(650, unloadedTemplate.LockToLockRotation);
        unloadedTemplate.LockToLockRotationForSlider = 650.5;
        Assert.AreEqual(650.5, unloadedTemplate.LockToLockRotationForSlider);
    }

    [TestMethod]
    public void Drivetrain_FlagsSet_AreMutuallyExclusiveAndResetSelection()
    {
        var fixture = ViewModelFixture.CreateLoaded();
        CarTemplateViewModel template = fixture.ViewModel.PrimaryTemplate;
        template.SelectedCarId = 1;
        List<string?> changes = ViewModelFixture.RecordPropertyChanges(template);

        template.IsDrivetrainRwd = true;

        Assert.AreEqual(Drivetrain.Rwd, template.ToCalculationCar().Drivetrain);
        Assert.AreEqual(0, template.SelectedCarId);
        Assert.AreSequenceEqual(
            [
                nameof(CarTemplateViewModel.IsDrivetrainRwd),
                nameof(CarTemplateViewModel.IsDrivetrainFwd),
                nameof(CarTemplateViewModel.SelectedCarId)
            ],
            changes);

        changes.Clear();
        template.IsDrivetrainAwd = true;

        Assert.AreEqual(Drivetrain.Awd, template.ToCalculationCar().Drivetrain);
        Assert.AreSequenceEqual([nameof(CarTemplateViewModel.IsDrivetrainAwd), nameof(CarTemplateViewModel.IsDrivetrainRwd)], changes);

        changes.Clear();
        template.IsDrivetrainFwd = true;
        template.IsDrivetrainFwd = true;

        Assert.AreEqual(Drivetrain.Fwd, template.ToCalculationCar().Drivetrain);
        Assert.AreSequenceEqual([nameof(CarTemplateViewModel.IsDrivetrainFwd), nameof(CarTemplateViewModel.IsDrivetrainAwd)], changes);

        changes.Clear();
        template.IsDrivetrainRwd = true;
        template.IsDrivetrainRwd = true;
        template.IsDrivetrainFwd = true;

        Assert.AreSequenceEqual(
            [
                nameof(CarTemplateViewModel.IsDrivetrainRwd),
                nameof(CarTemplateViewModel.IsDrivetrainFwd),
                nameof(CarTemplateViewModel.IsDrivetrainFwd),
                nameof(CarTemplateViewModel.IsDrivetrainRwd)
            ],
            changes);

        template.IsDrivetrainRwd = true;
        template.IsDrivetrainRwd = false;
        template.IsDrivetrainAwd = true;
        template.IsDrivetrainAwd = false;
        template.IsDrivetrainFwd = true;
        template.IsDrivetrainFwd = false;

        Assert.IsTrue(template.IsDrivetrainFwd, "False radio updates do not uncheck the selected drivetrain.");
        Assert.IsFalse(template.IsDrivetrainRwd);
        Assert.IsFalse(template.IsDrivetrainAwd);
        Assert.AreEqual(Drivetrain.Fwd, template.ToCalculationCar().Drivetrain);
    }

    [TestMethod]
    public void FfbSens_SetWithoutPrimarySurface_ClampsAndValidatesMissingValues()
    {
        CarTemplateViewModel template = new ViewModelFixture().ViewModel.PrimaryTemplate;
        List<string?> changes = ViewModelFixture.RecordPropertyChanges(template);
        var errorChanges = new List<string?>();
        template.ErrorsChanged += (_, e) => errorChanges.Add(e.PropertyName);

        template.FfbSensGravel = CarFfbSens.MinimumSensitivity - 5;
        template.FfbSensTarmac = CarFfbSens.MaximumSensitivity + 4000;
        template.FfbSensSnow = null;

        Assert.AreEqual(CarFfbSens.MinimumSensitivity, template.FfbSensGravel);
        Assert.AreEqual(CarFfbSens.MaximumSensitivity, template.FfbSensTarmac);
        Assert.IsNull(template.FfbSensSnow);
        Assert.IsFalse(template.FfbSensesHaveValue);
        Assert.IsTrue(template.HasErrors);
        Assert.AreSequenceEqual([ViewModelTexts.ValueMissingError], template.GetErrors(nameof(CarTemplateViewModel.FfbSensSnow)).Cast<string>());
        Assert.IsEmpty(template.GetErrors(nameof(CarTemplateViewModel.FfbSensGravel)).Cast<string>());
        Assert.IsEmpty(template.GetErrors(null).Cast<string>());
        Assert.IsEmpty(template.GetErrors("Unknown").Cast<string>());
        Assert.AreSequenceEqual(
            [
                nameof(CarTemplateViewModel.FfbSensGravel),
                nameof(CarTemplateViewModel.FfbSensTarmac),
                nameof(CarTemplateViewModel.FfbSensSnow),
                nameof(CarTemplateViewModel.FfbSensesHaveValue)
            ],
            changes);
        Assert.AreSequenceEqual([nameof(CarTemplateViewModel.FfbSensSnow)], errorChanges, "Only the missing primary value creates an error.");

        errorChanges.Clear();
        template.FfbSensGravel = CarFfbSens.MinimumSensitivity;
        template.FfbSensSnow = null;

        Assert.IsEmpty(errorChanges, "Unchanged values are not validated again.");

        template.FfbSensSnow = 300;

        Assert.AreSequenceEqual([nameof(CarTemplateViewModel.FfbSensSnow)], errorChanges);
        Assert.IsFalse(template.HasErrors);
        Assert.IsTrue(template.FfbSensesHaveValue);
        Assert.AreEqual(
            new CarFfbSens { Gravel = CarFfbSens.MinimumSensitivity, Tarmac = CarFfbSens.MaximumSensitivity, Snow = 300 },
            template.ToCalculationCar().FfbSens);
    }

    [TestMethod]
    public void FfbSens_PrimarySurfaceSet_CopiesPrimaryValueScaledByAdjustmentsToOtherSurfaces()
    {
        MainViewModel viewModel = new ViewModelFixture().ViewModel;
        CarTemplateViewModel template = viewModel.PrimaryTemplate;
        viewModel.Adjustments.IsPrimarySurfaceGravel = true;
        viewModel.Adjustments.Tarmac = 50;
        List<string?> changes = ViewModelFixture.RecordPropertyChanges(template);

        template.FfbSensGravel = 25;
        template.FfbSensTarmac = 999;
        template.FfbSensSnow = 999;

        Assert.AreEqual(25, template.FfbSensGravel);
        Assert.AreEqual(13, template.FfbSensTarmac, "25 * 50% = 12.5 is rounded away from zero.");
        Assert.AreEqual(25, template.FfbSensSnow);
        Assert.AreEqual(
            CarTemplateViewModel.FfbSensDefault * 50 / 100,
            viewModel.SecondaryTemplate.FfbSensTarmac,
            "Adjustment changes copy into the secondary template: default * 50%.");
        Assert.AreSequenceEqual(
            [
                nameof(CarTemplateViewModel.FfbSensGravel),
                nameof(CarTemplateViewModel.FfbSensTarmac),
                nameof(CarTemplateViewModel.FfbSensSnow)
            ],
            changes,
            "Non-primary surfaces ignore direct edits.");

        template.FfbSensGravel = null;

        Assert.IsNull(template.FfbSensTarmac);
        Assert.IsNull(template.FfbSensSnow);
        Assert.AreSequenceEqual([ViewModelTexts.ValueMissingError], template.GetErrors(nameof(CarTemplateViewModel.FfbSensGravel)).Cast<string>());
        Assert.IsEmpty(template.GetErrors(nameof(CarTemplateViewModel.FfbSensTarmac)).Cast<string>(), "Only the primary surface is validated.");

        viewModel.Adjustments.IsPrimarySurfaceTarmac = true;
        template.FfbSensTarmac = 200;

        Assert.AreEqual(200, template.FfbSensGravel);
        Assert.AreEqual(200, template.FfbSensSnow);

        viewModel.Adjustments.IsPrimarySurfaceSnow = true;
        viewModel.Adjustments.Gravel = 150;
        template.FfbSensSnow = 400;

        Assert.AreEqual(600, template.FfbSensGravel);
        Assert.AreEqual(400, template.FfbSensTarmac);
        Assert.IsFalse(template.HasErrors);
    }

    [TestMethod]
    [DataRow(Drivetrain.Fwd, Drivetrain.Fwd)]
    [DataRow(Drivetrain.Rwd, Drivetrain.Rwd)]
    [DataRow(Drivetrain.Awd, Drivetrain.Awd)]
    [DataRow((Drivetrain)99, Drivetrain.Fwd)]
    public void ApplySettings_NoSelectedCar_AppliesTemplateValues(Drivetrain drivetrain, Drivetrain expectedDrivetrain)
    {
        var fixture = ViewModelFixture.CreateLoaded();
        CarTemplateViewModel template = fixture.ViewModel.SecondaryTemplate;
        template.SelectedCarId = 3;

        template.ApplySettings(new CarSettings
        {
            SelectedCarId = null,
            Drivetrain = drivetrain,
            WeightKg = 1500,
            LockToLockRotation = 900,
            FfbSensGravel = 110,
            FfbSensTarmac = 120,
            FfbSensSnow = 130
        });

        var calculationCar = template.ToCalculationCar();
        Assert.AreEqual(0, template.SelectedCarId);
        Assert.AreEqual(expectedDrivetrain, calculationCar.Drivetrain);
        Assert.AreEqual(expectedDrivetrain == Drivetrain.Fwd, template.IsDrivetrainFwd);
        Assert.AreEqual(expectedDrivetrain == Drivetrain.Rwd, template.IsDrivetrainRwd);
        Assert.AreEqual(expectedDrivetrain == Drivetrain.Awd, template.IsDrivetrainAwd);
        Assert.AreEqual(1500, calculationCar.WeightKg);
        Assert.AreEqual(900, calculationCar.MaxSteeringLock);
        Assert.AreEqual(900d, template.LockToLockRotationForSlider);
        Assert.AreEqual(new CarFfbSens { Gravel = 110, Tarmac = 120, Snow = 130 }, calculationCar.FfbSens);
    }

    [TestMethod]
    public void SelectedCarId_UnknownValue_FallsBackToDefaultWithoutChangingTemplateValues()
    {
        var fixture = ViewModelFixture.CreateLoaded();
        CarTemplateViewModel template = fixture.ViewModel.PrimaryTemplate;
        template.SelectedCarId = 1;
        int weightKg = template.WeightKg;
        int rotation = template.LockToLockRotation;
        CarFfbSens sensitivities = template.ToCalculationCar().FfbSens;

        template.SelectedCarId = 99;

        Assert.AreEqual(0, template.SelectedCarId);
        Assert.AreEqual(weightKg, template.WeightKg);
        Assert.AreEqual(rotation, template.LockToLockRotation);
        Assert.AreEqual(sensitivities, template.ToCalculationCar().FfbSens);

        template.SelectedCarId = 6;

        Assert.AreEqual(360, template.LockToLockRotation, "A personal rotation override is present in the rotation list.");
        Assert.AreEqual(6, template.SelectedCarId, "The car remains selectable when its override is not the cached rotation.");

        fixture.ViewModel.SecondaryTemplate.ApplySettings(new CarSettings { LockToLockRotation = 650 });
        Assert.AreEqual(720, fixture.ViewModel.SecondaryTemplate.LockToLockRotation, "A saved off-list rotation snaps to the nearest available value.");
    }
}
