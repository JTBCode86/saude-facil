namespace SaudeFacil.Domain.Entities;

public class PedidoFarmacia
{
    public Guid PedidoId { get; private set; }
    public Guid FarmaciaId { get; private set; }
    public string Status { get; private set; } = "Pendente";
    public Farmacia Farmacia { get; private set; } = null!;

    private PedidoFarmacia() { }

    public PedidoFarmacia(Guid pedidoId, Guid farmaciaId)
    {
        PedidoId = pedidoId;
        FarmaciaId = farmaciaId;
    }

    public void Finalizar(string status)
    {
        if (Status != "Pendente")
            throw new Exceptions.DomainException("Esta parte do pedido já foi finalizada.");
        if (status != "Concluido" && status != "Cancelado")
            throw new Exceptions.DomainException("Status de pedido inválido.");
        Status = status;
    }
}
