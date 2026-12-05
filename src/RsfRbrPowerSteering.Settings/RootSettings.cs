using System.Text.Json;

namespace RsfRbrPowerSteering.Settings;

public class RootSettings
{
    public static readonly FileInfo SettingsFile = new FileInfo($"{nameof(RsfRbrPowerSteering)}.json");

    public static async Task<RootSettings?> LoadAsync()
    {
        try
        {
            SettingsFile.Refresh();

            if (SettingsFile.Exists)
            {
                await using Stream stream = SettingsFile.OpenRead();

                return await JsonSerializer.DeserializeAsync<RootSettings>(
                    stream,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true,
                        ReadCommentHandling = JsonCommentHandling.Skip,
                        AllowTrailingCommas = true
                    });
            }

            return null;
        }
        catch (Exception e)
        {
            throw new SettingsException(
                string.Format(
                    SettingsTexts.RootSettingsLoadErrorFormat,
                    e.Message),
                e);
        }
    }

    public bool IsDescriptionVisible { get; set; }
    public int? TargetCarId { get; set; }
    public CarSettings? PrimaryCar { get; set; }
    public CarSettings? SecondaryCar { get; set; }
    public string PrimarySurface { get; set; } = string.Empty;
    public int? AdjustmentWeightRatio { get; set; }
    public int? AdjustmentFwd { get; set; }
    public int? AdjustmentRwd { get; set; }
    public int? AdjustmentAwd { get; set; }
    public int? AdjustmentGravel { get; set; }
    public int? AdjustmentTarmac { get; set; }
    public int? AdjustmentSnow { get; set; }

    public async Task SaveAsync()
    {
        string temporaryFilePath = $"{SettingsFile.FullName}.{Guid.NewGuid():N}.tmp";

        try
        {
            await using (Stream stream = new FileStream(
                temporaryFilePath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None))
            {
                await JsonSerializer.SerializeAsync(
                    stream,
                    this,
                    new JsonSerializerOptions
                    {
                        WriteIndented = true
                    });
                await stream.FlushAsync();
            }

            File.Move(temporaryFilePath, SettingsFile.FullName, overwrite: true);
        }
        catch (Exception e)
        {
            Exception innerException = e;
            try
            {
                File.Delete(temporaryFilePath);
            }
            catch (Exception cleanupException)
            {
                innerException = new AggregateException(e, cleanupException);
            }

            throw new SettingsException(
                string.Format(
                    SettingsTexts.RootSettingsSaveErrorFormat,
                    innerException.Message),
                innerException);
        }
    }
}
