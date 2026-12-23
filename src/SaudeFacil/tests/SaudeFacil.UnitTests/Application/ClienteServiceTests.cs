using Microsoft.AspNetCore.Identity;
using Moq;
using SaudeFacil.Application.DTOs;
using SaudeFacil.Application.Services;
using SaudeFacil.Domain.Entities;
using SaudeFacil.Domain.Exceptions;
using SaudeFacil.Domain.Interfaces;
using SaudeFacil.Domain.ValueObjects;

namespace SaudeFacil.UnitTests.Application;

public class ClienteServiceTests
{
    private readonly Mock<IClienteRepository> _repository = new();
    private readonly PasswordHasher<Cliente> _hasher = new();

    [Fact]
    public async Task Cadastro_ArmazenaHashQuePodeSerAutenticado()
    {
        Cliente? salvo = null;
        _repository.Setup(r => r.AdicionarAsync(It.IsAny<Cliente>()))
            .Callback<Cliente>(c => salvo = c)
            .Returns(Task.CompletedTask);
        var service = new ClienteService(_repository.Object, _hasher);

        await service.CadastrarAsync(new CadastrarClienteDto
        {
            Nome = "Cliente", Cpf = "12345678900", Email = "CLIENTE@example.com",
            Senha = "senha123", Telefone = "123", Cep = "12345678",
            Logradouro = "Rua", Numero = "1", Bairro = "Centro", Cidade = "Cidade", Estado = "SP"
        });

        Assert.NotNull(salvo);
        Assert.NotEqual("senha123", salvo.SenhaHash);
        Assert.True(salvo.SenhaProtegida);
        _repository.Setup(r => r.ObterPorEmailAsync("cliente@example.com")).ReturnsAsync(salvo);
        Assert.Same(salvo, await service.AutenticarAsync("cliente@example.com", "senha123"));
        Assert.Null(await service.AutenticarAsync("cliente@example.com", "incorreta"));
    }

    [Fact]
    public async Task LoginLegado_MigraSomenteDepoisDaSenhaCorreta()
    {
        var endereco = new Endereco("12345678", "Rua", "1", null, "Centro", "Cidade", "SP");
        var cliente = new Cliente("Cliente", "12345678900", "cliente@example.com", "senha123", null, endereco);
        typeof(Cliente).GetProperty(nameof(Cliente.SenhaProtegida))!.SetValue(cliente, false);
        _repository.Setup(r => r.ObterPorEmailAsync(cliente.Email)).ReturnsAsync(cliente);
        var service = new ClienteService(_repository.Object, _hasher);

        Assert.Null(await service.AutenticarAsync(cliente.Email, "incorreta"));
        _repository.Verify(r => r.Atualizar(It.IsAny<Cliente>()), Times.Never);
        Assert.Same(cliente, await service.AutenticarAsync(cliente.Email, "senha123"));
        Assert.True(cliente.SenhaProtegida);
        Assert.NotEqual("senha123", cliente.SenhaHash);
        _repository.Verify(r => r.Atualizar(cliente), Times.Once);
        Assert.Same(cliente, await service.AutenticarAsync(cliente.Email, "senha123"));
    }

    [Fact]
    public async Task Cadastro_RejeitaEmailExistenteAposNormalizacao()
    {
        var endereco = new Endereco("12345678", "Rua", "1", null, "Centro", "Cidade", "SP");
        var cliente = new Cliente("Cliente", "12345678900", "cliente@example.com", "hash", null, endereco);
        _repository.Setup(r => r.ObterPorEmailAsync(cliente.Email)).ReturnsAsync(cliente);
        var service = new ClienteService(_repository.Object, _hasher);

        await Assert.ThrowsAsync<DomainException>(() =>
            service.CadastrarAsync(new CadastrarClienteDto { Email = " CLIENTE@example.com " }));
        _repository.Verify(r => r.AdicionarAsync(It.IsAny<Cliente>()), Times.Never);
        Assert.Null(await service.AutenticarAsync("ausente@example.com", "senha"));
    }

    [Fact]
    public async Task Login_RehashNecessarioAtualizaSenha()
    {
        var endereco = new Endereco("12345678", "Rua", "1", null, "Centro", "Cidade", "SP");
        var cliente = new Cliente("Cliente", "12345678900", "cliente@example.com", "hash-antigo", null, endereco);
        _repository.Setup(r => r.ObterPorEmailAsync(cliente.Email)).ReturnsAsync(cliente);
        var hasher = new Mock<IPasswordHasher<Cliente>>();
        hasher.Setup(h => h.VerifyHashedPassword(cliente, "hash-antigo", "senha"))
            .Returns(PasswordVerificationResult.SuccessRehashNeeded);
        hasher.Setup(h => h.HashPassword(cliente, "senha")).Returns("hash-novo");

        var resultado = await new ClienteService(_repository.Object, hasher.Object)
            .AutenticarAsync(cliente.Email, "senha");

        Assert.Same(cliente, resultado);
        Assert.Equal("hash-novo", cliente.SenhaHash);
        _repository.Verify(r => r.Atualizar(cliente), Times.Once);
    }
}
