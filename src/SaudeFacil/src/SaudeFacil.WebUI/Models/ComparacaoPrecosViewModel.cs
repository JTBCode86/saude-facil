using SaudeFacil.Application.DTOs;

namespace SaudeFacil.WebUI.Models;

public class ComparacaoPrecosViewModel
{
    public string? Termo { get; set; }
    public IReadOnlyList<RemedioConsultaDto> Produtos { get; set; } = [];
    public IReadOnlyList<RemedioConsultaDto> Comparados { get; set; } = [];
    public HashSet<Guid> Selecionados { get; set; } = [];
    public string? Erro { get; set; }
}
