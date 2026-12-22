namespace SaudeFacil.Domain.Entities;

public class Pedido
{
    public Guid Id { get; private set; }
    public long Numero { get; private set; }
    public Guid ClienteId { get; private set; }
    public DateTime DataPedido { get; private set; }
    public decimal ValorTotal { get; private set; }
    public string TipoEntrega { get; private set; } // 'Entrega' ou 'Retirada'
    public string FormaPagamento { get; private set; }
    public string Status { get; private set; }

    private readonly List<ItemPedido> _itens = new();
    public IReadOnlyCollection<ItemPedido> Itens => _itens.AsReadOnly();
    private readonly List<PedidoFarmacia> _farmacias = new();
    public IReadOnlyCollection<PedidoFarmacia> Farmacias => _farmacias.AsReadOnly();

    private Pedido() { }

    public Pedido(Guid clienteId, string tipoEntrega, string formaPagamento)
    {
        if (clienteId == Guid.Empty) throw new ArgumentException("Cliente inválido.");
        if (string.IsNullOrWhiteSpace(tipoEntrega)) throw new ArgumentException("Tipo de entrega é obrigatório.");
        if (string.IsNullOrWhiteSpace(formaPagamento)) throw new ArgumentException("Forma de pagamento é obrigatória.");

        Id = Guid.NewGuid();
        ClienteId = clienteId;
        TipoEntrega = tipoEntrega;
        FormaPagamento = formaPagamento;
        Status = "Pendente";
        DataPedido = DateTime.UtcNow;
        ValorTotal = 0;
    }

    public void AdicionarItem(Remedio remedio, int quantidade)
    {
        if (remedio == null) throw new ArgumentNullException(nameof(remedio));
        if (_farmacias.Any(f => f.Status != "Pendente"))
            throw new Exceptions.DomainException("Não é possível adicionar itens a um pedido em andamento.");

        remedio.DeduzirEstoque(quantidade);
        if (!_farmacias.Any(f => f.FarmaciaId == remedio.FarmaciaId))
            _farmacias.Add(new PedidoFarmacia(Id, remedio.FarmaciaId));
        var item = new ItemPedido(remedio, quantidade);
        _itens.Add(item);

        var subtotal = _itens.Sum(i => i.SubTotal);
        var frete = TipoEntrega == "Delivery"
            ? decimal.Round(subtotal * 0.05m, 2, MidpointRounding.AwayFromZero)
            : 0m;
        ValorTotal = subtotal + frete;
    }

    public void FinalizarFarmacia(Guid farmaciaId, string status)
    {
        var farmacia = _farmacias.SingleOrDefault(f => f.FarmaciaId == farmaciaId)
            ?? throw new Exceptions.DomainException("Pedido não encontrado para esta farmácia.");
        var itensFarmacia = _itens.Where(i => i.Remedio.FarmaciaId == farmaciaId)
            .GroupBy(i => i.RemedioId).ToList();
        if (status == "Cancelado")
        {
            foreach (var grupo in itensFarmacia)
            {
                if (grupo.Sum(i => (long)i.Quantidade) > int.MaxValue - grupo.First().Remedio.Estoque)
                    throw new Exceptions.DomainException("O estoque excederia o limite permitido.");
            }
        }
        farmacia.Finalizar(status);
        if (status == "Cancelado")
        {
            foreach (var grupo in itensFarmacia)
                grupo.First().Remedio.AdicionarEstoque((int)grupo.Sum(i => (long)i.Quantidade));
        }

        Status = _farmacias.Any(f => f.Status == "Pendente") ? "Pendente"
            : _farmacias.All(f => f.Status == "Concluido") ? "Concluido"
            : _farmacias.All(f => f.Status == "Cancelado") ? "Cancelado"
            : "Parcialmente concluído";
    }
}