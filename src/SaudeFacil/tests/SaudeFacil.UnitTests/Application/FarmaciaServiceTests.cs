using Microsoft.AspNetCore.Identity;
using Moq;
using SaudeFacil.Application.DTOs;
using SaudeFacil.Application.Services;
using SaudeFacil.Domain.Entities;
using SaudeFacil.Domain.Exceptions;
using SaudeFacil.Domain.Interfaces;
using SaudeFacil.Domain.ValueObjects;

namespace SaudeFacil.UnitTests.Application;

public class FarmaciaServiceTests
{
    [Fact]
    public async Task Cadastro_NormalizaEmailProtegeSenhaEPreservaEndereco()
    {
        var repo = new Mock<IFarmaciaRepository>();
        Farmacia? salva = null;
        repo.Setup(r => r.AdicionarAsync(It.IsAny<Farmacia>()))
            .Callback<Farmacia>(f => salva = f).Returns(Task.CompletedTask);
        var service = new FarmaciaService(repo.Object, new PasswordHasher<Farmacia>());
        var dto = new FarmaciaCadastroDto
        {
            NomeFantasia = "Farmácia", Cnpj = "12345678000199",
            Email = " FARMACIA@example.com ", Senha = "senha123", Telefone = "123",
            Cep = "12345678", Logradouro = "Rua", Numero = "1", Complemento = "Sala",
            Bairro = "Centro", Cidade = "Cidade", Estado = "SP"
        };

        var id = await service.CadastrarAsync(dto);

        Assert.NotNull(salva);
        Assert.Equal(id, salva.Id);
        Assert.Equal("farmacia@example.com", salva.Email);
        Assert.Equal(dto.Cnpj, salva.CNPJ);
        Assert.Equal(dto.Cep, salva.Endereco.CEP);
        Assert.Equal(dto.Complemento, salva.Endereco.Complemento);
        Assert.NotEqual(dto.Senha, salva.SenhaHash);
        repo.Setup(r => r.ObterPorEmailAsync(salva.Email)).ReturnsAsync(salva);
        Assert.Same(salva, await service.AutenticarAsync(" FARMACIA@example.com ", dto.Senha));
    }

    [Fact]
    public async Task Cadastro_RejeitaCnpjDuplicadoSemSalvar()
    {
        var endereco = new Endereco("12345678", "Rua", "1", null, "Centro", "Cidade", "SP");
        var existente = new Farmacia("Farmácia", "12345678000199", "f@example.com", "hash", null, endereco);
        var repo = new Mock<IFarmaciaRepository>();
        repo.Setup(r => r.ObterPorCnpjAsync(existente.CNPJ)).ReturnsAsync(existente);
        var service = new FarmaciaService(repo.Object, new PasswordHasher<Farmacia>());

        await Assert.ThrowsAsync<DomainException>(() =>
            service.CadastrarAsync(new FarmaciaCadastroDto { Cnpj = existente.CNPJ }));
        repo.Verify(r => r.AdicionarAsync(It.IsAny<Farmacia>()), Times.Never);
    }

    [Fact]
    public async Task CadastroAlternativo_ProtegeSenhaEEnviaDadosAoRepositorio()
    {
        var repo = new Mock<IFarmaciaRepository>();
        Farmacia? salva = null;
        repo.Setup(r => r.AdicionarAsync(It.IsAny<Farmacia>()))
            .Callback<Farmacia>(f => salva = f).Returns(Task.CompletedTask);
        var service = new FarmaciaService(repo.Object, new PasswordHasher<Farmacia>());

        await service.CadastrarAsync(new CadastrarFarmaciaDto
        {
            NomeFantasia = "Farmácia", Cnpj = "12345678000199",
            Email = " F@EXAMPLE.COM ", Senha = "senha123", Telefone = "123",
            Cep = "12345678", Logradouro = "Rua", Numero = "1", Complemento = "Sala",
            Bairro = "Centro", Cidade = "Cidade", Estado = "SP"
        });

        Assert.NotNull(salva);
        Assert.Equal("f@example.com", salva.Email);
        Assert.Equal("Sala", salva.Endereco.Complemento);
        Assert.NotEqual("senha123", salva.SenhaHash);
    }

