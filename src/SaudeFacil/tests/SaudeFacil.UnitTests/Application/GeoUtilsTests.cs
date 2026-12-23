using SaudeFacil.Application.Utils;

namespace SaudeFacil.UnitTests.Application;

public class GeoUtilsTests
{
    [Theory]
    [InlineData(0, 0, 0, 1, 111.195)]
    [InlineData(0, 179, 0, -179, 222.390)]
    [InlineData(0, 0, 0, 180, 20015.087)]
    public void CalculaDistanciasGeograficasEmQuilometros(
        double latitude1, double longitude1, double latitude2, double longitude2, double esperada)
    {
        var distancia = GeoUtils.CalcularDistanciaKm(latitude1, longitude1, latitude2, longitude2);
        var inversa = GeoUtils.CalcularDistanciaKm(latitude2, longitude2, latitude1, longitude1);

        Assert.InRange(distancia, esperada - 0.01, esperada + 0.01);
        Assert.Equal(distancia, inversa, 8);
    }

    [Fact]
    public void MesmoPontoTemDistanciaZero()
    {
        Assert.Equal(0, GeoUtils.CalcularDistanciaKm(-23.55, -46.63, -23.55, -46.63));
    }
}
