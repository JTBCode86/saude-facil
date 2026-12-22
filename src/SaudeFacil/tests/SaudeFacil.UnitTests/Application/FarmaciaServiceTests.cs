using Microsoft.AspNetCore.Identity;
using Moq;
using SaudeFacil.Application.Services;
using SaudeFacil.Domain.Entities;
using SaudeFacil.Domain.Interfaces;
using SaudeFacil.Domain.ValueObjects;

namespace SaudeFacil.UnitTests.Application;

public class FarmaciaServiceTests
{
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
