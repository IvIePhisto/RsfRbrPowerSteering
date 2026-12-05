using RsfRbrPowerSteering.Model.Calculation;

namespace RsfRbrPowerSteering.Model.Tests.Calculation;

[TestClass]
public sealed class CalculationUtilityTests
{
    private static readonly DrivetrainFactors NeutralFactors = new(1M, 1M, 1M);

    [TestCleanup]
    public void Cleanup() => TestWorkingDirectory.Clear();

    [TestMethod]
    [DataRow(0.0, 821, 1642, DisplayName = "Weight ratio 0 uses lock-to-lock rotation only")]
    [DataRow(1.0, 850, 1700, DisplayName = "Weight ratio 1 uses weight only")]
    [DataRow(0.3, 830, 1659, DisplayName = "Weight ratio 0.3 blends both and rounds")]
    public async Task CalculateFfbSenses_WeightRatio_InterpolatesLinearlyBetweenTemplateCars(
        double weightRatio,
        int expectedGravel,
        int expectedTarmac)
    {
        // Arrange
        // Lock-to-lock: gravel = rotation + 100, tarmac = 2 * rotation + 200.
        // Weight:       gravel = 2500 - 1.5 * kg, tarmac = 5000 - 3 * kg.
        var carA = new CalculationCar(900, 1000, new CarFfbSens { Gravel = 1000, Tarmac = 2000, Snow = null }, Drivetrain.Rwd);
        var carB = new CalculationCar(600, 1200, new CarFfbSens { Gravel = 700, Tarmac = 1400, Snow = null }, Drivetrain.Rwd);
        IReadOnlyList<CarInfo> cars = await TestCars.CreateAsync((7, 721, 1100, Drivetrain.Rwd));

        // Act
        IReadOnlyDictionary<int, CarFfbSens> result = CalculationUtility.CalculateFfbSenses(
            cars, (decimal)weightRatio, NeutralFactors, carA, carB);

        // Assert
        Assert.HasCount(1, result);
        CarFfbSens ffbSens = result[7];
        Assert.AreEqual(expectedGravel, ffbSens.Gravel);
        Assert.AreEqual(expectedTarmac, ffbSens.Tarmac);
        Assert.IsNull(ffbSens.Snow, "A surface without template sensitivities must stay unset.");
    }

    [TestMethod]
    public async Task CalculateFfbSenses_DifferentDrivetrains_DividesTemplatesAndScalesEachCarByItsDrivetrainFactor()
    {
        // Arrange
        var factors = new DrivetrainFactors(fwd: 0.25M, rwd: 1M, awd: 2M);
        // Drivetrain-neutral template sensitivities: A gravel 2000 / 2 = 1000, snow 4 / 2 = 2; B gravel 175 / 0.25 = 700, snow 1 / 0.25 = 4.
        // Resulting lock-to-lock lines: gravel = 0.75 * rotation + 325, snow = 6.5 - 0.005 * rotation.
        var carA = new CalculationCar(900, 1000, new CarFfbSens { Gravel = 2000, Tarmac = null, Snow = 4 }, Drivetrain.Awd);
        var carB = new CalculationCar(500, 1000, new CarFfbSens { Gravel = 175, Tarmac = null, Snow = 1 }, Drivetrain.Fwd);
        IReadOnlyList<CarInfo> cars = await TestCars.CreateAsync(
            (1, 720, 1100, Drivetrain.Rwd),
            (2, 720, 1100, Drivetrain.Rwd),
            (3, 720, 1100, Drivetrain.Fwd),
            (4, 1300, 1100, Drivetrain.Awd),
            (5, 1300, 1100, Drivetrain.Rwd));

        // Act
        IReadOnlyDictionary<int, CarFfbSens> result = CalculationUtility.CalculateFfbSenses(cars, 0M, factors, carA, carB);

        // Assert
        Assert.HasCount(5, result);
        Assert.AreEqual((865, (int?)null, 3), ToTuple(result[1]), "RWD car: neutral values (865, 2.9 -> 3).");
        Assert.AreEqual(ToTuple(result[1]), ToTuple(result[2]), "Cars with identical characteristics get identical values.");
        Assert.AreEqual((216, (int?)null, 1), ToTuple(result[3]), "FWD car: 865 * 0.25 = 216.25 -> 216, 3 * 0.25 = 0.75 -> 1.");
        Assert.AreEqual((2600, (int?)null, 1), ToTuple(result[4]), "AWD car: 1300 * 2 = 2600, snow 0 is raised to the minimum of 1.");
                Assert.AreEqual((1300, (int?)null, 1), ToTuple(result[5]), "RWD car with a different rotation is calculated separately.");
    }

    [TestMethod]
    public async Task CalculateFfbSenses_TemplateCarsWithEqualValue_UsesSlopeOfOneThroughFirstTemplateCar()
    {
        // Arrange
        // Both template cars weigh 1000 kg, so no slope can be derived from them. The implementation then uses a slope of 1
        // anchored at template car A (sensitivity = kg + (A - 1000)) and ignores template car B's sensitivities.
        var carA = new CalculationCar(900, 1000, new CarFfbSens { Gravel = null, Tarmac = 1500, Snow = 800 }, Drivetrain.Rwd);
        var carB = new CalculationCar(600, 1000, new CarFfbSens { Gravel = null, Tarmac = 1700, Snow = 900 }, Drivetrain.Rwd);
        IReadOnlyList<CarInfo> cars = await TestCars.CreateAsync(
            (1, 700, 1000, Drivetrain.Rwd),
            (2, 700, 1200, Drivetrain.Rwd));

        // Act
        IReadOnlyDictionary<int, CarFfbSens> result = CalculationUtility.CalculateFfbSenses(cars, 1M, NeutralFactors, carA, carB);

        // Assert
        Assert.HasCount(2, result);
        Assert.AreEqual(((int?)null, 1500, 800), ToTuple(result[1]), "A car with the template weight gets template car A's values.");
        Assert.AreEqual(((int?)null, 1700, 1000), ToTuple(result[2]), "200 kg more adds 200 to every set surface.");
    }

    [TestMethod]
    [DataRow(-0.01)]
    [DataRow(1.01)]
    public void CalculateFfbSenses_WeightRatioOutOfRange_ThrowsArgumentOutOfRangeException(double weightRatio)
    {
        // Arrange
        var car = new CalculationCar(900, 1000, new CarFfbSens { Gravel = 1000 }, Drivetrain.Rwd);

        // Act & Assert
        ArgumentOutOfRangeException exception = Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => CalculationUtility.CalculateFfbSenses([], (decimal)weightRatio, NeutralFactors, car, car));
        Assert.AreEqual("weightRatio", exception.ParamName);
        Assert.StartsWith(
            "The weight ratio must be greater than or equal to zero and less than or equal to one.",
            exception.Message);
    }

    private static (int? Gravel, int? Tarmac, int? Snow) ToTuple(CarFfbSens ffbSens)
        => (ffbSens.Gravel, ffbSens.Tarmac, ffbSens.Snow);
}
