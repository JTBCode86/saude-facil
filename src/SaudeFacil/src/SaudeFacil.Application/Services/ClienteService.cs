using SaudeFacil.Application.DTOs;
using SaudeFacil.Application.Interfaces;
using SaudeFacil.Domain.Entities;
using SaudeFacil.Domain.Exceptions;
using SaudeFacil.Domain.Interfaces;
using SaudeFacil.Domain.ValueObjects;
using Microsoft.AspNetCore.Identity;

namespace SaudeFacil.Application.Services;

public class ClienteService : IClienteService
{
    private readonly IClienteRepository _clienteRepository;
    private readonly IPasswordHasher<Cliente> _passwordHasher;

    public ClienteService(IClienteRepository clienteRepository, IPasswordHasher<Cliente> passwordHasher)
    {
        _clienteRepository = clienteRepository;
        _passwordHasher = passwordHasher;
    }

    public async Task<Cliente?> AutenticarAsync(string email, string senha)
    {
        var cliente = await _clienteRepository.ObterPorEmailAsync(email);

        if (cliente == null)
            return null;

        if (!cliente.SenhaProtegida)
        {
            if (cliente.SenhaHash != senha)
                return null;

            cliente.AtualizarSenhaHash(_passwordHasher.HashPassword(cliente, senha));
            _clienteRepository.Atualizar(cliente);
            return cliente;
        }

        var resultado = _passwordHasher.VerifyHashedPassword(cliente, cliente.SenhaHash, senha);
        if (resultado == PasswordVerificationResult.Failed)
            return null;

        if (resultado == PasswordVerificationResult.SuccessRehashNeeded)
        {
            cliente.AtualizarSenhaHash(_passwordHasher.HashPassword(cliente, senha));
            _clienteRepository.Atualizar(cliente);
        }

        return cliente;
    }

    public async Task<Guid> CadastrarAsync(CadastrarClienteDto dto)
    {                                     
        var email = dto.Email.Trim().ToLowerInvariant();
        var clienteExistente = await _clienteRepository.ObterPorEmailAsync(email);
        if (clienteExistente != null)
            throw new DomainException("Já existe um cliente cadastrado com este e-mail.");

        var endereco = new Endereco(
            dto.Cep,
            dto.Logradouro,
            dto.Numero,
            dto.Complemento,
            dto.Bairro,
            dto.Cidade,
            dto.Estado
        );

        var cliente = new Cliente(dto.Nome, dto.Cpf, email, dto.Senha, dto.Telefone, endereco);
        cliente.AtualizarSenhaHash(_passwordHasher.HashPassword(cliente, dto.Senha));
        
        await _clienteRepository.AdicionarAsync(cliente);
        return cliente.Id;
    }

}