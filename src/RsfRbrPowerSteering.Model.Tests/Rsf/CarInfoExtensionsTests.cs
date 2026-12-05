using RsfRbrPowerSteering.Model.Rsf;

namespace RsfRbrPowerSteering.Model.Tests.Rsf;

[TestClass]
public sealed class CarInfoExtensionsTests
{
    [TestMethod]
    public void ToPersonal_CarFfbSens_CopiesEverySurface()
    {
        // Arrange
        var ffbSens = new CarFfbSens { Gravel = 2715, Tarmac = 3139,         Snow = 1500 };

        // Act
        PersonalCarFfbSens personal = ffbSens.ToPersonal();

        // Assert
        Assert.AreEqual(2715, personal.Gravel);
        Assert.AreEqual(3139, personal.Tarmac);
                Assert.AreEqual(1500, personal.Snow);
    }
}
