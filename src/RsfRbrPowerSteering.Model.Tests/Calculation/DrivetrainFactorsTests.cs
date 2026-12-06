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
        CollectionAssert.AreEqual(new[] { 0.9M, 1.1M, 1.25M }, indexed);
        Assert.AreEqual(0.9M, factors.Fwd);
        Assert.AreEqual(1.1M, factors.Rwd);
        Assert.AreEqual(1.25M, factors.Awd);
    }

    [TestMethod]
    public void Indexer_UndefinedDrivetrain_ThrowsInvalidOperationException()
    {
        // Arrange
        var factors = new DrivetrainFactors(1M, 1M, 1M);

        // Act & Assert
        InvalidOperationException exception = Assert.ThrowsExactly<InvalidOperationException>(() => factors[(Drivetrain)42]);
        Assert.AreEqual($"Unexpected {typeof(Drivetrain)} value: 42", exception.Message);
    }
}
