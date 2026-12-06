namespace RsfRbrPowerSteering.ViewModel.Tests;

[TestClass]
public sealed class AdjustmentsViewModelTests
{
    [TestInitialize]
    public void TestInitialize()
        => TestWorkingDirectory.Clear();

    [TestMethod]
    public void Constructor_NotLoaded_HasDefaultValuesAndRangeMessages()
    {
        AdjustmentsViewModel adjustments = new ViewModelFixture().ViewModel.Adjustments;

        Assert.AreEqual(AdjustmentsViewModel.WeightRatioDefault, adjustments.WeightRatio);
        Assert.AreEqual(adjustments.MaximumRatio - AdjustmentsViewModel.WeightRatioDefault, adjustments.LockToLockRotationRatio);
        Assert.AreEqual(AdjustmentsViewModel.AdjustmentDefault, adjustments.Fwd);
        Assert.AreEqual(AdjustmentsViewModel.AdjustmentDefault, adjustments.Rwd);
        Assert.AreEqual(AdjustmentsViewModel.AdjustmentDefault, adjustments.Awd);
        Assert.AreEqual(AdjustmentsViewModel.AdjustmentDefault, adjustments.Gravel);
        Assert.AreEqual(AdjustmentsViewModel.AdjustmentDefault, adjustments.Tarmac);
        Assert.AreEqual(AdjustmentsViewModel.AdjustmentDefault, adjustments.Snow);
        Assert.IsLessThan(adjustments.MaximumDefault, adjustments.MinimumDefault);
        Assert.IsLessThan(adjustments.MaximumRatio, adjustments.MinimumRatio);
        Assert.IsNull(adjustments.PrimarySurface);
        Assert.IsTrue(adjustments.IsPrimarySurfaceNull);
        Assert.IsFalse(adjustments.IsPrimarySurfaceSet);
        Assert.IsFalse(adjustments.IsPrimarySurfaceGravel);
        Assert.IsFalse(adjustments.IsPrimarySurfaceTarmac);
        Assert.IsFalse(adjustments.IsPrimarySurfaceSnow);
        Assert.IsTrue(adjustments.IsPrimarySurfaceGravelOrNull);
        Assert.IsTrue(adjustments.IsPrimarySurfaceTarmacOrNull);
        Assert.IsTrue(adjustments.IsPrimarySurfaceSnowOrNull);
        string rangeMessageDefault = adjustments.RangeMessageDefault;
        string rangeMessageRatio = adjustments.RangeMessageRatio;

        Assert.AreEqual(
            string.Format(ViewModelTexts.RangeMessageFormat, adjustments.MinimumDefault, adjustments.MaximumDefault),
            rangeMessageDefault);
        Assert.AreEqual(
            string.Format(ViewModelTexts.RangeMessageFormat, adjustments.MinimumRatio, adjustments.MaximumRatio),
            rangeMessageRatio);
        Assert.AreSame(rangeMessageDefault, adjustments.RangeMessageDefault, "The message is cached.");
        Assert.AreSame(rangeMessageRatio, adjustments.RangeMessageRatio, "The message is cached.");
    }

    [TestMethod]
    public void Adjustments_SetOutOfRange_ClampAndNotifyOnlyOnChange()
    {
        AdjustmentsViewModel adjustments = new ViewModelFixture().ViewModel.Adjustments;
        List<string?> changes = ViewModelFixture.RecordPropertyChanges(adjustments);

        int minimum = adjustments.MinimumDefault;
        int maximum = adjustments.MaximumDefault;

        adjustments.WeightRatio = adjustments.MaximumRatio + 50;
        adjustments.WeightRatio = adjustments.MaximumRatio;
        adjustments.Fwd = minimum - 5;
        adjustments.Fwd = minimum;
        adjustments.Rwd = maximum * 2;
        adjustments.Rwd = maximum;
        adjustments.Awd = 0;
        adjustments.Awd = minimum;
        adjustments.Gravel = maximum + 1;
        adjustments.Gravel = maximum;
        adjustments.Tarmac = minimum - 1;
        adjustments.Tarmac = minimum;
        adjustments.Snow = maximum * 5;
        adjustments.Snow = maximum;

        Assert.AreEqual(adjustments.MaximumRatio, adjustments.WeightRatio);
        Assert.AreEqual(adjustments.MinimumRatio, adjustments.LockToLockRotationRatio);
        Assert.AreEqual(minimum, adjustments.Fwd);
        Assert.AreEqual(maximum, adjustments.Rwd);
        Assert.AreEqual(minimum, adjustments.Awd);
        Assert.AreEqual(maximum, adjustments.Gravel);
        Assert.AreEqual(minimum, adjustments.Tarmac);
        Assert.AreEqual(maximum, adjustments.Snow);
        Assert.AreSequenceEqual(
            [
                nameof(AdjustmentsViewModel.WeightRatio),
                nameof(AdjustmentsViewModel.LockToLockRotationRatio),
                nameof(AdjustmentsViewModel.Fwd),
                nameof(AdjustmentsViewModel.Rwd),
                nameof(AdjustmentsViewModel.Awd),
                nameof(AdjustmentsViewModel.Gravel),
                nameof(AdjustmentsViewModel.Tarmac),
                nameof(AdjustmentsViewModel.Snow)
            ],
            changes);

        changes.Clear();
        adjustments.LockToLockRotationRatio = adjustments.MaximumRatio + 30;

        Assert.AreEqual(adjustments.MinimumRatio, adjustments.WeightRatio);
        Assert.AreEqual(adjustments.MaximumRatio, adjustments.LockToLockRotationRatio);
        Assert.AreSequenceEqual([nameof(AdjustmentsViewModel.WeightRatio), nameof(AdjustmentsViewModel.LockToLockRotationRatio)], changes);

        adjustments.LockToLockRotationRatio = 30;

        Assert.AreEqual(adjustments.MaximumRatio - 30, adjustments.WeightRatio, "Both ratios add up to the maximum.");
    }

