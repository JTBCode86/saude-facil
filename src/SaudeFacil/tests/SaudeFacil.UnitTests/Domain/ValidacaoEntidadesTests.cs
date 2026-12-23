using SaudeFacil.Domain.Entities;
using SaudeFacil.Domain.Exceptions;
using SaudeFacil.Domain.ValueObjects;

namespace SaudeFacil.UnitTests.Domain;

public class ValidacaoEntidadesTests
{
    [Theory]
    [InlineData("cep")]
    [InlineData("logradouro")]
    [InlineData("numero")]
    [InlineData("bairro")]
    [InlineData("cidade")]
    [InlineData("estado-vazio")]
    [InlineData("estado-curto")]
    public void Endereco_RejeitaCamposObrigatoriosInvalidos(string campo)
    {
        Assert.Throws<ArgumentException>(() => new Endereco(
            campo == "cep" ? "" : "12345678",
            campo == "logradouro" ? "" : "Rua",
            campo == "numero" ? "" : "1",
            null,
            campo == "bairro" ? "" : "Centro",
            campo == "cidade" ? "" : "Cidade",
            campo == "estado-vazio" ? "" : campo == "estado-curto" ? "S" : "SP"));
    }

    [Theory]
    [InlineData("nome")]
    [InlineData("cpf")]
    [InlineData("email-vazio")]
    [InlineData("email-invalido")]
    [InlineData("senha")]
    [InlineData("endereco")]
    public void Cliente_RejeitaCadastroInvalido(string campo)
    {
        Assert.ThrowsAny<ArgumentException>(() => new Cliente(
            campo == "nome" ? "" : "Cliente",
            campo == "cpf" ? "" : "12345678900",
            campo == "email-vazio" ? "" : campo == "email-invalido" ? "invalido" : "c@example.com",
            campo == "senha" ? "" : "hash",
            null,
            campo == "endereco" ? null! : CriarEndereco()));
    }

    [Fact]
    public void Cliente_AtualizaEnderecoERejeitaValoresVazios()
    {
        var cliente = new Cliente("Cliente", "12345678900", "c@example.com", "hash", null, CriarEndereco());
        var novoEndereco = new Endereco("87654321", "Outra rua", "2", null, "Bairro", "Cidade", "SP");

        cliente.AtualizarEndereco(novoEndereco);

        Assert.Same(novoEndereco, cliente.Endereco);
        Assert.Throws<ArgumentNullException>(() => cliente.AtualizarEndereco(null!));
        Assert.Throws<ArgumentException>(() => cliente.AtualizarSenhaHash(""));
        Assert.Equal("hash", cliente.SenhaHash);
    }

    [Theory]
    [InlineData("nome")]
    [InlineData("cnpj-vazio")]
    [InlineData("cnpj-curto")]
    [InlineData("email-vazio")]
    [InlineData("email-invalido")]
    [InlineData("endereco")]
    public void Farmacia_RejeitaCadastroInvalido(string campo)
    {
        Assert.ThrowsAny<ArgumentException>(() => new Farmacia(
            campo == "nome" ? "" : "Farmácia",
            campo == "cnpj-vazio" ? "" : campo == "cnpj-curto" ? "123" : "12345678000199",
            campo == "email-vazio" ? "" : campo == "email-invalido" ? "invalido" : "f@example.com",
            "hash", null, campo == "endereco" ? null! : CriarEndereco()));
    }

    [Fact]
    public void Remedio_ValidaCriacaoEdicaoELimitesDeEstoque()
    {
        var farmacia = Guid.NewGuid();
        Assert.Throws<ArgumentException>(() => new Remedio(Guid.Empty, 1, "Produto", null, 10, 1, null, false));
        Assert.Throws<ArgumentException>(() => new Remedio(farmacia, 0, "Produto", null, 10, 1, null, false));
        Assert.Throws<ArgumentException>(() => new Remedio(farmacia, 1, "", null, 10, 1, null, false));
        Assert.Throws<ArgumentException>(() => new Remedio(farmacia, 1, "Produto", null, 10, -1, null, false));
        var produto = new Remedio(farmacia, 1, "Produto", null, 10, 1, null, false);
        Assert.Throws<ArgumentException>(() => produto.DeduzirEstoque(0));
        Assert.Throws<ArgumentException>(() => produto.AdicionarEstoque(0));
        Assert.Throws<DomainException>(() => produto.AdicionarEstoque(int.MaxValue));
        Assert.Throws<ArgumentException>(() => produto.AtualizarDados("", null, 10, 1, false));
        Assert.Throws<ArgumentException>(() => produto.AtualizarDados(new string('a', 101), null, 10, 1, false));
        Assert.Throws<ArgumentException>(() => produto.AtualizarDados("Produto", null, 0, 1, false));
        Assert.Throws<ArgumentException>(() => produto.AtualizarDados("Produto", null, 100000000m, 1, false));
        Assert.Throws<ArgumentException>(() => produto.AtualizarDados("Produto", null, 10.001m, 1, false));
        Assert.Throws<ArgumentException>(() => produto.AtualizarDados("Produto", null, 10, -1, false));
        Assert.Equal(1, produto.Estoque);
        Assert.Equal("Produto", produto.Nome);
    }

    [Fact]
    public void PedidoEItem_RejeitamDadosInvalidos()
    {
        var cliente = Guid.NewGuid();
        Assert.Throws<ArgumentException>(() => new Pedido(Guid.Empty, "Retirada", "PIX"));
        Assert.Throws<ArgumentException>(() => new Pedido(cliente, "", "PIX"));
        Assert.Throws<ArgumentException>(() => new Pedido(cliente, "Retirada", ""));
        var pedido = new Pedido(cliente, "Retirada", "PIX");
        Assert.Throws<ArgumentNullException>(() => pedido.AdicionarItem(null!, 1));
        Assert.Throws<ArgumentException>(() => new ItemPedido(Guid.NewGuid(), "Produto", 0, 10));
        Assert.Throws<ArgumentException>(() => new ItemPedido(Guid.NewGuid(), "Produto", 1, 0));
        Assert.Throws<ArgumentException>(() => new ItemPedido(Guid.NewGuid(), "", 1, 10));
        Assert.Throws<ArgumentException>(() => new Categoria("", null));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Avaliacao(Guid.NewGuid(), cliente, 0, null));
        Assert.Empty(pedido.Itens);
    }

    private static Endereco CriarEndereco() =>
        new("12345678", "Rua", "1", null, "Centro", "Cidade", "SP");
}
