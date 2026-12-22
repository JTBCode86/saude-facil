namespace SaudeFacil.Domain.Entities;

public class ItemPedido
{
    public Guid Id { get; private set; }
    public Guid PedidoId { get; private set; }
    public Guid RemedioId { get; private set; }
    public string NomeProduto { get; private set; } = string.Empty;
    public int Quantidade { get; private set; }
    public decimal PrecoUnitario { get; private set; }
    public decimal SubTotal => Quantidade * PrecoUnitario;

    public Remedio Remedio { get; private set; }

    private ItemPedido() { }

    public ItemPedido(Guid remedioId, string nomeProduto, int quantidade, decimal precoUnitario)
    {
        if (quantidade <= 0) throw new ArgumentException("Quantidade deve ser maior que zero.");
        if (precoUnitario <= 0) throw new ArgumentException("Preço unitário deve ser maior que zero.");
        if (string.IsNullOrWhiteSpace(nomeProduto)) throw new ArgumentException("Nome do produto é obrigatório.");

        Id = Guid.NewGuid();
        RemedioId = remedioId;
        NomeProduto = nomeProduto;
        Quantidade = quantidade;
        PrecoUnitario = precoUnitario;
    }

    public ItemPedido(Remedio remedio, int quantidade)
        : this(remedio.Id, remedio.Nome, quantidade, remedio.Preco)
    {
        Remedio = remedio;
    }
}