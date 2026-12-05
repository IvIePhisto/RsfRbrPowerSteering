namespace RsfRbrPowerSteering.Model.Tests;

[TestClass]
public sealed class CarFfbSensTests
{
    [TestMethod]
    [DataRow(null, 3139, 1001, 0.8, null, 2511, 801, DisplayName = "Rounds down and up, keeps null gravel")]
    [DataRow(2715, null, null, 0.8, 2172, null, null, DisplayName = "Scales gravel, keeps null tarmac and snow")]
    [DataRow(1, 3, 2, 0.5, 1, 2, 1, DisplayName = "Midpoint rounds to even, exact one is kept")]
    [DataRow(1, 0, -5, 0.4, 1, 1, 1, DisplayName = "Zero and negative results are raised to one")]
    public void Normalize_WithFactor_ReturnsScaledRoundedSensitivitiesOfAtLeastOne(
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
