using System.ComponentModel.DataAnnotations;

namespace SaudeFacil.Application.DTOs;

public class EditarProdutoDto
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Informe o nome.")]
    [StringLength(100)]
    public string Nome { get; set; } = string.Empty;

    public string? Descricao { get; set; }

    [Range(typeof(decimal), "0.01", "99999999.99", ParseLimitsInInvariantCulture = true, ErrorMessage = "Informe um preço válido.")]
    public decimal Preco { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Informe um estoque válido.")]
    public int Estoque { get; set; }
    public int EstoqueOriginal { get; set; }
    public bool ExigeReceita { get; set; }
}
