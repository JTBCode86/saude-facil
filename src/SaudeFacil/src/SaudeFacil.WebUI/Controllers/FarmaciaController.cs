using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SaudeFacil.Application.DTOs;
using SaudeFacil.Application.Interfaces;
using SaudeFacil.Domain.Exceptions;

namespace SaudeFacil.WebUI.Controllers;

[Authorize(Roles = "Farmacia")]
public class FarmaciaController : Controller
{
    private const string ArquivoImportacaoKey = "ImportacaoArquivo";
    private const string FarmaciaImportacaoKey = "ImportacaoFarmacia";
    private readonly IImportacaoService _importacaoService;
    private readonly IFarmaciaService _farmaciaService;
    private readonly IRemedioService _remedioService;
    private readonly IPedidoService _pedidoService;

    public FarmaciaController(IImportacaoService importacaoService, IFarmaciaService farmaciaService, IRemedioService remedioService, IPedidoService pedidoService)
    {
        _importacaoService = importacaoService;
        _farmaciaService = farmaciaService;
        _remedioService = remedioService;
        _pedidoService = pedidoService;
    }

    [HttpGet]
    public async Task<IActionResult> Pedidos()
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var farmaciaId))
            return Challenge();
        return View(await _pedidoService.ObterTodosPorFarmaciaAsync(farmaciaId));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> FinalizarPedido(Guid id, string status)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var farmaciaId))
            return Challenge();
        try
        {
            if (!await _pedidoService.FinalizarFarmaciaAsync(id, farmaciaId, status)) return NotFound();
            TempData["Sucesso"] = "Pedido atualizado.";
        }
        catch (DomainException ex)
        {
            TempData["Erro"] = ex.Message;
        }
        return RedirectToAction(nameof(Pedidos));
    }

    [HttpGet]
    public async Task<IActionResult> Produtos()
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var farmaciaId))
            return Challenge();
        return View(await _remedioService.ObterProdutosDaFarmaciaAsync(farmaciaId));
    }

    [HttpGet]
    public async Task<IActionResult> EditarProduto(Guid id)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var farmaciaId))
            return Challenge();
        var produto = await _remedioService.ObterProdutoDaFarmaciaAsync(farmaciaId, id);
        if (produto == null || !produto.Ativo) return NotFound();
        return View(new EditarProdutoDto
        {
            Id = produto.Id, Nome = produto.Nome, Descricao = produto.Descricao,
            Preco = produto.Preco, Estoque = produto.Estoque, EstoqueOriginal = produto.Estoque,
            ExigeReceita = produto.ExigeReceita
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditarProduto(EditarProdutoDto dto)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var farmaciaId))
            return Challenge();
        if (!ModelState.IsValid) return View(dto);
        try
        {
            if (!await _remedioService.AtualizarProdutoAsync(farmaciaId, dto)) return NotFound();
        }
        catch (DomainException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(dto);
        }
        TempData["Sucesso"] = "Produto atualizado.";
        return RedirectToAction(nameof(Produtos));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DesativarProduto(Guid id)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var farmaciaId))
            return Challenge();
        try
        {
            if (!await _remedioService.DesativarProdutoAsync(farmaciaId, id)) return NotFound();
        }
        catch (DomainException ex)
        {
            TempData["Erro"] = ex.Message;
            return RedirectToAction(nameof(Produtos));
        }
        TempData["Sucesso"] = "Produto desativado.";
        return RedirectToAction(nameof(Produtos));
    }

    // GET: /Farmacia/ImportarProdutos
    [HttpGet]
    public async Task<IActionResult> ImportarProdutos()
    {
        var farmaciaIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(farmaciaIdClaim) || !Guid.TryParse(farmaciaIdClaim, out var farmaciaId))
        {
            TempData["Erro"] = "Sessão inválida. Por favor, faça login novamente.";
            return RedirectToAction("Login", "Conta");
        }

        // Busca todas e filtra apenas a farmácia logada para o dropdown
        var farmacias = await _farmaciaService.ObterTodasAsync();
        var farmaciaLogada = farmacias.Where(f => f.Id == farmaciaId).ToList();

        ViewBag.Farmacias = new SelectList(farmaciaLogada, "Id", "NomeFantasia", farmaciaId);

        // Retorna o DTO com o ID já pré-preenchido para o input hidden e o select
        return View(new ImportarEstoqueDto { FarmaciaId = farmaciaId });
    }

    // POST: /Farmacia/ImportarProdutos
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ImportarProdutos(ImportarEstoqueDto dto)
    {
        var farmaciaIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(farmaciaIdClaim) || !Guid.TryParse(farmaciaIdClaim, out var farmaciaId))
        {
            TempData["Erro"] = "Sessão inválida. Por favor, faça login novamente.";
            return RedirectToAction("Login", "Conta");
        }

        // Força o ID da farmácia logada por segurança (evita adulteração no HTML/Request)
        dto.FarmaciaId = farmaciaId;
        HttpContext.Session.Remove(ArquivoImportacaoKey);
        HttpContext.Session.Remove(FarmaciaImportacaoKey);

        // Valida o envio do ficheiro
        if (dto.ArquivoExcel == null || dto.ArquivoExcel.Length == 0)
        {
            ModelState.AddModelError("ArquivoExcel", "Por favor, selecione um arquivo Excel válido.");

            // Recarrega o dropdown filtrado para retornar à View sem quebrar
            var farmacias = await _farmaciaService.ObterTodasAsync();
            ViewBag.Farmacias = new SelectList(farmacias.Where(f => f.Id == farmaciaId), "Id", "NomeFantasia", farmaciaId);
            return View(dto);
        }

        var previa = await _importacaoService.PrevisualizarAsync(dto.ArquivoExcel);
        if (previa.Produtos.Count > 0)
        {
            using var stream = new MemoryStream();
            await dto.ArquivoExcel.CopyToAsync(stream);
            HttpContext.Session.Set(ArquivoImportacaoKey, stream.ToArray());
            HttpContext.Session.SetString(FarmaciaImportacaoKey, farmaciaId.ToString());
        }
        return View("PreviaImportacao", previa);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmarImportacao()
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var farmaciaId))
            return Challenge();
        var arquivo = HttpContext.Session.Get(ArquivoImportacaoKey);
        if (arquivo == null || HttpContext.Session.GetString(FarmaciaImportacaoKey) != farmaciaId.ToString())
        {
            TempData["Erro"] = "A prévia expirou ou não pertence à farmácia atual. Envie a planilha novamente.";
            return RedirectToAction(nameof(ImportarProdutos));
        }
        using var stream = new MemoryStream(arquivo);
        var formFile = new FormFile(stream, 0, stream.Length, "arquivo", "estoque.xlsx");
        var (total, erros) = await _importacaoService.ImportarRemediosExcelAsync(farmaciaId, formFile);
        if (total == 0)
        {
            TempData["Erro"] = erros.Count > 0 ? string.Join(" ", erros) : "Nenhum produto válido para importar.";
            return RedirectToAction(nameof(ImportarProdutos));
        }
        HttpContext.Session.Remove(ArquivoImportacaoKey);
        HttpContext.Session.Remove(FarmaciaImportacaoKey);
        TempData["Sucesso"] = $"{total} produto(s) importado(s). {erros.Count} linha(s) ignorada(s).";
        return RedirectToAction(nameof(Produtos));
    }
}