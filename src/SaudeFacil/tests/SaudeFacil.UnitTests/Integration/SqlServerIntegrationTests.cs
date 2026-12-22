using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using ClosedXML.Excel;
using SaudeFacil.Application.Services;
using SaudeFacil.Domain.Entities;
using SaudeFacil.Domain.Exceptions;
using SaudeFacil.Domain.ValueObjects;
using SaudeFacil.Infrastructure.Data;
using SaudeFacil.Infrastructure.Repositories;

namespace SaudeFacil.UnitTests.Integration;

public sealed class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("SAUDEFACIL_TEST_SQLSERVER")))
            Skip = "Defina SAUDEFACIL_TEST_SQLSERVER para executar testes de integração.";
    }
}

public class SqlServerIntegrationTests
{
    private static DbContextOptions<SaudeFacilDbContext> CriarOpcoes()
    {
        var connection = new SqlConnectionStringBuilder(
            Environment.GetEnvironmentVariable("SAUDEFACIL_TEST_SQLSERVER"))
        {
            InitialCatalog = $"SaudeFacilTest_{Guid.NewGuid():N}"
        };
        return new DbContextOptionsBuilder<SaudeFacilDbContext>()
            .UseSqlServer(connection.ConnectionString)
            .Options;
    }

    [SqlServerFact]
    public async Task AtualizacaoDeBancoAnteriorPreservaLoginDoCliente()
    {
        var options = CriarOpcoes();
        await using var db = new SaudeFacilDbContext(options);
        try
        {
            await db.GetService<IMigrator>().MigrateAsync("20260921210942_AdicionarLatitudeLongitude");
            var id = Guid.NewGuid();
            await db.Database.ExecuteSqlInterpolatedAsync($@"
                INSERT INTO Clientes
                    (Id, Nome, Cpf, Email, SenhaHash, CEP, Logradouro, Numero, Bairro, Cidade, Estado, DataCadastro)
                VALUES
                    ({id}, 'Cliente', '12345678900', 'legado@example.com', 'senha123',
                     '12345678', 'Rua', '1', 'Centro', 'Cidade', 'SP', GETUTCDATE())");
            await db.Database.MigrateAsync();

            var service = new ClienteService(new ClienteRepository(db), new PasswordHasher<Cliente>());
            var cliente = await service.AutenticarAsync("legado@example.com", "senha123");
            Assert.NotNull(cliente);
            Assert.True(cliente.SenhaProtegida);
            db.ChangeTracker.Clear();
            Assert.NotEqual("senha123", (await db.Clientes.SingleAsync(c => c.Id == id)).SenhaHash);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    [SqlServerFact]
    public async Task SeedNaoRemoveProdutosELoginMigraSenhaLegada()
    {
        var options = CriarOpcoes();
        await using var db = new SaudeFacilDbContext(options);
        try
        {
            await db.Database.MigrateAsync();
            await DbInitializer.SeedAsync(db);
            var produto = await db.Remedios.FirstAsync();
            db.Remedios.Remove(produto);
            await db.SaveChangesAsync();

            var endereco = new Endereco("12345678", "Rua", "1", null, "Centro", "Cidade", "SP");
            var cliente = new Cliente("Cliente", "12345678900", "cliente@example.com", "senha123", null, endereco);
            db.Clientes.Add(cliente);
            await db.SaveChangesAsync();
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE Clientes SET SenhaProtegida = 0 WHERE Id = {cliente.Id}");
            db.ChangeTracker.Clear();

            await DbInitializer.SeedAsync(db);
            Assert.Equal(11, await db.Remedios.CountAsync());

            var service = new ClienteService(new ClienteRepository(db), new PasswordHasher<Cliente>());
            Assert.Null(await service.AutenticarAsync(cliente.Email, "errada"));
            Assert.NotNull(await service.AutenticarAsync(cliente.Email, "senha123"));
            db.ChangeTracker.Clear();
            var migrado = await db.Clientes.SingleAsync(c => c.Id == cliente.Id);
            Assert.True(migrado.SenhaProtegida);
            Assert.NotEqual("senha123", migrado.SenhaHash);
            Assert.NotNull(await service.AutenticarAsync(cliente.Email, "senha123"));
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    [SqlServerFact]
    public async Task ImportacaoDePlanilhaPersisteProduto()
    {
        var options = CriarOpcoes();
        await using var db = new SaudeFacilDbContext(options);
        try
        {
            await db.Database.MigrateAsync();
            await DbInitializer.SeedAsync(db);
            var farmaciaId = await db.Farmacias.Select(f => f.Id).FirstAsync();
            var categoria = await db.Categorias.Select(c => c.Nome).FirstAsync();
            using var workbook = new XLWorkbook();
            var sheet = workbook.AddWorksheet("Estoque");
            sheet.Cell(1, 1).Value = "Nome";
            sheet.Cell(1, 2).Value = "Categoria";
            sheet.Cell(1, 3).Value = "Descricao";
            sheet.Cell(1, 4).Value = "Preco";
            sheet.Cell(1, 5).Value = "Estoque";
            sheet.Cell(1, 6).Value = "ExigeReceita";
            sheet.Cell(2, 1).Value = "Produto de teste";
            sheet.Cell(2, 2).Value = categoria;
            sheet.Cell(2, 3).Value = "Descricao";
            sheet.Cell(2, 4).Value = 15.50;
            sheet.Cell(2, 5).Value = 3;
            sheet.Cell(2, 6).Value = "false";
            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            stream.Position = 0;
            var arquivo = new FormFile(stream, 0, stream.Length, "arquivo", "estoque.xlsx");
            var service = new ImportacaoService(new RemedioRepository(db));

            var (total, erros) = await service.ImportarRemediosExcelAsync(farmaciaId, arquivo);

            Assert.Empty(erros);
            Assert.Equal(1, total);
            db.ChangeTracker.Clear();
            var produto = await db.Remedios.SingleAsync(r => r.Nome == "Produto de teste");
            Assert.Equal(15.50m, produto.Preco);
            Assert.Equal(3, produto.Estoque);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    [SqlServerFact]
    public async Task HistoricoPreservaNomeAposMigracaoEEdicaoDoProduto()
    {
        var options = CriarOpcoes();
        await using var db = new SaudeFacilDbContext(options);
        try
        {
            await db.GetService<IMigrator>().MigrateAsync("20261222005740_NumerarPedidos");
            await DbInitializer.SeedAsync(db);
            var produto = await db.Remedios.FirstAsync();
            var nomeOriginal = produto.Nome;
            var clienteId = Guid.NewGuid();
            var pedidoId = Guid.NewGuid();
            var itemId = Guid.NewGuid();
            await db.Database.ExecuteSqlInterpolatedAsync($@"
                INSERT INTO Clientes
                    (Id, Nome, Cpf, Email, SenhaHash, SenhaProtegida, CEP, Logradouro, Numero, Bairro, Cidade, Estado, DataCadastro)
                VALUES
                    ({clienteId}, 'Cliente', '12345678900', 'cliente@example.com', 'hash', 1,
                     '12345678', 'Rua', '1', 'Centro', 'Cidade', 'SP', GETUTCDATE());
                INSERT INTO Pedidos (Id, ClienteId, DataPedido, ValorTotal, TipoEntrega, FormaPagamento, Status)
                VALUES ({pedidoId}, {clienteId}, GETUTCDATE(), 10, 'Retirada', 'PIX', 'Pendente');
                INSERT INTO ItemPedido (Id, PedidoId, RemedioId, Quantidade, PrecoUnitario)
                VALUES ({itemId}, {pedidoId}, {produto.Id}, 1, 10);");
            await db.Database.MigrateAsync();
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE Remedios SET Nome = 'Nome novo' WHERE Id = {produto.Id}");
            db.ChangeTracker.Clear();

            var pedido = await new PedidoRepository(db).ObterPorIdAsync(pedidoId);
            Assert.NotNull(pedido);
            Assert.Equal(nomeOriginal, Assert.Single(pedido.Itens).NomeProduto);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    [SqlServerFact]
    public async Task EdicaoComEstoqueDesatualizadoNaoSobrescreveCompra()
    {
        var options = CriarOpcoes();
        await using var db = new SaudeFacilDbContext(options);
        try
        {
            await db.Database.MigrateAsync();
            await DbInitializer.SeedAsync(db);
            var produto = await db.Remedios.FirstAsync();
            var estoqueOriginal = produto.Estoque;
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE Remedios SET Estoque = Estoque - 1 WHERE Id = {produto.Id}");
            var service = new RemedioService(new RemedioRepository(db));
            var dto = new SaudeFacil.Application.DTOs.EditarProdutoDto
            {
                Id = produto.Id, Nome = "Nome alterado", Preco = produto.Preco,
                Estoque = estoqueOriginal, EstoqueOriginal = estoqueOriginal
            };

            await Assert.ThrowsAsync<DomainException>(() => service.AtualizarProdutoAsync(produto.FarmaciaId, dto));
            db.ChangeTracker.Clear();
            var salvo = await db.Remedios.SingleAsync(r => r.Id == produto.Id);
            Assert.Equal(estoqueOriginal - 1, salvo.Estoque);
            Assert.NotEqual("Nome alterado", salvo.Nome);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    [SqlServerFact]
    public async Task FalhaNaImportacaoReverteCategoriaEProdutos()
    {
        var options = CriarOpcoes();
        await using var db = new SaudeFacilDbContext(options);
        try
        {
            await db.Database.MigrateAsync();
            await DbInitializer.SeedAsync(db);
            var farmaciaId = await db.Farmacias.Select(f => f.Id).FirstAsync();
            await db.Database.ExecuteSqlRawAsync(@"
                CREATE TRIGGER FalharImportacao ON Remedios AFTER INSERT AS
                BEGIN
                    THROW 50001, 'Falha de teste', 1;
                END");

            var produtos = new[] { new ProdutoImportacao(2, "Produto", "Categoria de teste", "", 10, 1, false) };
            await Assert.ThrowsAsync<DbUpdateException>(
                () => new RemedioRepository(db).ImportarProdutosAsync(farmaciaId, produtos));
            db.ChangeTracker.Clear();
            Assert.False(await db.Categorias.AnyAsync(c => c.Nome == "Categoria de teste"));
            Assert.False(await db.Remedios.AnyAsync(r => r.Nome == "Produto"));
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    [SqlServerFact]
    public async Task NumeracaoPreservaPedidosAntigosEGeraNumerosUnicos()
    {
        var options = CriarOpcoes();
        await using var db = new SaudeFacilDbContext(options);
        try
        {
            await db.GetService<IMigrator>().MigrateAsync("20261222004433_PersistirSessoes");
            var clienteId = Guid.NewGuid();
            var primeiroId = Guid.NewGuid();
            var segundoId = Guid.NewGuid();
            await db.Database.ExecuteSqlInterpolatedAsync($@"
                INSERT INTO Clientes
                    (Id, Nome, Cpf, Email, SenhaHash, SenhaProtegida, CEP, Logradouro, Numero, Bairro, Cidade, Estado, DataCadastro)
                VALUES
                    ({clienteId}, 'Cliente', '12345678900', 'cliente@example.com', 'hash', 1,
                     '12345678', 'Rua', '1', 'Centro', 'Cidade', 'SP', GETUTCDATE());
                INSERT INTO Pedidos (Id, ClienteId, DataPedido, ValorTotal, TipoEntrega, FormaPagamento, Status)
                VALUES
                    ({primeiroId}, {clienteId}, GETUTCDATE(), 10, 'Retirada', 'PIX', 'Pendente'),
                    ({segundoId}, {clienteId}, GETUTCDATE(), 20, 'Retirada', 'PIX', 'Pendente');");

            await db.Database.MigrateAsync();
            var anteriores = await db.Pedidos.AsNoTracking().ToListAsync();
            Assert.Equal(2, anteriores.Count);
            Assert.Contains(anteriores, p => p.Id == primeiroId);
            Assert.Contains(anteriores, p => p.Id == segundoId);
            Assert.All(anteriores, p => Assert.True(p.Numero > 0));
            Assert.Equal(2, anteriores.Select(p => p.Numero).Distinct().Count());

            var novo = new Pedido(clienteId, "Retirada", "PIX");
            await new PedidoRepository(db).AdicionarAsync(novo);
            Assert.True(novo.Numero > anteriores.Max(p => p.Numero));
            db.ChangeTracker.Clear();
            Assert.Equal(novo.Numero, (await db.Pedidos.SingleAsync(p => p.Id == novo.Id)).Numero);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    [SqlServerFact]
    public async Task PedidoEEstoqueSaoAtomicosEmConflitoConcorrente()
    {
        var options = CriarOpcoes();
        await using var db = new SaudeFacilDbContext(options);
        try
        {
            await db.Database.MigrateAsync();
            await DbInitializer.SeedAsync(db);
            var endereco = new Endereco("12345678", "Rua", "1", null, "Centro", "Cidade", "SP");
            var cliente = new Cliente("Cliente", "12345678900", "cliente@example.com", "hash", null, endereco);
            db.Clientes.Add(cliente);
            await db.SaveChangesAsync();
            var produtoId = await db.Remedios.Select(r => r.Id).FirstAsync();

            await using var primeiro = new SaudeFacilDbContext(options);
            await using var segundo = new SaudeFacilDbContext(options);
            var produto1 = await primeiro.Remedios.SingleAsync(r => r.Id == produtoId);
            var produto2 = await segundo.Remedios.SingleAsync(r => r.Id == produtoId);
            var estoqueOriginal = produto1.Estoque;
            var pedido1 = new Pedido(cliente.Id, "Delivery", "PIX");
            var pedido2 = new Pedido(cliente.Id, "Delivery", "PIX");
            pedido1.AdicionarItem(produto1, 1);
            pedido2.AdicionarItem(produto2, 1);

            await new PedidoRepository(primeiro).AdicionarAsync(pedido1);
            await Assert.ThrowsAsync<DomainException>(
                () => new PedidoRepository(segundo).AdicionarAsync(pedido2));

            db.ChangeTracker.Clear();
            Assert.Equal(estoqueOriginal - 1, (await db.Remedios.SingleAsync(r => r.Id == produtoId)).Estoque);
            Assert.Equal(1, await db.Pedidos.CountAsync());
            Assert.Equal(pedido1.ValorTotal, (await db.Pedidos.SingleAsync()).ValorTotal);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    [SqlServerFact]
    public async Task CompraNaoSobrescreveAlteracaoSimultaneaDoProduto()
    {
        var options = CriarOpcoes();
        await using var db = new SaudeFacilDbContext(options);
        try
        {
            await db.Database.MigrateAsync();
            await DbInitializer.SeedAsync(db);
            var endereco = new Endereco("12345678", "Rua", "1", null, "Centro", "Cidade", "SP");
            var cliente = new Cliente("Cliente", "12345678900", "cliente@example.com", "hash", null, endereco);
            db.Clientes.Add(cliente);
            await db.SaveChangesAsync();
            var produtoId = await db.Remedios.Select(r => r.Id).FirstAsync();

            await using var compra = new SaudeFacilDbContext(options);
            var produto = await compra.Remedios.SingleAsync(r => r.Id == produtoId);
            var estoqueOriginal = produto.Estoque;
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE Remedios SET Nome = 'Nome atualizado' WHERE Id = {produtoId}");
            var pedido = new Pedido(cliente.Id, "Retirada", "PIX");
            pedido.AdicionarItem(produto, 1);
            new RemedioRepository(compra).Atualizar(produto);
            await new PedidoRepository(compra).AdicionarAsync(pedido);

            db.ChangeTracker.Clear();
            var salvo = await db.Remedios.SingleAsync(r => r.Id == produtoId);
            Assert.Equal("Nome atualizado", salvo.Nome);
            Assert.Equal(estoqueOriginal - 1, salvo.Estoque);
            Assert.Equal(1, await db.Pedidos.CountAsync());
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    [SqlServerFact]
    public async Task CompraRejeitaProdutoAlteradoEnquantoPedidoEraPreparado()
    {
        var options = CriarOpcoes();
        await using var db = new SaudeFacilDbContext(options);
        try
        {
            await db.Database.MigrateAsync();
            await DbInitializer.SeedAsync(db);
            var endereco = new Endereco("12345678", "Rua", "1", null, "Centro", "Cidade", "SP");
            var cliente = new Cliente("Cliente", "12345678900", "cliente@example.com", "hash", null, endereco);
            db.Clientes.Add(cliente);
            await db.SaveChangesAsync();
            var produtos = await db.Remedios.AsNoTracking().Take(3).ToListAsync();
            Assert.Equal(3, produtos.Count);

            for (var i = 0; i < produtos.Count; i++)
            {
                var produtoId = produtos[i].Id;
                await using var compra = new SaudeFacilDbContext(options);
                var produto = await compra.Remedios.SingleAsync(r => r.Id == produtoId);
                var pedido = new Pedido(cliente.Id, "Retirada", "PIX");
                pedido.AdicionarItem(produto, 1);
                new RemedioRepository(compra).Atualizar(produto);

                if (i == 0)
                    await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE Remedios SET Ativo = 0 WHERE Id = {produtoId}");
                else if (i == 1)
                    await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE Remedios SET Preco = Preco + 1 WHERE Id = {produtoId}");
                else
                    await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE Remedios SET ExigeReceita = CASE WHEN ExigeReceita = 1 THEN 0 ELSE 1 END WHERE Id = {produtoId}");

                await Assert.ThrowsAsync<DomainException>(() => new PedidoRepository(compra).AdicionarAsync(pedido));
                db.ChangeTracker.Clear();
                Assert.Equal(produtos[i].Estoque, (await db.Remedios.SingleAsync(r => r.Id == produtoId)).Estoque);
                Assert.Equal(0, await db.Pedidos.CountAsync());
            }
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
}
