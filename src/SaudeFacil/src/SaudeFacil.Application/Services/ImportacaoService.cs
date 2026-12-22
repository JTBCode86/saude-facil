using System.IO.Compression;
using System.Globalization;
using System.Xml;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.Packaging;
using Microsoft.AspNetCore.Http;
using SaudeFacil.Application.Interfaces;
using SaudeFacil.Application.DTOs;
using SaudeFacil.Domain.Entities;
using SaudeFacil.Domain.Interfaces;

namespace SaudeFacil.Application.Services;

public class ImportacaoService : IImportacaoService
{
    private const long TamanhoMaximo = 5 * 1024 * 1024;
    private const long TamanhoDescompactadoMaximo = 50 * 1024 * 1024;
    private const int MaximoLinhas = 5000;
    private static readonly string[] Cabecalho = { "Nome", "Categoria", "Descricao", "Preco", "Estoque", "ExigeReceita" };
    private readonly IRemedioRepository _remedioRepository;
    public ImportacaoService(IRemedioRepository remedioRepository)
    {
        _remedioRepository = remedioRepository;
    }

    public async Task<(int totalProcessados, List<string> erros)> ImportarRemediosExcelAsync(Guid farmaciaId, IFormFile arquivo)
    {
        var previa = await PrevisualizarAsync(arquivo);
        if (previa.Produtos.Count > 0)
            await _remedioRepository.ImportarProdutosAsync(farmaciaId, previa.Produtos);
        return (previa.Produtos.Count, previa.Erros);
    }

    public Task<PreviaImportacaoDto> PrevisualizarAsync(IFormFile arquivo)
    {
        return Task.FromResult(LerPlanilha(arquivo));
    }

    private static PreviaImportacaoDto LerPlanilha(IFormFile arquivo)
    {
        if (arquivo == null || arquivo.Length == 0)
            return new() { Erros = new() { "O arquivo enviado está vazio." } };
        if (arquivo.Length > TamanhoMaximo)
            return new() { Erros = new() { "O arquivo deve ter no máximo 5 MB." } };
        if (!string.Equals(Path.GetExtension(arquivo.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
            return new() { Erros = new() { "Envie um arquivo .xlsx." } };

        using var stream = arquivo.OpenReadStream();
        XLWorkbook workbook;
        try
        {
            using (var zip = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true))
            {
                if (zip.Entries.Count > 10000)
                    return new() { Erros = new() { "O arquivo contém muitos itens compactados." } };
                long total = 0;
                foreach (var entry in zip.Entries)
                {
                    if (entry.Length > TamanhoDescompactadoMaximo - total)
                        return new() { Erros = new() { "O conteúdo descompactado excede 50 MB." } };
                    total += entry.Length;
                }
            }
            stream.Position = 0;
            workbook = new XLWorkbook(stream);
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or OpenXmlPackageException or XmlException or FormatException or ArgumentException)
        {
            return new() { Erros = new() { "Não foi possível ler o arquivo. Verifique se é uma planilha .xlsx válida." } };
        }

        using (workbook)
        {
            if (!workbook.Worksheets.Any())
                return new() { Erros = new() { "A planilha não contém uma folha de trabalho." } };

            var worksheet = workbook.Worksheet(1);
            for (var i = 0; i < Cabecalho.Length; i++)
            {
                if (!string.Equals(worksheet.Cell(1, i + 1).GetString().Trim(), Cabecalho[i], StringComparison.OrdinalIgnoreCase))
                    return new() { Erros = new() { "Cabeçalho inválido. Use: Nome, Categoria, Descricao, Preco, Estoque, ExigeReceita." } };
            }

            var rows = worksheet.RowsUsed().Where(row => row.RowNumber() > 1).Take(MaximoLinhas + 1).ToList();
            if (rows.Count > MaximoLinhas)
                return new() { Erros = new() { "A planilha deve ter no máximo 5.000 linhas de produtos." } };

            return LerLinhas(rows);
        }
    }

    private static PreviaImportacaoDto LerLinhas(List<IXLRow> rows)
    {
        var resultado = new PreviaImportacaoDto();
        foreach (var row in rows)
        {
            string nome;
            string categoriaNome;
            string descricao;
            decimal preco;
            int estoque;
            string receita;
            try
            {
                nome = row.Cell(1).GetValue<string>().Trim();
                categoriaNome = row.Cell(2).GetValue<string>().Trim();
                descricao = row.Cell(3).GetValue<string>().Trim();
                var precoCell = row.Cell(4);
                if (precoCell.DataType == XLDataType.Text)
                {
                    var textoPreco = precoCell.GetString().Trim().Replace(',', '.');
                    if (!decimal.TryParse(textoPreco, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                        CultureInfo.InvariantCulture, out preco))
                        throw new FormatException();
                }
                else
                {
                    preco = precoCell.GetValue<decimal>();
                }
                estoque = row.Cell(5).GetValue<int>();
                receita = row.Cell(6).GetValue<string>().Trim().ToUpperInvariant();
            }
            catch (Exception ex) when (ex is InvalidCastException or FormatException or ArgumentException or OverflowException)
            {
                resultado.Erros.Add($"Linha {row.RowNumber()}: dados inválidos.");
                continue;
            }

            if (string.IsNullOrWhiteSpace(nome) || nome.Length > 100 ||
                string.IsNullOrWhiteSpace(categoriaNome) || categoriaNome.Length > 100 ||
                preco <= 0 || preco > 99999999.99m || preco != decimal.Round(preco, 2) || estoque < 0 ||
                receita is not ("SIM" or "NÃO" or "NAO" or "TRUE" or "FALSE" or "1" or "0"))
            {
                resultado.Erros.Add($"Linha {row.RowNumber()}: verifique nome, categoria, preço, estoque e ExigeReceita.");
                continue;
            }

            resultado.Produtos.Add(new ProdutoImportacao(row.RowNumber(), nome, categoriaNome, descricao,
                preco, estoque, receita is "SIM" or "TRUE" or "1"));
        }

        return resultado;
    }
}