    [Fact]
    public async Task Listagem_RetornaLocalizacaoDaFarmacia()
    {
        var endereco = new Endereco("12345678", "Rua", "1", null, "Centro", "Cidade", "SP", -23.5, -46.6);
        var farmacia = new Farmacia("Farmácia", "12345678000199", "f@example.com", "hash", null, endereco)
            { DistanciaKm = 2.5 };
        var repo = new Mock<IFarmaciaRepository>();
        repo.Setup(r => r.ObterTodasAsync()).ReturnsAsync(new[] { farmacia });

        var resultado = Assert.Single(await new FarmaciaService(repo.Object, new PasswordHasher<Farmacia>()).ObterTodasAsync());

        Assert.Equal(farmacia.Id, resultado.Id);
        Assert.Equal("Farmácia", resultado.NomeFantasia);
        Assert.Equal("Rua", resultado.Logradouro);
        Assert.Equal("Centro", resultado.Bairro);
        Assert.Equal("Cidade", resultado.Cidade);
        Assert.Equal(-23.5, resultado.Latitude);
        Assert.Equal(-46.6, resultado.Longitude);
        Assert.Equal(2.5, resultado.DistanciaKm);
    }

    [Fact]
    public async Task Login_RehashAtualizaSenhaEValidaEntradas()
    {
        var endereco = new Endereco("12345678", "Rua", "1", null, "Centro", "Cidade", "SP");
        var farmacia = new Farmacia("Farmácia", "12345678000199", "f@example.com", "hash-antigo", null, endereco);
        var repo = new Mock<IFarmaciaRepository>();
        repo.Setup(r => r.ObterPorEmailAsync(farmacia.Email)).ReturnsAsync(farmacia);
        var hasher = new Mock<IPasswordHasher<Farmacia>>();
        hasher.Setup(h => h.VerifyHashedPassword(farmacia, "hash-antigo", "senha"))
            .Returns(PasswordVerificationResult.SuccessRehashNeeded);
        hasher.Setup(h => h.HashPassword(farmacia, "senha")).Returns("hash-novo");
        var service = new FarmaciaService(repo.Object, hasher.Object);

        Assert.Null(await service.AutenticarAsync("", "senha"));
        Assert.Null(await service.AutenticarAsync("ausente@example.com", "senha"));
        Assert.Same(farmacia, await service.AutenticarAsync(" F@EXAMPLE.COM ", "senha"));
        Assert.Equal("hash-novo", farmacia.SenhaHash);
        repo.Verify(r => r.Atualizar(farmacia), Times.Once);
        await Assert.ThrowsAsync<ArgumentException>(() => service.RedefinirSenhaAsync("", "senha123"));
        await Assert.ThrowsAsync<ArgumentException>(() => service.RedefinirSenhaAsync(farmacia.Email, "curta"));
        Assert.False(await service.RedefinirSenhaAsync("ausente@example.com", "senha123"));
    }

    [Fact]
    public async Task Login_AceitaHashValidoMasNaoSenhaLegadaEmTexto()
    {
        var endereco = new Endereco("12345678", "Rua", "1", null, "Centro", "Cidade", "SP");
        var farmacia = new Farmacia("Farmacia", "12345678000199", "farmacia@example.com", "senha-antiga", null, endereco);
        var repo = new Mock<IFarmaciaRepository>();
        repo.Setup(r => r.ObterPorEmailAsync(farmacia.Email)).ReturnsAsync(farmacia);
        var hasher = new PasswordHasher<Farmacia>();
        var service = new FarmaciaService(repo.Object, hasher);

        Assert.Null(await service.AutenticarAsync(farmacia.Email, "senha-antiga"));
        Assert.True(await service.RedefinirSenhaAsync(farmacia.Email, "senha-nova"));
        repo.Verify(r => r.Atualizar(farmacia), Times.Once);
        Assert.NotEqual("senha-nova", farmacia.SenhaHash);
        Assert.Null(await service.AutenticarAsync(farmacia.Email, "incorreta"));
        Assert.Same(farmacia, await service.AutenticarAsync(farmacia.Email, "senha-nova"));
    }
}
