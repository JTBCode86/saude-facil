using Moq;
using SaudeFacil.Application.DTOs;
using SaudeFacil.Application.Services;
using SaudeFacil.Domain.Entities;
using SaudeFacil.Domain.Exceptions;
using SaudeFacil.Domain.Interfaces;

namespace SaudeFacil.UnitTests.Application;

public class GestaoRemedioTests
{
    [Fact]
    public async Task AtualizacaoEInativacao_SalvamComEstoqueOriginalEImpedemNovaEdicao()
    {
        var produto = new Remedio(Guid.NewGuid(), 1, "Produto", null, 10, 4, null, false);
        var repo = new Mock<IRemedioRepository>();
        repo.Setup(r => r.ObterPorIdAsync(produto.Id)).ReturnsAsync(produto);
        var service = new RemedioService(repo.Object);
        var dto = new EditarProdutoDto
        {
            Id = produto.Id, Nome = " Alterado ", Descricao = " Descrição ", Preco = 20,
            Estoque = 3, EstoqueOriginal = 4, ExigeReceita = true
        };

        Assert.True(await service.AtualizarProdutoAsync(produto.FarmaciaId, dto));
        Assert.Equal("Alterado", produto.Nome);
        Assert.Equal("Descrição", produto.Descricao);
        Assert.Equal(20, produto.Preco);
        Assert.Equal(3, produto.Estoque);
        Assert.True(produto.ExigeReceita);
        repo.Verify(r => r.SalvarAlteracoesAsync(produto, 4), Times.Once);
        Assert.True(await service.DesativarProdutoAsync(produto.FarmaciaId, produto.Id));
        repo.Verify(r => r.SalvarAlteracoesAsync(produto, 3), Times.Once);
        Assert.False(await service.AtualizarProdutoAsync(produto.FarmaciaId, dto));
        Assert.False(await service.DesativarProdutoAsync(produto.FarmaciaId, produto.Id));
    }

    [Fact]
    public async Task Atualizacao_RejeitaPrecoComMaisDeDuasCasas()
    {
        var produto = new Remedio(Guid.NewGuid(), 1, "Produto", null, 10, 4, null, false);
        var repo = new Mock<IRemedioRepository>();
        repo.Setup(r => r.ObterPorIdAsync(produto.Id)).ReturnsAsync(produto);
        var dto = new EditarProdutoDto { Id = produto.Id, Nome = "Produto", Preco = 10.001m, Estoque = 4 };

        await Assert.ThrowsAsync<DomainException>(() =>
            new RemedioService(repo.Object).AtualizarProdutoAsync(produto.FarmaciaId, dto));
        repo.Verify(r => r.SalvarAlteracoesAsync(It.IsAny<Remedio>(), It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task Avaliacao_ValidaProdutoENotaAntesDeSalvar()
    {
        var produto = new Remedio(Guid.NewGuid(), 1, "Produto", null, 10, 4, null, false);
        var repo = new Mock<IRemedioRepository>();
        repo.Setup(r => r.ObterPorIdAsync(produto.Id)).ReturnsAsync(produto);
        Avaliacao? salva = null;
        repo.Setup(r => r.AdicionarAvaliacaoAsync(It.IsAny<Avaliacao>()))
            .Callback<Avaliacao>(a => salva = a).Returns(Task.CompletedTask);
        var service = new RemedioService(repo.Object);
        var clienteId = Guid.NewGuid();

        await Assert.ThrowsAsync<DomainException>(() =>
            service.AvaliarRemedioAsync(new AvaliacaoCriacaoDto { RemedioId = Guid.NewGuid() }));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            service.AvaliarRemedioAsync(new AvaliacaoCriacaoDto { RemedioId = produto.Id, Nota = 6 }));
        await service.AvaliarRemedioAsync(new AvaliacaoCriacaoDto
            { RemedioId = produto.Id, ClienteId = clienteId, Nota = 4, Comentario = "Comentário" });

        Assert.NotNull(salva);
        Assert.Equal(produto.Id, salva.RemedioId);
        Assert.Equal(clienteId, salva.ClienteId);
        Assert.Equal(4, salva.Nota);
        Assert.Equal("Comentário", salva.Comentario);
        repo.Verify(r => r.AdicionarAvaliacaoAsync(It.IsAny<Avaliacao>()), Times.Once);
    }

    [Fact]
    public async Task Busca_MapeiaProdutoERepassaFiltros()
    {
        var produto = new Remedio(Guid.NewGuid(), 1, "Produto", "Descrição", 10, 4, null, true);
        var repo = new Mock<IRemedioRepository>();
        repo.Setup(r => r.BuscarPorNomeOuCategoriaAsync("Produto", 1)).ReturnsAsync(new[] { produto });
        var service = new RemedioService(repo.Object);

        var resultado = Assert.Single(await service.BuscarRemediosAsync("Produto", 1));

        Assert.Equal(produto.Id, resultado.Id);
        Assert.Equal("Produto", resultado.Nome);
        Assert.Equal("Descrição", resultado.Descricao);
        Assert.Equal(10, resultado.Preco);
        Assert.Equal(4, resultado.Estoque);
        Assert.True(resultado.ExigeReceita);
        Assert.Null(resultado.MediaAvaliacoes);
        Assert.Null(await service.ObterPorIdAsync(Guid.NewGuid()));
    }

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
