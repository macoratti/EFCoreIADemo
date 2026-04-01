# 📊 Diagnóstico Inteligente de Consultas LINQ com IA (EF Core)

Este projeto demonstra como usar **Inteligência Artificial** para analisar consultas LINQ do Entity Framework Core e identificar problemas de performance automaticamente.

A aplicação permite alternar entre:

- 🧠 Ollama (LLM local)
- ☁️ GPT-4o via GitHub Models (OpenAI)

---

## 🚀 Objetivo

Ajudar desenvolvedores a:

- Detectar problemas reais em queries LINQ
- Melhorar performance no EF Core
- Aprender boas práticas na prática
- Comparar diferentes LLMs (local vs cloud)

---

## 🧠 Tecnologias utilizadas

- .NET 9
- Entity Framework Core
- Microsoft.Extensions.AI
- OllamaSharp
- OpenAI (via GitHub Models)
- User Secrets

---

## ⚙️ Como funciona

1. O usuário informa uma consulta LINQ
2. Escolhe o provider de IA:
   - Ollama (local)
   - GPT-4o (GitHub Models)
3. A IA analisa a query
4. O sistema retorna:
   - Problemas encontrados
   - Impacto na performance
   - Sugestões de correção
   - Versão otimizada da consulta

---

## 🧩 Exemplo de consulta

```csharp
context.Pedidos
    .Include(p => p.Cliente)
    .Include(p => p.Itens)
        .ThenInclude(i => i.Produto)
    .ToList();
