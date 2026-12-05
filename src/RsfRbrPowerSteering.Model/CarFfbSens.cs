namespace RsfRbrPowerSteering.Model;

public struct CarFfbSens
{
    public const int MinimumSensitivity = 10;
    public const int MaximumSensitivity = 5000;

    public int? Gravel { get; set; }
    public int? Tarmac { get; set; }
    public int? Snow { get; set; }

    private static int? ScaleAndRoundFfbSens(int? sensitivity, decimal factor)
    {
        if (sensitivity.HasValue)
        {
            int result = Convert.ToInt32(Math.Round(
                sensitivity.Value * factor,
                MidpointRounding.AwayFromZero));
            return Math.Clamp(result, MinimumSensitivity, MaximumSensitivity);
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
