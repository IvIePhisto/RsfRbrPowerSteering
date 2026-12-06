using RsfRbrPowerSteering.Model.Calculation;

namespace RsfRbrPowerSteering.Model.Tests.Calculation;

[TestClass]
public sealed class DrivetrainFactorsTests
{
    [TestMethod]
    public void Indexer_DefinedDrivetrain_ReturnsFactorOfThatDrivetrain()
    {
        // Arrange
        var factors = new DrivetrainFactors(fwd: 0.9M, rwd: 1.1M, awd: 1.25M);

        // Act
        decimal[] indexed = [factors[Drivetrain.Fwd], factors[Drivetrain.Rwd], factors[Drivetrain.Awd]];

        // Assert
        decimal[] expected = [0.9M, 1.1M, 1.25M];
        Assert.AreSequenceEqual(expected, indexed);
        Assert.AreEqual(0.9M, factors.Fwd);
        Assert.AreEqual(1.1M, factors.Rwd);
        Assert.AreEqual(1.25M, factors.Awd);
    }

    [TestMethod]
    public void Indexer_UndefinedDrivetrain_ThrowsInvalidOperationException()
    {
        // Arrange
        var factors = new DrivetrainFactors(1M, 1M, 1M);
        var undefinedDrivetrain = (Drivetrain)42;

        // Act & Assert
        InvalidOperationException exception = Assert.ThrowsExactly<InvalidOperationException>(() => factors[undefinedDrivetrain]);
        Assert.Contains(typeof(Drivetrain).ToString(), exception.Message, "The message names the enum type.");
        Assert.Contains(undefinedDrivetrain.ToString(), exception.Message, "The message names the undefined value.");
    }
}
