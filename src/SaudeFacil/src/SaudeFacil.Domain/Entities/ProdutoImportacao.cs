namespace SaudeFacil.Domain.Entities;

public record ProdutoImportacao(int Linha, string Nome, string Categoria, string Descricao,
    decimal Preco, int Estoque, bool ExigeReceita);
