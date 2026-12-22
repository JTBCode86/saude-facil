using SaudeFacil.Domain.Entities;

namespace SaudeFacil.Application.DTOs;

public class PreviaImportacaoDto
{
    public List<ProdutoImportacao> Produtos { get; set; } = new();
    public List<string> Erros { get; set; } = new();
}
