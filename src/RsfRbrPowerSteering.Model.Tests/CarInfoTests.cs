using RsfRbrPowerSteering.Model.Rsf;
using System.Text.Json;

namespace RsfRbrPowerSteering.Model.Tests;

[TestClass]
public sealed class CarInfoTests
{
    public TestContext TestContext { get; set; }

    [TestInitialize]
    public void Initialize() => TestWorkingDirectory.CopyStandardData();

    [TestCleanup]
    public void Cleanup() => TestWorkingDirectory.Clear();

    [TestMethod]
    public async Task ReadCarsAsync_StandardRsfCache_ReturnsParsedCarsById()
    {
        // Act
        IReadOnlyDictionary<int, CarInfo> cars = await CarInfo.ReadCarsAsync(TestContext.CancellationToken);

        // Assert
        Assert.HasCount(100, cars, "Every car of cars_data.json except the empty placeholder with ID 0.");
        Assert.IsFalse(cars.ContainsKey(0));
        Assert.AreSequenceEqual(cars.Keys, cars.Values.Select(car => car.Id));
        AssertCar(cars[17], 17, "Fiat 126 Grp2", 835, 729, Drivetrain.Rwd);
        AssertCar(cars[20], 20, "Trabant P 800 RS GrpA", 756, 780, Drivetrain.Fwd);
        AssertCar(cars[18], 18, "Audi quattro Grp4", 900, 1440, Drivetrain.Awd); // "AWD w/o torque split (50:50)"
        AssertCar(cars[43], 43, "Ford Escort Mk V RS Cosworth Grp", 864, 1420, Drivetrain.Awd); // "AWD with torque split"
    }

    [TestMethod]
    [DataRow("1234kg", 1234)]
    [DataRow("-12kg", -12)]
    public async Task ReadCarsAsync_WeightWithSuffix_ParsesNumericPart(string weight, int expectedWeight)
    {
        await File.WriteAllTextAsync(
            RsfFiles.CarsDataFile.FullName,
            JsonSerializer.Serialize(new[] { new { car_id = "17", steering_wheel = "900", weight, drive_train = "RWD" } }),
            TestContext.CancellationToken);

        IReadOnlyDictionary<int, CarInfo> cars = await CarInfo.ReadCarsAsync(TestContext.CancellationToken);

        Assert.HasCount(1, cars);
        Assert.AreEqual(expectedWeight, cars[17].WeightKg);
    }

    [TestMethod]
    [DataRow("kg")]
    [DataRow("not-a-numberkg")]
    public async Task ReadCarsAsync_InvalidWeight_ThrowsFormatException(string weight)
    {
        await File.WriteAllTextAsync(
            RsfFiles.CarsDataFile.FullName,
            JsonSerializer.Serialize(new[] { new { car_id = "17", steering_wheel = "900", weight, drive_train = "RWD" } }),
            TestContext.CancellationToken);

        await Assert.ThrowsExactlyAsync<FormatException>(() => CarInfo.ReadCarsAsync(TestContext.CancellationToken));
    }

    private static void AssertCar(CarInfo car, int id, string name, int lockToLockRotation, int weightKg, Drivetrain drivetrain)
    {
        Assert.AreEqual(id, car.Id);
        Assert.AreEqual(name, car.Name);
        Assert.AreEqual(lockToLockRotation, car.LockToLockRotation);
        Assert.AreEqual(weightKg, car.WeightKg);
        Assert.AreEqual(drivetrain, car.Drivetrain);
    }
}
