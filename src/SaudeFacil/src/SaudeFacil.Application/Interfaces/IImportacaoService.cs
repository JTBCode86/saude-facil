using Microsoft.AspNetCore.Http;
using SaudeFacil.Application.DTOs;

namespace SaudeFacil.Application.Interfaces;

public interface IImportacaoService
{
    Task<(int totalProcessados, List<string> erros)> ImportarRemediosExcelAsync(Guid farmaciaId, IFormFile arquivo);
    Task<PreviaImportacaoDto> PrevisualizarAsync(IFormFile arquivo);
}