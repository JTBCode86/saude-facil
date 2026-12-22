using SaudeFacil.Application.DTOs;
using SaudeFacil.Application.Interfaces;
using SaudeFacil.Domain.Entities;
using SaudeFacil.Domain.Exceptions;
using SaudeFacil.Domain.Interfaces;

namespace SaudeFacil.Application.Services;

public class RemedioService : IRemedioService
{
    private readonly IRemedioRepository _remedioRepository;

    public RemedioService(IRemedioRepository remedioRepository)
    {
        _remedioRepository = remedioRepository;
    }

    public async Task<IEnumerable<RemedioConsultaDto>> BuscarRemediosAsync(string? termo, int? categoriaId)
    {
        var remedios = await _remedioRepository.BuscarPorNomeOuCategoriaAsync(termo, categoriaId);

        return remedios.Select(r => new RemedioConsultaDto
        {
            Id = r.Id,
            Nome = r.Nome,
            Descricao = r.Descricao,
            Preco = r.Preco,
            Estoque = r.Estoque,
            ImagemUrl = r.ImagemUrl,
            ExigeReceita = r.ExigeReceita,
            NomeFarmacia = r.Farmacia?.NomeFantasia ?? string.Empty,
            BairroFarmacia = r.Farmacia?.Endereco?.Bairro ?? string.Empty,
            CategoriaNome = r.Categoria?.Nome ?? string.Empty,
            MediaAvaliacoes = CalcularMediaAvaliacao(r)
        });
    }

    public async Task<RemedioConsultaDto?> ObterPorIdAsync(Guid id)
    {
        var r = await _remedioRepository.ObterPorIdAsync(id);
        if (r == null) return null;

        return new RemedioConsultaDto
        {
            Id = r.Id,
            Nome = r.Nome,
            Descricao = r.Descricao,
            Preco = r.Preco,
            Estoque = r.Estoque,
            ImagemUrl = r.ImagemUrl,
            ExigeReceita = r.ExigeReceita,
            NomeFarmacia = r.Farmacia?.NomeFantasia ?? string.Empty,
            BairroFarmacia = r.Farmacia?.Endereco?.Bairro ?? string.Empty,
            CategoriaNome = r.Categoria?.Nome ?? string.Empty,
            MediaAvaliacoes = CalcularMediaAvaliacao(r)
        };
    }

    public async Task AvaliarRemedioAsync(AvaliacaoCriacaoDto dto)
    {
        var remedio = await _remedioRepository.ObterPorIdAsync(dto.RemedioId);
        if (remedio == null)
            throw new DomainException("Remédio não encontrado.");

        var avaliacao = new Avaliacao(dto.RemedioId, dto.ClienteId, dto.Nota, dto.Comentario);
        await _remedioRepository.AdicionarAvaliacaoAsync(avaliacao);
    }

    public async Task AdicionarEmLoteAsync(IEnumerable<Remedio> remedios)
    {
        await _remedioRepository.AdicionarEmLoteAsync(remedios);
    }

    public Task<IEnumerable<Remedio>> ObterProdutosDaFarmaciaAsync(Guid farmaciaId) =>
        _remedioRepository.ObterPorFarmaciaIdAsync(farmaciaId);

    public async Task<Remedio?> ObterProdutoDaFarmaciaAsync(Guid farmaciaId, Guid produtoId)
    {
        var produto = await _remedioRepository.ObterPorIdAsync(produtoId);
        return produto?.FarmaciaId == farmaciaId ? produto : null;
    }

    public async Task<bool> AtualizarProdutoAsync(Guid farmaciaId, EditarProdutoDto dto)
    {
        var produto = await ObterProdutoDaFarmaciaAsync(farmaciaId, dto.Id);
        if (produto == null || !produto.Ativo) return false;
        if (dto.Preco != decimal.Round(dto.Preco, 2))
            throw new DomainException("O preço deve ter no máximo duas casas decimais.");
        produto.AtualizarDados(dto.Nome, dto.Descricao, dto.Preco, dto.Estoque, dto.ExigeReceita);
        await _remedioRepository.SalvarAlteracoesAsync(produto, dto.EstoqueOriginal);
        return true;
    }

    public async Task<bool> DesativarProdutoAsync(Guid farmaciaId, Guid produtoId)
    {
        var produto = await ObterProdutoDaFarmaciaAsync(farmaciaId, produtoId);
        if (produto == null || !produto.Ativo) return false;
        var estoqueOriginal = produto.Estoque;
        produto.Desativar();
        await _remedioRepository.SalvarAlteracoesAsync(produto, estoqueOriginal);
        return true;
    }

    private static double? CalcularMediaAvaliacao(Remedio r)
    {
        if (r.Avaliacoes != null && r.Avaliacoes.Any())
        {
            return Math.Round(r.Avaliacoes.Average(a => a.Nota), 1);
        }

        return null;
    }
}