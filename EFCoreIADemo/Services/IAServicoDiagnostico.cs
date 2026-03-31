using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using OllamaSharp;
using OpenAI;
using System.ClientModel;
using System.Text;

public sealed class IAServicoDiagnostico : IDisposable
{
    private readonly IChatClient _chatClient;

    public IAServicoDiagnostico(IChatClient chatClient)
    {
        _chatClient = chatClient;
    }

    //ollama local em execução sem necessidade de chave de API
    public static IAServicoDiagnostico CriarComOllama()
    {
        var uri = new Uri("http://localhost:11434");
        var client = new OllamaApiClient(uri, "llama3.2");

        return new IAServicoDiagnostico(client);
    }

    // OpenAI via Github Models (necessário token de acesso pessoal)
    public static IAServicoDiagnostico CriarComGitHub()
    {
        var config = new ConfigurationBuilder()
                    .AddUserSecrets<Program>()
                    .Build();

        var token = config["GitHub_PAT"];

        if (string.IsNullOrWhiteSpace(token))
            throw new Exception("Defina a variável de ambiente GitHub_PAT");

        var client = new OpenAIClient(
                        new ApiKeyCredential(token),
                        new OpenAIClientOptions
                        {
                            Endpoint = new Uri("https://models.inference.ai.azure.com")
                        })
                        .GetChatClient("gpt-4o")
                        .AsIChatClient();

        return new IAServicoDiagnostico(client);
    }

    public async Task<string> DiagnosticarQueryAsync(string linq)
    {
        // Detecta o tipo de provider
        bool isOllama = _chatClient.GetType().Name.Contains("Ollama");

        // Prompt simplificado para Ollama
        var promptOllama = $"""
                Analise a consulta LINQ e identifique possíveis problemas de desempenho

                Considere apenas o que está presente na consulta LINQ

                LINQ:
                {linq}

                Faça a análise com base em boas práticas do EF Core.

                Você pode considerar:
                - ausência de paginação
                - excesso de dados carregados
                - uso de Include
                - falta de AsNoTracking() em consultas somente leitura
                - materialização com ToList()
                
                Foque apenas no código da consulta 
                Não faça suposições sobre cenários externos ou dados não fornecidos

                Responda em português.

                Formato:

                ### Problema: [nome]
                - O que é:
                - Por que ocorre neste código:
                - Impacto:
                - Correção:

                Se não houver problema relevante responda: Consulta adequada para o cenário.
                """;

        // Prompt mais complexo para o Gpt-4.0,
        // aproveitando sua capacidade de análise mais profunda
        var promptOpenAI = $"""
                Você é um especialista em Entity Framework Core e SQL
                Analise o código abaixo e identifique TODOS os problemas automaticamente.

                ## LINQ:
                {linq}

                Faça um diagnóstico completo verificando obrigatoriamente:
                - Falta de paginação (Skip/Take)
                - Overfetching (colunas ou entidades desnecessárias)
                - Cartesian Explosion (múltiplos Includes gerando produto cartesiano)
                - NÃO proponha ThenInclude em propriedades inexistentes
                - NÃO sugira código inválido
                - NÃO sugira código com erro de sintaxe 
                - Se não houver problema real, diga explicitamente: "Nenhum problema crítico encontrado"
                - O problema das consultas N+1 (queries dentro de loop)
                - Falta de projeção (Select com DTO/AnonymousType)
                - Falta de AsNoTracking() em queries somente leitura
                - Não assuma problemas sem evidência clara no SQL fornecido
                - Considere o provider do banco (ex: SQLite, SQL Server)
                - Só sugira índices se não existirem explicitamente no SQL
                - Não sugira dividir a query em múltiplas consultas, a menos que seja necessário
                - Evite suposições sobre uso de dados não fornecidos
                - Só aponte problemas quando houver evidência concreta no código ou SQL
                - Considere o comportamento real do EF Core ao materializar Includes
                - Evite repetir problemas equivalentes (ex: overfetching e falta de projeção)
                - Só sugira múltiplas consultas se houver justificativa clara de performance
                - Só reporte problemas que realmente existam neste código
                - Não marque como problema algo que seja apenas uma possibilidade teórica
                - Se não houver problema relevante, diga: "Consulta adequada para o cenário"

                Para cada problema encontrado, responda em português com:

                ### ❌ [Nome do Problema]

                **O que é:** explicação breve
                **Por que ocorre aqui:** análise específica do código acima
                **Impacto:** descreva o impacto real na performance
                **Correção:**

                // código corrigido

                ---
                Se não houver problema, responda apenas:

                Nenhum problema crítico encontrado
                ---

                Ao final, mostre uma versão otimizada da query:

                - Código C# válido
                - Sem markdown (sem ``` )
                - Pronto para copiar e colar
                - Sem comentários desnecessários

                Seja técnico, direto e preciso.
                """;

        // Escolha do prompt
        var prompt = isOllama ? promptOllama : promptOpenAI;

        var mensagens = new List<ChatMessage>
        {
                new(ChatRole.System, "Se estiver em dúvida, não invente — diga que não há evidência suficiente." +
                                     "Nunca invente código que não compila."),
                new(ChatRole.User, prompt)
        };

        var respostaCompleta = new StringBuilder();

        var options = new ChatOptions
        {
            //Faz o modelo ser o mais previsível possível.
            Temperature = 0
        };

        await foreach (var chunk in _chatClient.GetStreamingResponseAsync(
                                                        mensagens, options))
        {
            if (!string.IsNullOrWhiteSpace(chunk.Text))
                respostaCompleta.Append(chunk.Text);
        }
        return respostaCompleta.ToString();
    }

    public void Dispose() => _chatClient.Dispose();
}