using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SaudeFacil.Application.Interfaces;
using SaudeFacil.Application.Utils;
using SaudeFacil.Infrastructure.Data;
using SaudeFacil.WebUI.Models;

namespace SaudeFacil.WebUI.Controllers;

public class HomeController : Controller
{
    private readonly IRemedioService _remedioService;
    private readonly IFarmaciaService _farmaciaService;
    private readonly SaudeFacilDbContext _context;

    public HomeController(
        IRemedioService remedioService,
        IFarmaciaService farmaciaService,
        SaudeFacilDbContext context)
    {
        _remedioService = remedioService;
        _farmaciaService = farmaciaService;
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        // Procura todos os remédios sem aplicar filtros de termo ou categoria
        var remedios = await _remedioService.BuscarRemediosAsync(null, null);
        ViewBag.Farmacias = (await _farmaciaService.ObterTodasAsync()).Take(6).ToList();

        return View(remedios);
    }

    public async Task<IActionResult> Buscar(string? termo, int? categoriaId, Guid? farmaciaId)
    {
        if (farmaciaId.HasValue && farmaciaId.Value != Guid.Empty)
        {
            return RedirectToAction(nameof(PorFarmacia), new { id = farmaciaId.Value });
        }

        var remedios = await _remedioService.BuscarRemediosAsync(termo, categoriaId);

        var categorias = await _context.Categorias.ToListAsync();
        ViewBag.Categorias = new SelectList(categorias, "Id", "Nome", categoriaId);
        ViewBag.CategoriaSelecionada = categoriaId;
        ViewBag.TermoBusca = termo;

        return View(remedios);
    }

    [HttpGet]
    public async Task<IActionResult> CompararPrecos(string? termo, string[]? produtos, bool comparar = false)
    {
        var resultados = (await _remedioService.BuscarRemediosAsync(termo, null))
            .OrderBy(r => r.Nome).ThenBy(r => r.NomeFarmacia).ToList();
        var modelo = new ComparacaoPrecosViewModel { Termo = termo, Produtos = resultados };
        if (!comparar)
            return View(modelo);

        foreach (var produto in produtos ?? [])
        {
            if (!Guid.TryParse(produto, out var id) || id == Guid.Empty)
            {
                modelo.Erro = "A sele\u00e7\u00e3o cont\u00e9m um produto inv\u00e1lido. Escolha os produtos novamente.";
                return View(modelo);
            }
            modelo.Selecionados.Add(id);
        }

        if (modelo.Selecionados.Count < 2)
        {
            modelo.Erro = "Selecione pelo menos dois produtos diferentes para comparar.";
            return View(modelo);
        }

        var selecionados = resultados.Where(r => modelo.Selecionados.Contains(r.Id))
            .OrderBy(r => r.Preco).ThenBy(r => r.Nome).ThenBy(r => r.NomeFarmacia).ToList();
        if (selecionados.Count != modelo.Selecionados.Count)
        {
            modelo.Erro = "Um ou mais produtos n\u00e3o est\u00e3o mais dispon\u00edveis nesta busca. Atualize sua sele\u00e7\u00e3o.";
            return View(modelo);
        }
        modelo.Comparados = selecionados;
        return View(modelo);
    }

    [HttpGet]
    public async Task<IActionResult> PorFarmacia(Guid id)
    {
        // Busca a farmácia pelo Guid
        var farmacia = await _context.Farmacias.FirstOrDefaultAsync(f => f.Id == id);

        if (farmacia == null)
        {
            return NotFound();
        }

        // Mapeia os remédios para RemedioConsultaDto
        var remedios = await _context.Remedios
            .Where(r => r.FarmaciaId == id && r.Ativo)
            .Include(r => r.Categoria)
            .Include(r => r.Farmacia)
            .Select(r => new SaudeFacil.Application.DTOs.RemedioConsultaDto
            {
                Id = r.Id,
                Nome = r.Nome,
                Descricao = r.Descricao,
                Preco = r.Preco,
                ExigeReceita = r.ExigeReceita,
                MediaAvaliacoes = r.Avaliacoes.Select(a => (double?)a.Nota).Average(),
                CategoriaNome = r.Categoria != null ? r.Categoria.Nome : string.Empty,
                NomeFarmacia = r.Farmacia != null ? r.Farmacia.NomeFantasia : string.Empty,
                BairroFarmacia = string.Empty // Ajustado para evitar o erro de propriedade inexistente
            })
            .ToListAsync();

        // Carrega as categorias para o SelectList da View
        var categorias = await _context.Categorias.ToListAsync();
        ViewBag.Categorias = new SelectList(categorias, "Id", "Nome");

        ViewBag.NomeFarmacia = farmacia.NomeFantasia;

        return View("Buscar", remedios);
    }

    public async Task<IActionResult> MaisProximas(string? lat, string? lon, string? lng)
    {
        double? latitude = null;
        double? longitude = null;

        string? lonStr = lon ?? lng;

        if (!string.IsNullOrEmpty(lat) && double.TryParse(lat, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double parsedLat))
        {
            latitude = parsedLat;
        }

        if (!string.IsNullOrEmpty(lonStr) && double.TryParse(lonStr, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double parsedLon))
        {
            longitude = parsedLon;
        }

        // Coordenadas padrão (Centro de São Paulo) caso o GPS não venha preenchido
        var localizacaoObtida = latitude.HasValue && longitude.HasValue &&
            double.IsFinite(latitude.Value) && double.IsFinite(longitude.Value) &&
            latitude.Value is >= -90 and <= 90 && longitude.Value is >= -180 and <= 180;
        if (!localizacaoObtida)
        {
            latitude = -23.550520;
            longitude = -46.633308;
        }

        // 1. Obtém as farmácias já mapeadas em DTO
        var farmaciasDto = (await _farmaciaService.ObterTodasAsync()).ToList(); 

        // 2. Calcula e atribui diretamente na propriedade DistanciaKm de cada DTO
        foreach (var farmacia in farmaciasDto)
        {
            // O valor calculado tem de ser atribuído diretamente à propriedade do DTO
            farmacia.DistanciaKm = farmacia.Latitude == 0 && farmacia.Longitude == 0
                ? null
                : GeoUtils.CalcularDistanciaKm(latitude.GetValueOrDefault(), longitude.GetValueOrDefault(),
                    farmacia.Latitude, farmacia.Longitude);
        }

        // 3. Ordena por proximidade
        var farmaciasOrdenadas = farmaciasDto.OrderBy(f => f.DistanciaKm == null).ThenBy(f => f.DistanciaKm).ToList();
        ViewBag.LocalizacaoObtida = localizacaoObtida;

        return View(farmaciasOrdenadas);
    }

    // GET: /Home/Sobre
    public IActionResult Sobre()
    {
        return View();
    }
}