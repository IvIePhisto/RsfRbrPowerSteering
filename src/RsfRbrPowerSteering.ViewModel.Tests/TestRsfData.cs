using RsfRbrPowerSteering.Model;
using RsfRbrPowerSteering.Model.Rsf;
using RsfRbrPowerSteering.Settings;
using System.Text;
using System.Text.Json;

namespace RsfRbrPowerSteering.ViewModel.Tests;

/// <summary>
/// Writes small, deterministic RSF data files (car cache, personal ini, settings) into the test working directory.
/// </summary>
internal static class TestRsfData
{
    public sealed record Car(int Id, int LockToLockRotation, int WeightKg, Drivetrain Drivetrain);

    public sealed record PersonalCar(int Id, int? Gravel, int? Tarmac, int? Snow, int? SteeringRotation = null);

    /// <summary>
    /// Cache cars. Car 4 and car 7 are known to RSF but have no personal section in the standard ini.
    /// </summary>
    public static readonly Car[] StandardCars =
    [
        new(1, 540, 1000, Drivetrain.Fwd),
        new(2, 900, 1200, Drivetrain.Rwd),
        new(3, 720, 1400, Drivetrain.Awd),
        new(4, 540, 1000, Drivetrain.Awd),
        new(5, 540, 1100, Drivetrain.Fwd),
        new(6, 720, 1300, Drivetrain.Awd),
        new(7, 360, 800, Drivetrain.Rwd)
    ];

    /// <summary>
    /// Personal cars. Car 6 overrides its steering rotation, car 99 is unknown to the cache.
    /// </summary>
    public static readonly PersonalCar[] StandardPersonalCars =
    [
        new(1, 100, 200, 300),
        new(2, null, null, null),
        new(3, 500, 500, 500),
        new(5, 100, 200, 300),
        new(6, 600, 600, 600, 360),
        new(99, 700, 700, 700)
    ];

    public static void WriteStandard()
    {
        WriteCars(StandardCars);
        WritePersonalCars(StandardPersonalCars);
    }

    public static void WriteCars(params Car[] cars)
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

        File.WriteAllText(RsfFiles.CarsFile.FullName, JsonSerializer.Serialize(carsJson));
        File.WriteAllText(RsfFiles.CarsDataFile.FullName, JsonSerializer.Serialize(carsDataJson));
    }

    public static void WritePersonalCars(params PersonalCar[] cars)
    {
        var ini = new StringBuilder();
        ini.AppendLine("; test personal data");

        foreach (PersonalCar car in cars)
        {
            ini.AppendLine($"[car{car.Id}]");
            ini.AppendLine($"name=Car {car.Id}");
            ini.AppendLine($"steeringrotation={car.SteeringRotation}");
            ini.AppendLine($"forcefeedbacksensitivitygravel={car.Gravel}");
            ini.AppendLine($"forcefeedbacksensitivitytarmac={car.Tarmac}");
            ini.AppendLine($"forcefeedbacksensitivitysnow={car.Snow}");
            ini.AppendLine();
        }

        File.WriteAllText(RsfFiles.PersonalRsfIniFile.FullName, ini.ToString());
    }

    public static string ReadPersonalIniText()
        => File.ReadAllText(RsfFiles.PersonalRsfIniFile.FullName);

    /// <summary>Reads the personal FFB sensitivities through the model's public API.</summary>
    public static IReadOnlyDictionary<int, PersonalCarFfbSens> ReadPersonalFfbSens()
    {
        var personalData = new PersonalData();
        personalData.ReadFile();

        return personalData.GetCars().ToDictionary(car => car.CarId, car => car.FfbSens);
    }

    public static void WriteSettings(RootSettings settings)
        => File.WriteAllText(RootSettings.SettingsFile.FullName, JsonSerializer.Serialize(settings));

    public static PersonalCarFfbSens FfbSens(int? gravel, int? tarmac, int? snow)
        => new() { Gravel = gravel, Tarmac = tarmac, Snow = snow };
}
