using Microsoft.EntityFrameworkCore;
using SaudeFacil.Domain.Entities;
using SaudeFacil.Domain.Interfaces;
using SaudeFacil.Infrastructure.Data;

namespace SaudeFacil.Infrastructure.Repositories;

public class RemedioRepository : IRemedioRepository
{
    private readonly SaudeFacilDbContext _context;

    public RemedioRepository(SaudeFacilDbContext context)
    {
        _context = context;
    }

    public async Task<Remedio?> ObterPorIdAsync(Guid id) =>
        await _context.Remedios
            .Include(r => r.Categoria)
            .Include(r => r.Farmacia)
                .ThenInclude(f => f.Endereco)
            .Include(r => r.Avaliacoes)
            .FirstOrDefaultAsync(r => r.Id == id);

    public async Task<IEnumerable<Remedio>> ObterTodosAsync() =>
        await _context.Remedios
            .Include(r => r.Avaliacoes)
            .Where(r => r.Ativo)
            .ToListAsync();

    public async Task<IEnumerable<Remedio>> BuscarPorNomeOuCategoriaAsync(string? termo, int? categoriaId)
    {
        var query = _context.Remedios
            .Include(r => r.Categoria)
            .Include(r => r.Farmacia)
                .ThenInclude(f => f.Endereco)
            .Include(r => r.Avaliacoes)
            .Where(r => r.Ativo)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(termo))
            query = query.Where(r => r.Nome.Contains(termo) || r.Descricao.Contains(termo));

        if (categoriaId.HasValue && categoriaId > 0)
            query = query.Where(r => r.CategoriaId == categoriaId.Value);

        return await query.ToListAsync();
    }

    public async Task<IEnumerable<Remedio>> ObterPorFarmaciaIdAsync(Guid farmaciaId) =>
        await _context.Remedios
            .Include(r => r.Avaliacoes)
            .Where(r => r.FarmaciaId == farmaciaId)
            .OrderBy(r => r.Nome)
            .ToListAsync();

    public async Task AdicionarAsync(Remedio remedio) => await _context.Remedios.AddAsync(remedio);

    public void Atualizar(Remedio remedio) => _context.Entry(remedio).Property(r => r.Estoque).IsModified = true;

    public async Task SalvarAlteracoesAsync(Remedio remedio, int estoqueOriginal)
    {
        _context.Entry(remedio).Property(r => r.Estoque).OriginalValue = estoqueOriginal;
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new SaudeFacil.Domain.Exceptions.DomainException("O produto foi alterado. Atualize a página e tente novamente.", ex);
        }
    }

    public async Task AdicionarAvaliacaoAsync(Avaliacao avaliacao)
    {
        await _context.Avaliacoes.AddAsync(avaliacao);
        await _context.SaveChangesAsync();
    }

    public async Task AdicionarEmLoteAsync(IEnumerable<Remedio> remedios)
    {
        await _context.Remedios.AddRangeAsync(remedios);
        await _context.SaveChangesAsync();
    }

    public async Task ImportarProdutosAsync(Guid farmaciaId, IReadOnlyList<ProdutoImportacao> produtos)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();
        var categorias = await _context.Categorias.ToListAsync();
        foreach (var nome in produtos.Select(p => p.Categoria).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!categorias.Any(c => c.Nome.Equals(nome, StringComparison.OrdinalIgnoreCase)))
            {
                var categoria = new Categoria(nome, "Categoria gerada via importação");
                categorias.Add(categoria);
                _context.Categorias.Add(categoria);
            }
        }
        await _context.SaveChangesAsync();

        var remedios = produtos.Select(p => new Remedio(farmaciaId,
            categorias.First(c => c.Nome.Equals(p.Categoria, StringComparison.OrdinalIgnoreCase)).Id,
            p.Nome, p.Descricao, p.Preco, p.Estoque, null, p.ExigeReceita));
        await _context.Remedios.AddRangeAsync(remedios);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}