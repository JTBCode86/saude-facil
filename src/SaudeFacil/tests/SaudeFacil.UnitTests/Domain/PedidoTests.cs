using SaudeFacil.Domain.Entities;
using SaudeFacil.Domain.Exceptions;
using Xunit;

namespace SaudeFacil.UnitTests.Domain;

public class PedidoTests
{
    [Fact]
    public void PedidoFinalizadoNaoAceitaNovosItens()
    {
        var pedido = new Pedido(Guid.NewGuid(), "Retirada", "PIX");
        var produto = new Remedio(Guid.NewGuid(), 1, "Produto", null, 10, 4, null, false);
        pedido.AdicionarItem(produto, 1);
        pedido.FinalizarFarmacia(produto.FarmaciaId, "Concluido");

        Assert.Throws<DomainException>(() => pedido.AdicionarItem(produto, 1));
        Assert.Equal(3, produto.Estoque);
        Assert.Single(pedido.Itens);
    }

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

    [Fact]
    public void FarmaciasFinalizamIndependentementeEDevolvemApenasSeusItens()
    {
        var pedido = new Pedido(Guid.NewGuid(), "Retirada", "PIX");
        var primeiro = new Remedio(Guid.NewGuid(), 1, "Produto A", null, 10, 10, null, false);
        var segundo = new Remedio(Guid.NewGuid(), 1, "Produto B", null, 15, 10, null, false);
        pedido.AdicionarItem(primeiro, 2);
        pedido.AdicionarItem(primeiro, 1);
        pedido.AdicionarItem(segundo, 4);

        pedido.FinalizarFarmacia(primeiro.FarmaciaId, "Cancelado");
        Assert.Equal("Pendente", pedido.Status);
        Assert.Equal(10, primeiro.Estoque);
        Assert.Equal(6, segundo.Estoque);
        Assert.Throws<DomainException>(() => pedido.FinalizarFarmacia(primeiro.FarmaciaId, "Cancelado"));
        Assert.Equal(10, primeiro.Estoque);

        pedido.FinalizarFarmacia(segundo.FarmaciaId, "Concluido");
        Assert.Equal("Parcialmente concluído", pedido.Status);
        Assert.Equal(6, segundo.Estoque);
        Assert.Throws<DomainException>(() => pedido.FinalizarFarmacia(segundo.FarmaciaId, "Cancelado"));
    }

    [Theory]
    [InlineData("Concluido")]
    [InlineData("Cancelado")]
    public void StatusGeralRefleteResultadoUniforme(string status)
    {
        var pedido = new Pedido(Guid.NewGuid(), "Retirada", "PIX");
        var primeiro = new Remedio(Guid.NewGuid(), 1, "A", null, 10, 10, null, false);
        var segundo = new Remedio(Guid.NewGuid(), 1, "B", null, 10, 10, null, false);
        pedido.AdicionarItem(primeiro, 1);
        pedido.AdicionarItem(segundo, 1);
        Assert.Throws<DomainException>(() => pedido.FinalizarFarmacia(Guid.NewGuid(), status));
        Assert.Throws<DomainException>(() => pedido.FinalizarFarmacia(primeiro.FarmaciaId, "Invalido"));
        pedido.FinalizarFarmacia(primeiro.FarmaciaId, status);
        pedido.FinalizarFarmacia(segundo.FarmaciaId, status);
        Assert.Equal(status, pedido.Status);
    }

    [Fact]
    public void CancelamentoQueExcederiaLimiteNaoAlteraStatusNemEstoque()
    {
        var pedido = new Pedido(Guid.NewGuid(), "Retirada", "PIX");
        var produto = new Remedio(Guid.NewGuid(), 1, "A", null, 10, 2, null, false);
        pedido.AdicionarItem(produto, 2);
        produto.AdicionarEstoque(int.MaxValue);
        Assert.Throws<DomainException>(() => pedido.FinalizarFarmacia(produto.FarmaciaId, "Cancelado"));
        Assert.Equal("Pendente", pedido.Status);
        Assert.Equal("Pendente", Assert.Single(pedido.Farmacias).Status);
        Assert.Equal(int.MaxValue, produto.Estoque);
    }
}