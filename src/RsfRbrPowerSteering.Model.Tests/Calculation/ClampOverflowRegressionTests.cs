using RsfRbrPowerSteering.Model.Calculation;

namespace RsfRbrPowerSteering.Model.Tests.Calculation;

[TestClass]
public sealed class ClampOverflowRegressionTests
{
    [TestCleanup]
    public void Cleanup() => TestWorkingDirectory.Clear();

    [TestMethod]
    public async Task CalculateFfbSenses_ScaledSensitivityExceedsIntRange_ClampsToMaximum()
    {
        IReadOnlyList<CarInfo> cars = await TestCars.CreateAsync((1, 900, 9999, Drivetrain.Awd));
        var factors = new DrivetrainFactors(0.1M, 1M, 10M);
        var first = new CalculationCar(900, 1, new CarFfbSens { Gravel = 10 }, Drivetrain.Fwd);
        var second = new CalculationCar(900, 2, new CarFfbSens { Gravel = 5000 }, Drivetrain.Fwd);

        IReadOnlyDictionary<int, CarFfbSens> result = CalculationUtility.CalculateFfbSenses(cars, 1M, factors, first, second);

        Assert.AreEqual(CarFfbSens.MaximumSensitivity, result[1].Gravel);
    }

    [TestMethod]
    public async Task CalculateFfbSenses_ExtrapolatedSensitivityExceedsIntRange_ClampsToMaximum()
    {
        IReadOnlyList<CarInfo> cars = await TestCars.CreateAsync((1, 50000, 1000, Drivetrain.Awd));
        var factors = new DrivetrainFactors(0.1M, 1M, 10M);
        var first = new CalculationCar(1, 1000, new CarFfbSens { Gravel = 10 }, Drivetrain.Fwd);
        var second = new CalculationCar(2, 1000, new CarFfbSens { Gravel = 5000 }, Drivetrain.Fwd);

        IReadOnlyDictionary<int, CarFfbSens> result = CalculationUtility.CalculateFfbSenses(cars, 0M, factors, first, second);

        Assert.AreEqual(CarFfbSens.MaximumSensitivity, result[1].Gravel);
    }

    [TestMethod]
    public async Task CalculateFfbSenses_OppositeExtrapolationsExceedIntRange_BlendsBeforeClamping()
    {
        IReadOnlyList<CarInfo> cars = await TestCars.CreateAsync((1, 3000000, 3000000, Drivetrain.Rwd));
        var factors = new DrivetrainFactors(0.1M, 1M, 10M);
        var first = new CalculationCar(1, 2, new CarFfbSens { Gravel = 100 }, Drivetrain.Fwd);
        var second = new CalculationCar(2, 1, new CarFfbSens { Gravel = 200 }, Drivetrain.Fwd);

        IReadOnlyDictionary<int, CarFfbSens> result = CalculationUtility.CalculateFfbSenses(cars, 0.5M, factors, first, second);

        // Rotation gives 3,000,000,000 and weight gives -2,999,997,000; their mean is still in range.
        Assert.AreEqual(1500, result[1].Gravel);
        Assert.IsNull(result[1].Tarmac);
        Assert.IsNull(result[1].Snow);
    }

    [TestMethod]
    public async Task CalculateFfbSenses_Midpoints_RoundsIntermediateValuesToEvenThenScalingAwayFromZero()
    {
        IReadOnlyList<CarInfo> cars = await TestCars.CreateAsync((1, 101, 100, Drivetrain.Rwd));
        var factors = new DrivetrainFactors(1M, 1.25M, 1M);
        var first = new CalculationCar(100, 100, new CarFfbSens { Gravel = 10 }, Drivetrain.Fwd);
        var second = new CalculationCar(102, 102, new CarFfbSens { Gravel = 15 }, Drivetrain.Fwd);

        IReadOnlyDictionary<int, CarFfbSens> result = CalculationUtility.CalculateFfbSenses(cars, 0.75M, factors, first, second);

        // Rotation 12.5 -> 12; blended 10.5 -> 10; drivetrain-scaled 12.5 -> 13.
        Assert.AreEqual(13, result[1].Gravel);
    }

    [TestMethod]
    public async Task CalculateFfbSenses_EqualTemplatesWithFractionalMean_RoundsBeforeDrivetrainScaling()
    {
        IReadOnlyList<CarInfo> cars = await TestCars.CreateAsync((1, 900, 1000, Drivetrain.Awd));
        var factors = new DrivetrainFactors(1M, 1M, 10M);
        var first = new CalculationCar(900, 1000, new CarFfbSens { Gravel = 20 }, Drivetrain.Fwd);
        var second = new CalculationCar(900, 1000, new CarFfbSens { Gravel = 21 }, Drivetrain.Fwd);

        IReadOnlyDictionary<int, CarFfbSens> result = CalculationUtility.CalculateFfbSenses(cars, 0M, factors, first, second);

        Assert.AreEqual(200, result[1].Gravel, "The mean 20.5 rounds to even before target drivetrain scaling.");
    }
}
