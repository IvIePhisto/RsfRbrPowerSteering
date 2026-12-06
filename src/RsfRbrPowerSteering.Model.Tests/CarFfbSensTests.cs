namespace RsfRbrPowerSteering.Model.Tests;

[TestClass]
public sealed class CarFfbSensTests
{
    [TestMethod]
    [DataRow(null, 3139, 1001, 0.8, null, 2511, 801, DisplayName = "Rounds down and up, keeps null gravel")]
    [DataRow(2715, null, null, 0.8, 2172, null, null, DisplayName = "Scales gravel, keeps null tarmac and snow")]
    [DataRow(1, 3, 2, 0.5, CarFfbSens.MinimumSensitivity, CarFfbSens.MinimumSensitivity, CarFfbSens.MinimumSensitivity, DisplayName = "Midpoints round away from zero then clamp to the minimum")]
    [DataRow(1, 0, -5, 0.4, CarFfbSens.MinimumSensitivity, CarFfbSens.MinimumSensitivity, CarFfbSens.MinimumSensitivity, DisplayName = "Values below the supported range clamp to the minimum")]
    [DataRow(21, 23, 10000, 0.5, 11, 12, CarFfbSens.MaximumSensitivity, DisplayName = "Midpoints round away and high values clamp to the maximum")]
    [DataRow(CarFfbSens.MinimumSensitivity, CarFfbSens.MaximumSensitivity, null, 1, CarFfbSens.MinimumSensitivity, CarFfbSens.MaximumSensitivity, null, DisplayName = "Inclusive bounds and null values are preserved")]
    [DataRow(int.MaxValue, int.MinValue, null, 10, CarFfbSens.MaximumSensitivity, CarFfbSens.MinimumSensitivity, null, DisplayName = "Scaled values beyond Int32 clamp before conversion")]
    public void Normalize_WithFactor_ReturnsScaledSensitivitiesClampedToSupportedRange(
        int? gravel,
        int? tarmac,
        int? snow,
        double factor,
        int? expectedGravel,
        int? expectedTarmac,
        int? expectedSnow)
    {
        // Arrange
        var ffbSens = new CarFfbSens { Gravel = gravel, Tarmac = tarmac, Snow = snow };

        // Act
        CarFfbSens normalized = ffbSens.Normalize((decimal)factor);

        // Assert
        Assert.AreEqual(expectedGravel, normalized.Gravel);
        Assert.AreEqual(expectedTarmac, normalized.Tarmac);
        Assert.AreEqual(expectedSnow, normalized.Snow);
    }
}
