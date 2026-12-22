using Microsoft.AspNetCore.Identity;
using SaudeFacil.Application.DTOs;
using SaudeFacil.Application.Interfaces;
using SaudeFacil.Domain.Entities;
using SaudeFacil.Domain.Exceptions;
using SaudeFacil.Domain.Interfaces;
using SaudeFacil.Domain.ValueObjects;

namespace SaudeFacil.Application.Services;

public class FarmaciaService : IFarmaciaService
{
    private readonly IFarmaciaRepository _farmaciaRepository;
    private readonly IPasswordHasher<Farmacia> _passwordHasher;

    public FarmaciaService(IFarmaciaRepository farmaciaRepository, IPasswordHasher<Farmacia> passwordHasher)
    {
        _farmaciaRepository = farmaciaRepository;
        _passwordHasher = passwordHasher;
    }

    public async Task CadastrarAsync(CadastrarFarmaciaDto dto)
    {
        var emailLimpo = dto.Email.Trim().ToLower();
        var endereco = new Endereco(dto.Cep, dto.Logradouro, dto.Numero, dto.Complemento, dto.Bairro, dto.Cidade, dto.Estado);

        var farmacia = new Farmacia(dto.NomeFantasia, dto.Cnpj, emailLimpo, "", dto.Telefone, endereco);
        farmacia.SenhaHash = _passwordHasher.HashPassword(farmacia, dto.Senha);

        await _farmaciaRepository.AdicionarAsync(farmacia);
    }

    public async Task<Guid> CadastrarAsync(FarmaciaCadastroDto dto)
    {
        var farmaciaExistente = await _farmaciaRepository.ObterPorCnpjAsync(dto.CNPJ);
        if (farmaciaExistente != null)
            throw new DomainException("Já existe uma farmácia cadastrada com este CNPJ.");

        var emailLimpo = dto.Email.Trim().ToLower();
        var endereco = new Endereco(
            dto.CEP,
            dto.Logradouro,
            dto.Numero,
            dto.Complemento,
            dto.Bairro,
            dto.Cidade,
            dto.Estado
        );

        var farmacia = new Farmacia(dto.NomeFantasia, dto.CNPJ, emailLimpo, "", dto.Telefone, endereco);
        farmacia.SenhaHash = _passwordHasher.HashPassword(farmacia, dto.Senha);

        await _farmaciaRepository.AdicionarAsync(farmacia);
        return farmacia.Id;
    }

    public async Task<Farmacia?> AutenticarAsync(string email, string senha)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(senha))
            return null;

        var emailLimpo = email.Trim().ToLower();

        // Tenta buscar por e-mail no repositório
        var farmacia = await _farmaciaRepository.ObterPorEmailAsync(emailLimpo);

        if (farmacia == null)
            return null;

        try
        {
            var result = _passwordHasher.VerifyHashedPassword(farmacia, farmacia.SenhaHash, senha);
            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                farmacia.SenhaHash = _passwordHasher.HashPassword(farmacia, senha);
                _farmaciaRepository.Atualizar(farmacia);
            }
            return result == PasswordVerificationResult.Failed ? null : farmacia;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    public async Task<bool> RedefinirSenhaAsync(string email, string senha)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("E-mail obrigatório.", nameof(email));
        if (string.IsNullOrWhiteSpace(senha) || senha.Length < 8)
            throw new ArgumentException("A senha deve ter pelo menos 8 caracteres.", nameof(senha));

        var farmacia = await _farmaciaRepository.ObterPorEmailAsync(email.Trim().ToLowerInvariant());
        if (farmacia == null)
            return false;

        farmacia.SenhaHash = _passwordHasher.HashPassword(farmacia, senha);
        _farmaciaRepository.Atualizar(farmacia);
        return true;
    }

    public async Task<IEnumerable<FarmaciaDto>> ObterTodasAsync()
    {
        var farmacias = await _farmaciaRepository.ObterTodasAsync();

        return farmacias.Select(f => new FarmaciaDto
        {
            Id = f.Id,
            NomeFantasia = f.NomeFantasia,
            Logradouro = f.Endereco?.Logradouro ?? string.Empty,
            Bairro = f.Endereco?.Bairro ?? string.Empty,
            Cidade = f.Endereco?.Cidade ?? string.Empty,
            Latitude = f.Endereco?.Latitude ?? 0,
            Longitude = f.Endereco?.Longitude ?? 0,
            DistanciaKm = f.DistanciaKm
        });
    }
}