using SaudeFacil.Application.DTOs;
using SaudeFacil.Domain.Entities;

namespace SaudeFacil.Application.Interfaces;

public interface IPedidoService
{
    Task<Guid> CriarPedidoAsync(PedidoCriacaoDto dto);
    Task<Pedido?> ObterPorClienteAsync(Guid pedidoId, Guid clienteId);
    Task<IEnumerable<Pedido>> ObterTodosPorClienteAsync(Guid clienteId);
    Task<IEnumerable<Pedido>> ObterTodosPorFarmaciaAsync(Guid farmaciaId);
    Task<bool> FinalizarFarmaciaAsync(Guid pedidoId, Guid farmaciaId, string status);
}