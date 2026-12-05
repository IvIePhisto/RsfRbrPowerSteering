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

        Assert.AreEqual(50, adjustments.WeightRatio);
        Assert.AreEqual(50, adjustments.LockToLockRotationRatio);
        Assert.AreEqual(100, adjustments.Fwd);
        Assert.AreEqual(100, adjustments.Rwd);
        Assert.AreEqual(100, adjustments.Awd);
        Assert.AreEqual(100, adjustments.Gravel);
        Assert.AreEqual(100, adjustments.Tarmac);
        Assert.AreEqual(100, adjustments.Snow);
        Assert.AreEqual(10, adjustments.MinimumDefault);
        Assert.AreEqual(1000, adjustments.MaximumDefault);
        Assert.AreEqual(0, adjustments.MinimumRatio);
        Assert.AreEqual(100, adjustments.MaximumRatio);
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

        Assert.AreEqual("Please enter a whole number between 10 and 1000.", rangeMessageDefault);
        Assert.AreEqual("Please enter a whole number between 0 and 100.", rangeMessageRatio);
        Assert.AreSame(rangeMessageDefault, adjustments.RangeMessageDefault, "The message is cached.");
        Assert.AreSame(rangeMessageRatio, adjustments.RangeMessageRatio, "The message is cached.");
    }

    [TestMethod]
    public void Adjustments_SetOutOfRange_ClampAndNotifyOnlyOnChange()
    {
        AdjustmentsViewModel adjustments = new ViewModelFixture().ViewModel.Adjustments;
        List<string?> changes = ViewModelFixture.RecordPropertyChanges(adjustments);

        adjustments.WeightRatio = 150;
        adjustments.WeightRatio = 100;
        adjustments.Fwd = 5;
        adjustments.Fwd = 10;
        adjustments.Rwd = 2000;
        adjustments.Rwd = 1000;
        adjustments.Awd = 0;
        adjustments.Awd = 10;
        adjustments.Gravel = 1001;
        adjustments.Gravel = 1000;
        adjustments.Tarmac = 9;
        adjustments.Tarmac = 10;
        adjustments.Snow = 5000;
        adjustments.Snow = 1000;

        Assert.AreEqual(100, adjustments.WeightRatio);
        Assert.AreEqual(0, adjustments.LockToLockRotationRatio);
        Assert.AreEqual(10, adjustments.Fwd);
        Assert.AreEqual(1000, adjustments.Rwd);
        Assert.AreEqual(10, adjustments.Awd);
        Assert.AreEqual(1000, adjustments.Gravel);
        Assert.AreEqual(10, adjustments.Tarmac);
        Assert.AreEqual(1000, adjustments.Snow);
        Assert.AreSequenceEqual(
            ["WeightRatio", "LockToLockRotationRatio", "Fwd", "Rwd", "Awd", "Gravel", "Tarmac", "Snow"],
            changes);

        changes.Clear();
        adjustments.LockToLockRotationRatio = 130;

        Assert.AreEqual(0, adjustments.WeightRatio);
        Assert.AreEqual(100, adjustments.LockToLockRotationRatio);
        Assert.AreSequenceEqual(["WeightRatio", "LockToLockRotationRatio"], changes);

        adjustments.LockToLockRotationRatio = 30;

        Assert.AreEqual(70, adjustments.WeightRatio);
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
        Assert.AreEqual(100, adjustments.Gravel, "The primary surface adjustment is reset.");
        Assert.AreSequenceEqual(
            [
                "IsPrimarySurfaceSet",
                "IsPrimarySurfaceNull",
                "Gravel",
                "IsPrimarySurfaceGravel",
                "IsPrimarySurfaceGravelOrNull",
                "IsPrimarySurfaceTarmac",
                "IsPrimarySurfaceTarmacOrNull",
                "IsPrimarySurfaceSnow",
                "IsPrimarySurfaceSnowOrNull"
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
        Assert.AreEqual(100, adjustments.Tarmac);
        Assert.AreEqual(40, adjustments.Snow);
        Assert.AreSequenceEqual(
            [
                "Tarmac",
                "IsPrimarySurfaceGravel",
                "IsPrimarySurfaceGravelOrNull",
                "IsPrimarySurfaceTarmac",
                "IsPrimarySurfaceTarmacOrNull"
            ],
            changes);

        changes.Clear();
        adjustments.IsPrimarySurfaceNull = false;

        Assert.IsNull(adjustments.PrimarySurface, "Setting false still clears the surface.");
        Assert.AreEqual(100, adjustments.Snow, "Clearing the primary surface resets all surface adjustments.");
        Assert.AreSequenceEqual(
            [
                "IsPrimarySurfaceNull",
                "IsPrimarySurfaceSet",
                "IsPrimarySurfaceGravelOrNull",
                "IsPrimarySurfaceTarmacOrNull",
                "IsPrimarySurfaceSnowOrNull",
                "Snow",
                "IsPrimarySurfaceTarmac",
                "IsPrimarySurfaceTarmacOrNull"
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
