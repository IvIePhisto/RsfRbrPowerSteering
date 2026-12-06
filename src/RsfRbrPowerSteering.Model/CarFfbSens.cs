namespace RsfRbrPowerSteering.Model;

public struct CarFfbSens
{
    public const int MinimumSensitivity = 10;
    public const int MaximumSensitivity = 5000;

    public int? Gravel { get; set; }
    public int? Tarmac { get; set; }
    public int? Snow { get; set; }

    internal static int? ScaleAndRoundFfbSens(decimal? sensitivity, decimal factor)
    {
        if (sensitivity.HasValue)
        {
            decimal result = Math.Round(
                sensitivity.Value * factor,
                MidpointRounding.AwayFromZero);
            return Convert.ToInt32(Math.Clamp(result, MinimumSensitivity, MaximumSensitivity));
        }
        else
        {
            return null;
        }
    }

    public CarFfbSens Normalize(decimal factor)
        => new CarFfbSens
        {
            Gravel = ScaleAndRoundFfbSens(Gravel, factor),
            Tarmac = ScaleAndRoundFfbSens(Tarmac, factor),
            Snow = ScaleAndRoundFfbSens(Snow, factor)
        };
}
