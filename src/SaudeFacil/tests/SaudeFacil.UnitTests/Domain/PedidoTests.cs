using SaudeFacil.Domain.Entities;
using Xunit;

namespace SaudeFacil.UnitTests.Domain;

public class PedidoTests
{
    [Fact]
    public void AdicionarItem_DeveCalcularValorTotalEDeduzirEstoque()
    {
        // Arrange
        var clienteId = Guid.NewGuid();
        var pedido = new Pedido(clienteId, "Entrega", "PIX");
        var remedio = new Remedio(Guid.NewGuid(), 1, "Ibuprofeno", "600mg", 20.00m, 15, null, false);

        // Act
        pedido.AdicionarItem(remedio, 2);

        // Assert
        Assert.Single(pedido.Itens);
        Assert.Equal(40.00m, pedido.ValorTotal);
        Assert.Equal(13, remedio.Estoque);
    }

    [Fact]
    public void Delivery_CalculaFreteSobreSubtotalComArredondamento()
    {
        var pedido = new Pedido(Guid.NewGuid(), "Delivery", "PIX");
        var remedio = new Remedio(Guid.NewGuid(), 1, "Produto", null, 10.10m, 10, null, false);

        pedido.AdicionarItem(remedio, 1);
        Assert.Equal(10.61m, pedido.ValorTotal);
        pedido.AdicionarItem(remedio, 1);
        Assert.Equal(21.21m, pedido.ValorTotal);
    }

    [Fact]
    public void Retirada_NaoAdicionaFrete()
    {
        var pedido = new Pedido(Guid.NewGuid(), "Retirada", "PIX");
        var remedio = new Remedio(Guid.NewGuid(), 1, "Produto", null, 10.10m, 10, null, false);

        pedido.AdicionarItem(remedio, 2);

        Assert.Equal(20.20m, pedido.ValorTotal);
    }
}