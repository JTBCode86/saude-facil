using Moq;
using SaudeFacil.Application.DTOs;
using SaudeFacil.Application.Services;
using SaudeFacil.Domain.Entities;
using SaudeFacil.Domain.Exceptions;
using SaudeFacil.Domain.Interfaces;
using SaudeFacil.Domain.ValueObjects;

namespace SaudeFacil.UnitTests.Application;

public class PedidoServiceTests
{
    [Theory]
    [InlineData("itens")]
    [InlineData("entrega")]
    [InlineData("pagamento")]
    [InlineData("produto")]
    public async Task CriarPedido_RejeitaDadosInvalidosSemSalvar(string campo)
    {
        var (service, pedidos, cliente, remedio) = CriarServico();
        var dto = CriarDto(cliente.Id, remedio.Id, 1);
        switch (campo)
        {
            case "itens": dto.Itens.Clear(); break;
            case "entrega": dto.TipoEntrega = "Inválido"; break;
            case "pagamento": dto.FormaPagamento = "Inválido"; break;
            case "produto": dto.Itens[0].RemedioId = Guid.NewGuid(); break;
        }

        await Assert.ThrowsAsync<DomainException>(() => service.CriarPedidoAsync(dto));
        pedidos.Verify(r => r.AdicionarAsync(It.IsAny<Pedido>()), Times.Never);
        Assert.Equal(2, remedio.Estoque);
    }

    [Fact]
    public async Task CriarPedido_RejeitaClienteInexistente()
    {
        var (service, pedidos, _, remedio) = CriarServico();

        await Assert.ThrowsAsync<DomainException>(() =>
            service.CriarPedidoAsync(CriarDto(Guid.NewGuid(), remedio.Id, 1)));
        pedidos.Verify(r => r.AdicionarAsync(It.IsAny<Pedido>()), Times.Never);
    }

    [Fact]
    public async Task ConsultarPedido_VerificaProprietario()
    {
        var (service, pedidos, cliente, _) = CriarServico();
        var pedido = new Pedido(cliente.Id, "Retirada", "PIX");
        pedidos.Setup(r => r.ObterPorIdAsync(pedido.Id)).ReturnsAsync(pedido);

        Assert.Same(pedido, await service.ObterPorClienteAsync(pedido.Id, cliente.Id));
        Assert.Null(await service.ObterPorClienteAsync(pedido.Id, Guid.NewGuid()));
        Assert.Null(await service.ObterPorClienteAsync(Guid.NewGuid(), cliente.Id));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    public async Task CriarPedido_RejeitaQuantidadeInvalidaOuSemEstoque(int quantidade)
    {
        var (service, pedidos, cliente, remedio) = CriarServico();
        var dto = CriarDto(cliente.Id, remedio.Id, quantidade);

        await Assert.ThrowsAsync<DomainException>(() => service.CriarPedidoAsync(dto));

        pedidos.Verify(r => r.AdicionarAsync(It.IsAny<Pedido>()), Times.Never);
    }

    [Fact]
    public async Task CriarPedido_UsaPrecoAtualEFreteDoServidor()
    {
        var (service, pedidos, cliente, remedio) = CriarServico();
        Pedido? salvo = null;
        pedidos.Setup(r => r.AdicionarAsync(It.IsAny<Pedido>()))
            .Callback<Pedido>(p => salvo = p)
            .Returns(Task.CompletedTask);
        var dto = CriarDto(cliente.Id, remedio.Id, 1);
        dto.Itens[0].PrecoUnitario = 0.01m;

        await service.CriarPedidoAsync(dto);

        Assert.NotNull(salvo);
        Assert.Equal(21m, salvo.ValorTotal);
        Assert.Equal(1, remedio.Estoque);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CriarPedido_ComReceitaExigeConfirmacaoDaSimulacao(bool confirmou)
    {
        var (service, pedidos, cliente, remedio) = CriarServico(exigeReceita: true);
        pedidos.Setup(r => r.AdicionarAsync(It.IsAny<Pedido>())).Returns(Task.CompletedTask);
        var dto = CriarDto(cliente.Id, remedio.Id, 1);
        dto.ConfirmouSimulacaoReceita = confirmou;

        if (confirmou)
            await service.CriarPedidoAsync(dto);
        else
            await Assert.ThrowsAsync<DomainException>(() => service.CriarPedidoAsync(dto));

        pedidos.Verify(r => r.AdicionarAsync(It.IsAny<Pedido>()), confirmou ? Times.Once : Times.Never);
    }

    private static (PedidoService Service, Mock<IPedidoRepository> Pedidos, Cliente Cliente, Remedio Remedio) CriarServico(bool exigeReceita = false)
    {
        var endereco = new Endereco("12345678", "Rua", "1", null, "Centro", "Cidade", "SP");
        var cliente = new Cliente("Cliente", "12345678900", "cliente@example.com", "hash", null, endereco);
        var remedio = new Remedio(Guid.NewGuid(), 1, "Produto", null, 20m, 2, null, exigeReceita);
        var pedidos = new Mock<IPedidoRepository>();
        var clientes = new Mock<IClienteRepository>();
        var remedios = new Mock<IRemedioRepository>();
        clientes.Setup(r => r.ObterPorIdAsync(cliente.Id)).ReturnsAsync(cliente);
        remedios.Setup(r => r.ObterPorIdAsync(remedio.Id)).ReturnsAsync(remedio);
        return (new PedidoService(pedidos.Object, remedios.Object, clientes.Object), pedidos, cliente, remedio);
    }

    private static PedidoCriacaoDto CriarDto(Guid clienteId, Guid remedioId, int quantidade) => new()
    {
        ClienteId = clienteId,
        TipoEntrega = "Delivery",
        FormaPagamento = "PIX",
        Itens = new List<ItemCarrinhoDto> { new() { RemedioId = remedioId, Quantidade = quantidade } }
    };
}