    [TestMethod]
    public void PrimarySurface_Changed_UpdatesFlagsResetsAdjustmentsAndNotifiesAffectedProperties()
    {
        AdjustmentsViewModel adjustments = new ViewModelFixture().ViewModel.Adjustments;
        adjustments.Gravel = 70;
        List<string?> changes = ViewModelFixture.RecordPropertyChanges(adjustments);

        adjustments.IsPrimarySurfaceGravel = true;

        Assert.AreEqual(SurfaceKind.Gravel, adjustments.PrimarySurface);
        Assert.IsTrue(adjustments.IsPrimarySurfaceGravel);
        Assert.IsTrue(adjustments.IsPrimarySurfaceSet);
        Assert.IsFalse(adjustments.IsPrimarySurfaceNull);
        Assert.IsTrue(adjustments.IsPrimarySurfaceGravelOrNull);
        Assert.IsFalse(adjustments.IsPrimarySurfaceTarmacOrNull);
        Assert.IsFalse(adjustments.IsPrimarySurfaceSnowOrNull);
        Assert.AreEqual(AdjustmentsViewModel.AdjustmentDefault, adjustments.Gravel, "The primary surface adjustment is reset.");
        Assert.AreSequenceEqual(
            [
                nameof(AdjustmentsViewModel.IsPrimarySurfaceSet),
                nameof(AdjustmentsViewModel.IsPrimarySurfaceNull),
                nameof(AdjustmentsViewModel.Gravel),
                nameof(AdjustmentsViewModel.IsPrimarySurfaceGravel),
                nameof(AdjustmentsViewModel.IsPrimarySurfaceGravelOrNull),
                nameof(AdjustmentsViewModel.IsPrimarySurfaceTarmac),
                nameof(AdjustmentsViewModel.IsPrimarySurfaceTarmacOrNull),
                nameof(AdjustmentsViewModel.IsPrimarySurfaceSnow),
                nameof(AdjustmentsViewModel.IsPrimarySurfaceSnowOrNull)
            ],
            changes);

        adjustments.Tarmac = 50;
        adjustments.Snow = 40;
        changes.Clear();
        adjustments.IsPrimarySurfaceGravel = true;
        adjustments.IsPrimarySurfaceTarmac = false;

        Assert.AreEqual(SurfaceKind.Gravel, adjustments.PrimarySurface, "A false radio update must not select or uncheck a surface.");
        Assert.IsTrue(adjustments.IsPrimarySurfaceGravel);
        Assert.IsFalse(adjustments.IsPrimarySurfaceTarmac);
        Assert.IsEmpty(changes);

        adjustments.IsPrimarySurfaceTarmac = true;

        Assert.AreEqual(SurfaceKind.Tarmac, adjustments.PrimarySurface);
        Assert.IsTrue(adjustments.IsPrimarySurfaceTarmac);
        Assert.IsFalse(adjustments.IsPrimarySurfaceGravel);
        Assert.AreEqual(AdjustmentsViewModel.AdjustmentDefault, adjustments.Tarmac);
        Assert.AreEqual(40, adjustments.Snow);
        Assert.AreSequenceEqual(
            [
                nameof(AdjustmentsViewModel.Tarmac),
                nameof(AdjustmentsViewModel.IsPrimarySurfaceGravel),
                nameof(AdjustmentsViewModel.IsPrimarySurfaceGravelOrNull),
                nameof(AdjustmentsViewModel.IsPrimarySurfaceTarmac),
                nameof(AdjustmentsViewModel.IsPrimarySurfaceTarmacOrNull)
            ],
            changes);

        changes.Clear();
        adjustments.IsPrimarySurfaceNull = false;

        Assert.IsNull(adjustments.PrimarySurface, "Setting false still clears the surface.");
        Assert.AreEqual(AdjustmentsViewModel.AdjustmentDefault, adjustments.Snow, "Clearing the primary surface resets all surface adjustments.");
        Assert.AreSequenceEqual(
            [
                nameof(AdjustmentsViewModel.IsPrimarySurfaceNull),
                nameof(AdjustmentsViewModel.IsPrimarySurfaceSet),
                nameof(AdjustmentsViewModel.IsPrimarySurfaceGravelOrNull),
                nameof(AdjustmentsViewModel.IsPrimarySurfaceTarmacOrNull),
                nameof(AdjustmentsViewModel.IsPrimarySurfaceSnowOrNull),
                nameof(AdjustmentsViewModel.Snow),
                nameof(AdjustmentsViewModel.IsPrimarySurfaceTarmac),
                nameof(AdjustmentsViewModel.IsPrimarySurfaceTarmacOrNull)
            ],
            changes);

        changes.Clear();
        adjustments.IsPrimarySurfaceSnow = true;

        Assert.AreEqual(SurfaceKind.Snow, adjustments.PrimarySurface);
        Assert.IsTrue(adjustments.IsPrimarySurfaceSnowOrNull);
        Assert.IsFalse(adjustments.IsPrimarySurfaceGravelOrNull);
        Assert.HasCount(8, changes);
    }
}
