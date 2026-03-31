Console.WriteLine("=== Diagnóstico com IA (EF Core) ===\n");

// ── Consulta padrão ─────────────────────────────

var consultaPadrao = """
context.Pedidos
    .Include(p => p.Cliente)
    .Include(p => p.Itens)
        .ThenInclude(i => i.Produto)
    .ToList();
""";

Console.WriteLine("Consulta padrão:\n");
Console.ForegroundColor = ConsoleColor.Yellow;
Console.WriteLine(consultaPadrao);
Console.ResetColor();

// ── Entrada do usuário ─────────────────────────

Console.ForegroundColor = ConsoleColor.Blue;
Console.WriteLine("\nDigite sua consulta LINQ (ou pressione ENTER para usar a padrão):\n");

var entrada = Console.ReadLine();

var linq = string.IsNullOrWhiteSpace(entrada) ? consultaPadrao : entrada;

Console.ResetColor();

// ── 2. Escolha do provider ─────────────────────────────

Console.WriteLine("\nEscolha o provider de IA:");
Console.WriteLine("1 - Ollama (local)");
Console.WriteLine("2 - GPT-4.0 (OpenAI via Github Models)");

Console.Write("\nOpção: ");
var opcao = Console.ReadLine();

// ── 3. Criar serviço conforme escolha ──────────────────

IAServicoDiagnostico aiService;

if (opcao == "2")
{
    Console.WriteLine("\nUsando gpt-4o com GitHub Models...");
    aiService = IAServicoDiagnostico.CriarComGitHub();
}
else
{
    Console.WriteLine("\nUsando Ollama local...");
    aiService = IAServicoDiagnostico.CriarComOllama();
}

// ── 4. Executar análise ───────────────────────────────

Console.WriteLine("\nAnalisando...\n");

var resultado = await aiService.DiagnosticarQueryAsync(linq);

Console.WriteLine("## Resultado:\n");
resultado = FormatarConsultaLINQ(resultado);
Console.WriteLine(resultado);

Console.WriteLine("\nFim.");
Console.ReadKey();

string FormatarConsultaLINQ(string texto)
{
    if (!texto.Contains("var pedidos ="))
        texto = texto.Replace("context.Pedidos", "var pedidos = context.Pedidos");

    return texto
        .Replace("```", "")
        .Replace("csharp", "")
        .Replace(";;", ";")
        .Replace("\r\n\r\n\r\n", "\r\n\r\n")
        .Replace("\n\n\n", "\n")
        .Replace(".Include", "\n    .Include")
        .Replace(".ThenInclude", "\n        .ThenInclude")
        .Replace(".Select", "\n    .Select")
        .Replace(".AsNoTracking", "\n    .AsNoTracking")
        .Replace(".Skip", "\n    .Skip")
        .Replace(".Take", "\n    .Take")
        .Replace(".ToList()", "\n    .ToList();")
        .Trim();
}