using Microsoft.EntityFrameworkCore;
using SaudeFacil.Domain.Entities;
using SaudeFacil.Domain.Interfaces;
using SaudeFacil.Domain.Exceptions;
using SaudeFacil.Infrastructure.Data;

namespace SaudeFacil.Infrastructure.Repositories;

public class PedidoRepository : IPedidoRepository
{
    private readonly SaudeFacilDbContext _context;

    public PedidoRepository(SaudeFacilDbContext context)
    {
        _context = context;
    }

    public async Task<Pedido?> ObterPorIdAsync(Guid id) =>
        await _context.Pedidos
            .Include(p => p.Itens)
                .ThenInclude(i => i.Remedio)
            .FirstOrDefaultAsync(p => p.Id == id);

    public async Task<IEnumerable<Pedido>> ObterPorClienteIdAsync(Guid clienteId) =>
        await _context.Pedidos
            .Include(p => p.Itens)
                .ThenInclude(i => i.Remedio)
            .Include(p => p.Farmacias)
                .ThenInclude(f => f.Farmacia)
            .Where(p => p.ClienteId == clienteId)
            .OrderByDescending(p => p.DataPedido)
            .ToListAsync();

    public async Task<IEnumerable<Pedido>> ObterPorFarmaciaIdAsync(Guid farmaciaId) =>
        await _context.Pedidos.AsNoTracking()
            .Where(p => p.Farmacias.Any(f => f.FarmaciaId == farmaciaId))
            .Include(p => p.Itens.Where(i => i.Remedio.FarmaciaId == farmaciaId))
                .ThenInclude(i => i.Remedio)
            .Include(p => p.Farmacias.Where(f => f.FarmaciaId == farmaciaId))
            .OrderByDescending(p => p.DataPedido)
            .ToListAsync();

    public async Task<bool> FinalizarFarmaciaAsync(Guid pedidoId, Guid farmaciaId, string status)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();
        await _context.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM Pedidos WITH (UPDLOCK, HOLDLOCK) WHERE Id = {pedidoId}");
        var pedido = await _context.Pedidos
            .Include(p => p.Farmacias)
            .Include(p => p.Itens).ThenInclude(i => i.Remedio)
            .SingleOrDefaultAsync(p => p.Id == pedidoId && p.Farmacias.Any(f => f.FarmaciaId == farmaciaId));
        if (pedido == null) return false;

        pedido.FinalizarFarmacia(farmaciaId, status);
        try
        {
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new DomainException("O estoque foi alterado. Atualize a página e tente novamente.", ex);
        }
        return true;
    }

    public async Task AdicionarAsync(Pedido pedido)
    {
        await _context.Pedidos.AddAsync(pedido);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new DomainException("Um produto do pedido foi alterado. Atualize o carrinho e tente novamente.", ex);
        }
    }

    public void Atualizar(Pedido pedido) =>
        _context.Pedidos.Update(pedido);
}