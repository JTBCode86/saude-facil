using Moq;
using SaudeFacil.Application.DTOs;
using SaudeFacil.Application.Services;
using SaudeFacil.Domain.Entities;
using SaudeFacil.Domain.Interfaces;

namespace SaudeFacil.UnitTests.Application;

public class GestaoRemedioTests
{
    [Fact]
    public async Task ProdutosDeOutraFarmaciaNaoPodemSerAlteradosOuDesativados()
    {
        var produto = new Remedio(Guid.NewGuid(), 1, "Produto", null, 10, 4, null, false);
        var repo = new Mock<IRemedioRepository>();
        repo.Setup(r => r.ObterPorIdAsync(produto.Id)).ReturnsAsync(produto);
        var service = new RemedioService(repo.Object);
        var outraFarmacia = Guid.NewGuid();

        Assert.False(await service.AtualizarProdutoAsync(outraFarmacia,
            new EditarProdutoDto { Id = produto.Id, Nome = "Alterado", Preco = 20, Estoque = 1 }));
        Assert.False(await service.DesativarProdutoAsync(outraFarmacia, produto.Id));
        Assert.Equal("Produto", produto.Nome);
        Assert.True(produto.Ativo);
        repo.Verify(r => r.SalvarAlteracoesAsync(It.IsAny<Remedio>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task ProdutoSemAvaliacoesNaoRecebeNotaFicticia()
    {
        var produto = new Remedio(Guid.NewGuid(), 1, "Produto", null, 10, 4, null, false);
        var repo = new Mock<IRemedioRepository>();
        repo.Setup(r => r.ObterPorIdAsync(produto.Id)).ReturnsAsync(produto);

        var resultado = await new RemedioService(repo.Object).ObterPorIdAsync(produto.Id);

        Assert.NotNull(resultado);
        Assert.Null(resultado.MediaAvaliacoes);
    }
}
