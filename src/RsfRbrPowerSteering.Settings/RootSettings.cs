using System.Text.Json;

namespace RsfRbrPowerSteering.Settings;

public class RootSettings
{
    public static readonly FileInfo SettingsFile = new($"{nameof(RsfRbrPowerSteering)}.json");

    private static readonly JsonSerializerOptions LoadOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    private static readonly JsonSerializerOptions SaveOptions = new()
    {
        WriteIndented = true
    };

    public static async Task<RootSettings?> LoadAsync()
    {
        try
        {
            SettingsFile.Refresh();

            if (SettingsFile.Exists)
            {
                await using Stream stream = SettingsFile.OpenRead();

                return await JsonSerializer.DeserializeAsync<RootSettings>(stream, LoadOptions);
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

    private static string CreateTemporaryFilePath()
    => $"{SettingsFile.FullName}.{Guid.NewGuid():N}.tmp";

    private static void MoveFile(string temporaryFilePath)
        => File.Move(temporaryFilePath, SettingsFile.FullName, overwrite: true);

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

    private SettingsException HandleException(Exception e, string temporaryFilePath)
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

        return new SettingsException(
            string.Format(
                SettingsTexts.RootSettingsSaveErrorFormat,
                innerException.Message),
            innerException);
    }

    public async Task SaveAsync()
    {
        string temporaryFilePath = CreateTemporaryFilePath();

        try
        {
            await using (Stream stream = new FileStream(
                temporaryFilePath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None))
            {
                await JsonSerializer.SerializeAsync(stream, this, SaveOptions);
                await stream.FlushAsync();
            }

            MoveFile(temporaryFilePath);
        }
        catch (Exception e)
        {
            throw HandleException(e, temporaryFilePath);
        }
    }

    public void Save()
    {
        string temporaryFilePath = CreateTemporaryFilePath();

        try
        {
            using (Stream stream = new FileStream(
                temporaryFilePath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None))
            {
                JsonSerializer.Serialize(stream, this, SaveOptions);
                stream.Flush();
            }

            MoveFile(temporaryFilePath);
        }
        catch (Exception e)
        {
            throw HandleException(e, temporaryFilePath);
        }
    }
}
