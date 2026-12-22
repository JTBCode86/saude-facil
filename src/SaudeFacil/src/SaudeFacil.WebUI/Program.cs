using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using SaudeFacil.Application.Interfaces;
using SaudeFacil.Application.Services;
using SaudeFacil.Domain.Interfaces;
using SaudeFacil.Infrastructure.Data;
using SaudeFacil.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using SaudeFacil.Domain.Entities;
using SaudeFacil.WebUI;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

var comando = args.Length == 1 && args[0] is "--migrar" or "--preparar-demo" or "--redefinir-senha-farmacia"
    ? args[0]
    : null;
var builder = WebApplication.CreateBuilder(comando == null ? args : Array.Empty<string>());

// 1. Configuração do DbContext (Entity Framework)
builder.Services.AddDbContext<SaudeFacilDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// 2. Injeção de Dependência dos Repositórios (Infrastructure)
builder.Services.AddScoped<IClienteRepository, ClienteRepository>();
builder.Services.AddScoped<IFarmaciaRepository, FarmaciaRepository>();
builder.Services.AddScoped<IRemedioRepository, RemedioRepository>();
builder.Services.AddScoped<IPedidoRepository, PedidoRepository>();
builder.Services.AddScoped<ICategoriaRepository, CategoriaRepository>();

// 3. Injeção de Dependência dos Serviços (Application)
builder.Services.AddScoped<IClienteService, ClienteService>();
builder.Services.AddScoped<IFarmaciaService, FarmaciaService>();
builder.Services.AddScoped<IRemedioService, RemedioService>();
builder.Services.AddScoped<IPedidoService, PedidoService>();
builder.Services.AddScoped<IImportacaoService, ImportacaoService>();
builder.Services.AddScoped<IPasswordHasher<Farmacia>, PasswordHasher<Farmacia>>();
builder.Services.AddScoped<IPasswordHasher<Cliente>, PasswordHasher<Cliente>>();

// 4. Configuração de Autenticação (Cookies para Login de Cliente/Farmácia)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Conta/Login";
        options.AccessDeniedPath = "/Conta/AcessoNegado";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });

// 5. Configuração de Session (para o Carrinho de Compras)
builder.Services.AddDistributedSqlServerCache(options =>
{
    options.ConnectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Connection string DefaultConnection nÃ£o configurada.");
    options.SchemaName = "dbo";
    options.TableName = "SessionCache";
});
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddControllersWithViews();
builder.Services.AddHttpContextAccessor();
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("login", context =>
    {
        var address = context.Connection.RemoteIpAddress;
        var key = address?.IsIPv4MappedToIPv6 == true
            ? address.MapToIPv4().ToString()
            : address?.ToString() ?? "desconhecido";
        return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(10),
            QueueLimit = 0
        });
    });
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            context.HttpContext.Response.Headers.RetryAfter = Math.Ceiling(retryAfter.TotalSeconds).ToString(System.Globalization.CultureInfo.InvariantCulture);
        await context.HttpContext.Response.WriteAsync("Muitas tentativas de login. Aguarde e tente novamente.", cancellationToken);
    };
});

var app = builder.Build();

if (comando != null)
{
    using var scope = app.Services.CreateScope();
    if (comando == "--redefinir-senha-farmacia")
    {
        Environment.ExitCode = await ComandosManutencao.RedefinirSenhaFarmaciaAsync(scope.ServiceProvider);
        return;
    }

    if (comando == "--preparar-demo" && !app.Environment.IsDevelopment())
        throw new InvalidOperationException("Dados de demonstraÃ§Ã£o sÃ³ podem ser criados em Development.");

    var context = scope.ServiceProvider.GetRequiredService<SaudeFacilDbContext>();
    await context.Database.MigrateAsync();
    if (comando == "--preparar-demo")
        await DbInitializer.SeedAsync(context);
    return;
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseRateLimiter();

// Middleware de Autenticação e Sessão (Ordem Importante!)
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();