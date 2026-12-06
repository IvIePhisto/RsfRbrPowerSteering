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
        IReadOnlyDictionary<int, CarFfbSens> swapped = CalculationUtility.CalculateFfbSenses(
            cars, (decimal)weightRatio, NeutralFactors, carB, carA);

        // Assert
        Assert.HasCount(1, result);
        CarFfbSens ffbSens = result[7];
        Assert.AreEqual(expectedGravel, ffbSens.Gravel);
        Assert.AreEqual(expectedTarmac, ffbSens.Tarmac);
        Assert.IsNull(ffbSens.Snow, "A surface without template sensitivities must stay unset.");
        Assert.AreEqual(ToTuple(ffbSens), ToTuple(swapped[7]), "Swapping templates must preserve interpolation.");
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
        Assert.AreEqual((865, (int?)null, CarFfbSens.MinimumSensitivity), ToTuple(result[1]), "RWD car: the calculated snow sensitivity below the minimum clamps to the minimum.");
        Assert.AreEqual(ToTuple(result[1]), ToTuple(result[2]), "Cars with identical characteristics get identical values.");
        Assert.AreEqual((216, (int?)null, CarFfbSens.MinimumSensitivity), ToTuple(result[3]), "FWD car: 865 * 0.25 = 216.25 -> 216, snow below the supported range clamps to the minimum.");
        Assert.AreEqual((2600, (int?)null, CarFfbSens.MinimumSensitivity), ToTuple(result[4]), "AWD car: 1300 * 2 = 2600, snow below the supported range clamps to the minimum.");
        Assert.AreEqual((1300, (int?)null, CarFfbSens.MinimumSensitivity), ToTuple(result[5]), "RWD car with a different rotation has snow clamped to the minimum.");
    }

    [TestMethod]
    public async Task CalculateFfbSenses_NormalizedSensitivities_ClampsToSupportedBounds()
    {
        IReadOnlyList<CarInfo> cars = await TestCars.CreateAsync(
            (1, 900, 1000, Drivetrain.Rwd),
            (2, 900, 1000, Drivetrain.Rwd));
        var template = new CalculationCar(
            900,
            1000,
            new CarFfbSens
            {
                Gravel = CarFfbSens.MinimumSensitivity - 1,
                Tarmac = CarFfbSens.MinimumSensitivity,
                Snow = CarFfbSens.MaximumSensitivity + 1
            },
            Drivetrain.Rwd);

        IReadOnlyDictionary<int, CarFfbSens> result = CalculationUtility.CalculateFfbSenses(
            cars, 0M, NeutralFactors, template, template);

        Assert.AreEqual(
            (CarFfbSens.MinimumSensitivity, (int?)CarFfbSens.MinimumSensitivity, CarFfbSens.MaximumSensitivity),
            ToTuple(result[1]));
        Assert.AreEqual(ToTuple(result[1]), ToTuple(result[2]));
    }

    [TestMethod]
    [DataRow(0.0)]
    [DataRow(0.3)]
    [DataRow(1.0)]
    public async Task CalculateFfbSenses_EqualTemplateWeights_UsesRotationOnlyRegardlessOfWeightRatio(double weightRatio)
    {
        // Arrange
        var carA = new CalculationCar(900, 1000, new CarFfbSens { Gravel = null, Tarmac = 1500, Snow = 800 }, Drivetrain.Rwd);
        var carB = new CalculationCar(600, 1000, new CarFfbSens { Gravel = null, Tarmac = 1700, Snow = 900 }, Drivetrain.Rwd);
        IReadOnlyList<CarInfo> cars = await TestCars.CreateAsync(
            (1, 600, 800, Drivetrain.Rwd),
            (2, 750, 1000, Drivetrain.Rwd),
            (3, 900, 1200, Drivetrain.Rwd),
            (4, 750, 1400, Drivetrain.Rwd));

        // Act
        IReadOnlyDictionary<int, CarFfbSens> result = CalculationUtility.CalculateFfbSenses(
            cars, (decimal)weightRatio, NeutralFactors, carA, carB);
        IReadOnlyDictionary<int, CarFfbSens> swapped = CalculationUtility.CalculateFfbSenses(
            cars, (decimal)weightRatio, NeutralFactors, carB, carA);

        // Assert
        Assert.HasCount(4, result);
        Assert.AreEqual(((int?)null, 1700, 900), ToTuple(result[1]));
        Assert.AreEqual(((int?)null, 1600, 850), ToTuple(result[2]));
        Assert.AreEqual(((int?)null, 1500, 800), ToTuple(result[3]));
        Assert.AreEqual(ToTuple(result[2]), ToTuple(result[4]), "Different target weights must not affect rotation-only scaling.");
        foreach (CarInfo car in cars)
        {
            Assert.AreEqual(ToTuple(result[car.Id]), ToTuple(swapped[car.Id]), $"Template order for car {car.Id}.");
        }
    }

    [TestMethod]
    [DataRow(0.0)]
    [DataRow(0.3)]
    [DataRow(1.0)]
    public async Task CalculateFfbSenses_EqualTemplateWeightsAndRotations_UsesDrivetrainAdjustedMean(double weightRatio)
    {
        // Arrange
        var factors = new DrivetrainFactors(fwd: 0.25M, rwd: 1M, awd: 2M);
        var carA = new CalculationCar(900, 1000, new CarFfbSens { Gravel = null, Tarmac = 3000, Snow = 1600 }, Drivetrain.Awd);
        var carB = new CalculationCar(900, 1000, new CarFfbSens { Gravel = 100, Tarmac = 425, Snow = 225 }, Drivetrain.Fwd);
        IReadOnlyList<CarInfo> cars = await TestCars.CreateAsync(
            (1, 600, 800, Drivetrain.Rwd),
            (2, 900, 1000, Drivetrain.Fwd),
            (3, 1200, 1400, Drivetrain.Awd));

        // Act
        IReadOnlyDictionary<int, CarFfbSens> result = CalculationUtility.CalculateFfbSenses(
            cars, (decimal)weightRatio, factors, carA, carB);
        IReadOnlyDictionary<int, CarFfbSens> swapped = CalculationUtility.CalculateFfbSenses(
            cars, (decimal)weightRatio, factors, carB, carA);

        // Assert
        Assert.HasCount(3, result);
        Assert.AreEqual(((int?)null, 1600, 850), ToTuple(result[1]), "Average the drivetrain-neutral sensitivities, not the raw values.");
        Assert.AreEqual(((int?)null, 400, 213), ToTuple(result[2]), "Apply target drivetrain scaling and round the normalization midpoint away from zero.");
        Assert.AreEqual(((int?)null, 3200, 1700), ToTuple(result[3]));
        foreach (CarInfo car in cars)
        {
            Assert.AreEqual(ToTuple(result[car.Id]), ToTuple(swapped[car.Id]), $"Template order for car {car.Id}.");
        }
    }

    [TestMethod]
    [DataRow(0.0, 1600, 850)]
    [DataRow(0.3, 1630, 865)]
    [DataRow(1.0, 1700, 900)]
    public async Task CalculateFfbSenses_EqualTemplateRotations_BlendsConstantRotationWithWeightScaling(
        double weightRatio, int expectedTarmac, int expectedSnow)
    {
        // Arrange
        var carA = new CalculationCar(900, 1000, new CarFfbSens { Tarmac = 1500, Snow = 800 }, Drivetrain.Rwd);
        var carB = new CalculationCar(900, 1200, new CarFfbSens { Tarmac = 1700, Snow = 900 }, Drivetrain.Rwd);
        IReadOnlyList<CarInfo> cars = await TestCars.CreateAsync(
            (1, 600, 1200, Drivetrain.Rwd),
            (2, 1200, 1200, Drivetrain.Rwd));

        // Act
        IReadOnlyDictionary<int, CarFfbSens> result = CalculationUtility.CalculateFfbSenses(
            cars, (decimal)weightRatio, NeutralFactors, carA, carB);
        IReadOnlyDictionary<int, CarFfbSens> swapped = CalculationUtility.CalculateFfbSenses(
            cars, (decimal)weightRatio, NeutralFactors, carB, carA);

        // Assert
        Assert.HasCount(2, result);
        foreach (CarInfo car in cars)
        {
            Assert.AreEqual(((int?)null, expectedTarmac, expectedSnow), ToTuple(result[car.Id]));
            Assert.AreEqual(ToTuple(result[car.Id]), ToTuple(swapped[car.Id]), $"Template order for car {car.Id}.");
        }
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
        Assert.StartsWith(ModelTexts.WeightRatioRangeError, exception.Message);
    }

    private static (int? Gravel, int? Tarmac, int? Snow) ToTuple(CarFfbSens ffbSens)
        => (ffbSens.Gravel, ffbSens.Tarmac, ffbSens.Snow);
}
