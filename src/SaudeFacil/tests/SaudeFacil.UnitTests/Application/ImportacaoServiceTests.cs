using ClosedXML.Excel;
using System.IO.Compression;
using Microsoft.AspNetCore.Http;
using Moq;
using SaudeFacil.Application.Services;
using SaudeFacil.Domain.Entities;
using SaudeFacil.Domain.Interfaces;

namespace SaudeFacil.UnitTests.Application;

public class ImportacaoServiceTests
{
    [Fact]
    public async Task RejeitaArquivoVazio()
    {
        var (service, repo) = CriarServico();
        using var stream = new MemoryStream();

        var previa = await service.PrevisualizarAsync(new FormFile(stream, 0, 0, "arquivo", "estoque.xlsx"));

        Assert.Empty(previa.Produtos);
        Assert.Contains(previa.Erros, e => e.Contains("vazio"));
        repo.Verify(r => r.ImportarProdutosAsync(It.IsAny<Guid>(), It.IsAny<IReadOnlyList<ProdutoImportacao>>()), Times.Never);
    }

    [Fact]
    public async Task RejeitaConteudoCompactadoQueExcedeLimiteDescompactado()
    {
        var (service, _) = CriarServico();
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        using (var entry = zip.CreateEntry("conteudo", CompressionLevel.Optimal).Open())
        {
            var bloco = new byte[64 * 1024];
            for (var i = 0; i < 801; i++) entry.Write(bloco);
        }
        stream.Position = 0;
        var arquivo = new FormFile(stream, 0, stream.Length, "arquivo", "estoque.xlsx");

        var previa = await service.PrevisualizarAsync(arquivo);

        Assert.Empty(previa.Produtos);
        Assert.Contains(previa.Erros, e => e.Contains("50 MB"));
    }

    [Fact]
    public async Task RejeitaArquivoComMuitosItensCompactados()
    {
        var (service, _) = CriarServico();
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            for (var i = 0; i < 10001; i++) zip.CreateEntry($"item{i}");
        }
        stream.Position = 0;
        var arquivo = new FormFile(stream, 0, stream.Length, "arquivo", "estoque.xlsx");

        var previa = await service.PrevisualizarAsync(arquivo);

