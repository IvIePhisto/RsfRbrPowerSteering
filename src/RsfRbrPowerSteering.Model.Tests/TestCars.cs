using RsfRbrPowerSteering.Model.Rsf;
using System.Text.Json;

namespace RsfRbrPowerSteering.Model.Tests;

/// <summary>
/// <see cref="CarInfo"/> can only be created by reading the RSF cache, so test cars are written as RSF cache files
/// into the working directory and read back through the public <see cref="CarInfo.ReadCarsAsync"/> API.
/// </summary>
internal static class TestCars
{
    public static async Task<IReadOnlyList<CarInfo>> CreateAsync(
        params (int Id, int LockToLockRotation, int WeightKg, Drivetrain Drivetrain)[] cars)
    {
        RsfFiles.CarsFile.Directory!.Create();

        IEnumerable<Dictionary<string, string>> carsJson = cars.Select(car => new Dictionary<string, string>
        {
            ["id"] = $"{car.Id}",
            ["name"] = $"Car {car.Id}"
        });
        IEnumerable<Dictionary<string, string>> carsDataJson = cars.Select(car => new Dictionary<string, string>
        {
            ["car_id"] = $"{car.Id}",
            ["drive_train"] = car.Drivetrain.ToString().ToUpperInvariant(),
            ["weight"] = $"{car.WeightKg}kg",
            ["steering_wheel"] = $"{car.LockToLockRotation}"
        });

        await File.WriteAllTextAsync(RsfFiles.CarsFile.FullName, JsonSerializer.Serialize(carsJson));
        await File.WriteAllTextAsync(RsfFiles.CarsDataFile.FullName, JsonSerializer.Serialize(carsDataJson));

        IReadOnlyDictionary<int, CarInfo> carInfos = await CarInfo.ReadCarsAsync();

        return [.. cars.Select(car => carInfos[car.Id])];
    }
}
