using System.Text;
using SaudeFacil.Application.Interfaces;

namespace SaudeFacil.WebUI;

internal static class ComandosManutencao
{
    public static async Task<int> RedefinirSenhaFarmaciaAsync(IServiceProvider services)
    {
        if (Console.IsInputRedirected)
        {
            Console.Error.WriteLine("A redefinição exige um terminal interativo.");
            return 1;
        }

        Console.Write("E-mail da farmácia: ");
        var email = Console.ReadLine()?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(email))
        {
            Console.Error.WriteLine("E-mail obrigatório.");
            return 1;
        }

        var senha = LerSenha("Nova senha (mínimo 8 caracteres): ");
        var confirmacao = LerSenha("Confirme a senha: ");
        if (senha.Length < 8 || string.IsNullOrWhiteSpace(senha) || senha != confirmacao)
        {
            Console.Error.WriteLine("Senha inválida ou confirmação diferente.");
            return 1;
        }

        var service = services.GetRequiredService<IFarmaciaService>();
        if (!await service.RedefinirSenhaAsync(email, senha))
        {
            Console.Error.WriteLine("Farmácia não encontrada.");
            return 1;
        }
        Console.WriteLine("Senha redefinida.");
        return 0;
    }

    private static string LerSenha(string prompt)
    {
        Console.Write(prompt);
        var senha = new StringBuilder();
        while (true)
        {
            var tecla = Console.ReadKey(intercept: true);
            if (tecla.Key == ConsoleKey.Enter)
                break;
            if (tecla.Key == ConsoleKey.Escape)
            {
                senha.Clear();
                break;
            }
            if (tecla.Key == ConsoleKey.Backspace && senha.Length > 0)
                senha.Length--;
            else if (!char.IsControl(tecla.KeyChar) && senha.Length < 128)
                senha.Append(tecla.KeyChar);
        }
        Console.WriteLine();
        return senha.ToString();
    }
}