        Assert.Empty(previa.Produtos);
        Assert.Contains(previa.Erros, e => e.Contains("muitos itens"));
    }

    [Fact]
    public async Task RejeitaArquivoAcimaDeCincoMegabytes()
    {
        var (service, repo) = CriarServico();
        using var stream = new MemoryStream(new byte[5 * 1024 * 1024 + 1]);
        var arquivo = new FormFile(stream, 0, stream.Length, "arquivo", "estoque.xlsx");

        var (total, erros) = await service.ImportarRemediosExcelAsync(Guid.NewGuid(), arquivo);

        Assert.Equal(0, total);
        Assert.Contains(erros, e => e.Contains("5 MB"));
        repo.Verify(r => r.ImportarProdutosAsync(It.IsAny<Guid>(), It.IsAny<IReadOnlyList<ProdutoImportacao>>()), Times.Never);
    }

    [Fact]
    public async Task RejeitaArquivoInvalidoEExtensaoIncorreta()
    {
        var (service, _) = CriarServico();
        using var stream = new MemoryStream(new byte[] { 1, 2, 3 });
        var invalido = new FormFile(stream, 0, stream.Length, "arquivo", "estoque.xlsx");
        var extensao = new FormFile(stream, 0, stream.Length, "arquivo", "estoque.txt");

        Assert.NotEmpty((await service.ImportarRemediosExcelAsync(Guid.NewGuid(), invalido)).erros);
        Assert.NotEmpty((await service.ImportarRemediosExcelAsync(Guid.NewGuid(), extensao)).erros);
    }

    [Theory]
    [InlineData(5000, 5000)]
    [InlineData(5001, 0)]
    public async Task AplicaLimiteDeLinhas(int linhas, int esperado)
    {
        var (service, repo) = CriarServico();
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Estoque");
        string[] cabecalho = { "Nome", "Categoria", "Descricao", "Preco", "Estoque", "ExigeReceita" };
        for (var c = 0; c < cabecalho.Length; c++) sheet.Cell(1, c + 1).Value = cabecalho[c];
        for (var i = 2; i < linhas + 2; i++)
        {
            sheet.Cell(i, 1).Value = "Produto";
            sheet.Cell(i, 2).Value = "Categoria";
            sheet.Cell(i, 3).Value = "Descricao";
            sheet.Cell(i, 4).Value = 10;
            sheet.Cell(i, 5).Value = 1;
            sheet.Cell(i, 6).Value = "false";
        }
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;
        var arquivo = new FormFile(stream, 0, stream.Length, "arquivo", "estoque.xlsx");

        var (total, erros) = await service.ImportarRemediosExcelAsync(Guid.NewGuid(), arquivo);

        Assert.Equal(esperado, total);
        if (linhas > 5000) Assert.Contains(erros, e => e.Contains("5.000"));
        else Assert.Empty(erros);
        repo.Verify(r => r.ImportarProdutosAsync(It.IsAny<Guid>(), It.IsAny<IReadOnlyList<ProdutoImportacao>>()),
            esperado > 0 ? Times.Once : Times.Never);
    }

    [Fact]
    public async Task RejeitaCabecalhoInvalidoSemImportar()
    {
        var (service, repo) = CriarServico();
        using var workbook = new XLWorkbook();
        workbook.AddWorksheet("Estoque").Cell(1, 1).Value = "Inválido";
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;

        var (total, erros) = await service.ImportarRemediosExcelAsync(Guid.NewGuid(),
            new FormFile(stream, 0, stream.Length, "arquivo", "estoque.xlsx"));

        Assert.Equal(0, total);
        Assert.Contains(erros, e => e.Contains("Cabeçalho"));
        repo.Verify(r => r.ImportarProdutosAsync(It.IsAny<Guid>(), It.IsAny<IReadOnlyList<ProdutoImportacao>>()), Times.Never);
    }

    [Fact]
    public async Task PreviaInterpretaPrecoEmTextoSemConfundirSeparadorDecimal()
    {
        var (service, _) = CriarServico();
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Estoque");
        string[] cabecalho = { "Nome", "Categoria", "Descricao", "Preco", "Estoque", "ExigeReceita" };
        for (var c = 0; c < cabecalho.Length; c++) sheet.Cell(1, c + 1).Value = cabecalho[c];
        for (var row = 2; row <= 4; row++)
        {
            sheet.Cell(row, 1).Value = "Produto";
            sheet.Cell(row, 2).Value = "Categoria";
            sheet.Cell(row, 4).Value = row == 2 ? "10.50" : row == 3 ? "10,50" : "1.000,50";
            sheet.Cell(row, 5).Value = 1;
            sheet.Cell(row, 6).Value = "false";
        }
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;
        var previa = await service.PrevisualizarAsync(new FormFile(stream, 0, stream.Length, "arquivo", "estoque.xlsx"));

        Assert.Equal(2, previa.Produtos.Count);
        Assert.All(previa.Produtos, p => Assert.Equal(10.50m, p.Preco));
        Assert.Contains(previa.Erros, e => e.Contains("Linha 4"));
    }

    [Fact]
    public async Task PreviaMostraLinhasValidasEInvalidasSemSalvar()
    {
        var (service, repo) = CriarServico();
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Estoque");
        string[] cabecalho = { "Nome", "Categoria", "Descricao", "Preco", "Estoque", "ExigeReceita" };
        for (var c = 0; c < cabecalho.Length; c++) sheet.Cell(1, c + 1).Value = cabecalho[c];
        sheet.Cell(2, 1).Value = "Produto válido";
        sheet.Cell(2, 2).Value = "Categoria";
        sheet.Cell(2, 4).Value = 10;
        sheet.Cell(2, 5).Value = 1;
        sheet.Cell(2, 6).Value = "false";
        sheet.Cell(3, 1).Value = "Produto inválido";
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;
        var arquivo = new FormFile(stream, 0, stream.Length, "arquivo", "estoque.xlsx");

        var previa = await service.PrevisualizarAsync(arquivo);

        Assert.Single(previa.Produtos);
        Assert.Contains(previa.Erros, e => e.Contains("Linha 3"));
        repo.Verify(r => r.ImportarProdutosAsync(It.IsAny<Guid>(), It.IsAny<IReadOnlyList<ProdutoImportacao>>()), Times.Never);
        var (total, erros) = await service.ImportarRemediosExcelAsync(Guid.NewGuid(), arquivo);
        Assert.Equal(1, total);
        Assert.Single(erros);
        repo.Verify(r => r.ImportarProdutosAsync(It.IsAny<Guid>(), It.Is<IReadOnlyList<ProdutoImportacao>>(p => p.Count == 1)), Times.Once);
    }

    private static (ImportacaoService Service, Mock<IRemedioRepository> Repo) CriarServico()
    {
        var repo = new Mock<IRemedioRepository>();
        repo.Setup(r => r.ImportarProdutosAsync(It.IsAny<Guid>(), It.IsAny<IReadOnlyList<ProdutoImportacao>>())).Returns(Task.CompletedTask);
        return (new ImportacaoService(repo.Object), repo);
    }
}
