using SaudeFacil.Application.DTOs;
using SaudeFacil.Application.Interfaces;
using SaudeFacil.Domain.Entities;
using SaudeFacil.Domain.Exceptions;
using SaudeFacil.Domain.Interfaces;

namespace SaudeFacil.Application.Services;

public class PedidoService : IPedidoService
{
    private readonly IPedidoRepository _pedidoRepository;
    private readonly IRemedioRepository _remedioRepository;
    private readonly IClienteRepository _clienteRepository;

    public PedidoService(
        IPedidoRepository pedidoRepository,
        IRemedioRepository remedioRepository,
        IClienteRepository clienteRepository)
    {
        _pedidoRepository = pedidoRepository;
        _remedioRepository = remedioRepository;
        _clienteRepository = clienteRepository;
    }

    public async Task<Guid> CriarPedidoAsync(PedidoCriacaoDto dto)
    {
        var cliente = await _clienteRepository.ObterPorIdAsync(dto.ClienteId);
        if (cliente == null)
            throw new DomainException("Cliente não encontrado.");

        if (dto.Itens == null || !dto.Itens.Any())
            throw new DomainException("O pedido precisa conter pelo menos um item.");

        if (dto.TipoEntrega != "Delivery" && dto.TipoEntrega != "Retirada")
            throw new DomainException("Tipo de entrega inválido.");
        if (dto.FormaPagamento != "PIX" && dto.FormaPagamento != "CartaoCredito" && dto.FormaPagamento != "Dinheiro")
            throw new DomainException("Forma de pagamento inválida.");

        var pedido = new Pedido(dto.ClienteId, dto.TipoEntrega, dto.FormaPagamento);

        foreach (var itemDto in dto.Itens)
        {
            var remedio = await _remedioRepository.ObterPorIdAsync(itemDto.RemedioId);
            if (remedio == null || !remedio.Ativo)
                throw new DomainException($"Remédio de ID '{itemDto.RemedioId}' não encontrado.");
            if (remedio.ExigeReceita && !dto.ConfirmouSimulacaoReceita)
                throw new DomainException("Confirme a simulação educativa para medicamentos que exigem receita.");
            if (itemDto.Quantidade <= 0)
                throw new DomainException("A quantidade deve ser maior que zero.");
            if (itemDto.Quantidade > remedio.Estoque)
                throw new DomainException($"Estoque insuficiente para {remedio.Nome}.");

            // Adiciona o item e reduz o estoque na entidade Remedio
            pedido.AdicionarItem(remedio, itemDto.Quantidade);

            // Atualiza a entidade Remedio com o novo estoque
            _remedioRepository.Atualizar(remedio);
        }

        await _pedidoRepository.AdicionarAsync(pedido);
        return pedido.Id;
    }

    public async Task<Pedido?> ObterPorClienteAsync(Guid pedidoId, Guid clienteId)
    {
        var pedido = await _pedidoRepository.ObterPorIdAsync(pedidoId);
        return pedido?.ClienteId == clienteId ? pedido : null;
    }

    public Task<IEnumerable<Pedido>> ObterTodosPorClienteAsync(Guid clienteId) =>
        _pedidoRepository.ObterPorClienteIdAsync(clienteId);

    public Task<IEnumerable<Pedido>> ObterTodosPorFarmaciaAsync(Guid farmaciaId) =>
        _pedidoRepository.ObterPorFarmaciaIdAsync(farmaciaId);

    public Task<bool> FinalizarFarmaciaAsync(Guid pedidoId, Guid farmaciaId, string status) =>
        _pedidoRepository.FinalizarFarmaciaAsync(pedidoId, farmaciaId, status);
}