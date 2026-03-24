# Inventory Assistant

AI-powered inventory analytics assistant built with ASP.NET Core and a lightweight web UI.  
It answers natural-language inventory questions, generates SQL, and streams progress updates in real time.

## Why I Built This

Inventory data is often spread across assets, vendors, sites, purchase orders, and billing tables.  
I built this project to demonstrate how an LLM can translate business questions into structured, auditable SQL-oriented answers for operations teams.

## Demo Highlights

- Natural language queries like:
  - "How many assets by site?"
  - "Which vendor supplied the most assets?"
  - "What is the total billed amount for the last quarter?"
- Real-time streaming response UI (Server-Sent Events)
- Structured assistant output:
  - Human-readable answer
  - SQL query used for the answer
  - Token usage + latency metadata
- Multi-provider LLM support:
  - Ollama (local)
  - OpenAI
  - Azure OpenAI

## Tech Stack

- Backend: ASP.NET Core Minimal API (`.NET 10`)
- Frontend: HTML, CSS, vanilla JavaScript
- AI SDKs: `OpenAI` + `Azure.AI.OpenAI`
- Logging: `Serilog` (console + rolling file logs)
- Testing: `xUnit`

## Architecture Overview

- `InventoryChatbot.Api/Program.cs`
  - Configures app services and endpoints
  - Serves static frontend assets
  - Exposes `/api/chat` and `/api/chat/stream`
- `InventoryChatbot.Api/Services/ChatService.cs`
  - Orchestrates chat requests
  - Maintains per-session history in memory
  - Parses model output into `answer` + `sql`
- `InventoryChatbot.Api/Services/LlmProvider.cs`
  - Unified provider abstraction for Ollama/OpenAI/Azure OpenAI
- `InventoryChatbot.Api/Prompts/PromptConstants.cs`
  - Domain prompt and database schema grounding
- `InventoryChatbot.Api/wwwroot/`
  - Portfolio-friendly chat interface with streaming updates

## Project Structure

```text
Inventory_assistant/
├── Inventory_assistant.sln
├── InventoryChatbot.Api/
│   ├── Program.cs
│   ├── Services/
│   ├── Configuration/
│   ├── Parsing/
│   ├── Prompts/
│   └── wwwroot/
└── InventoryChatbot.Api.Tests/
```

## Getting Started

### 1) Prerequisites

- `.NET SDK 10.0` (preview)
- One LLM provider configured:
  - Ollama local runtime, or
  - OpenAI API key, or
  - Azure OpenAI deployment

### 2) Configure Environment Variables

Set only what you need for your selected provider:

```bash
# Common
export PROVIDER=ollama
export MODEL_NAME=llama3.2
export PORT=8000

# Ollama
export OLLAMA_API_ENDPOINT=http://localhost:11434/v1
export OLLAMA_API_KEY=ollama

# OpenAI (if PROVIDER=openai)
export OPENAI_API_KEY=your_openai_key

# Azure OpenAI (if PROVIDER=azure)
export AZURE_OPENAI_ENDPOINT=https://your-resource.openai.azure.com
export AZURE_OPENAI_API_KEY=your_azure_key
export AZURE_OPENAI_DEPLOYMENT=your_deployment_name
export AZURE_OPENAI_API_VERSION=2024-02-15-preview
```

### 3) Run the Application

```bash
dotnet restore
dotnet run --project InventoryChatbot.Api
```

Open: [http://localhost:8000](http://localhost:8000)

### 4) Run Tests

```bash
dotnet test
```

## API Example

### POST `/api/chat`

Request:

```json
{
  "session_id": "portfolio-demo-1",
  "message": "How many assets by site?",
  "context": {}
}
```

Example response:

```json
{
  "natural_language_answer": "Here is the asset count by site.",
  "sql_query": "SELECT s.SiteName, COUNT(*) AS AssetCount FROM Assets a JOIN Sites s ON s.SiteId = a.SiteId WHERE a.Status <> 'Disposed' GROUP BY s.SiteName ORDER BY AssetCount DESC;",
  "token_usage": {
    "prompt_tokens": 0,
    "completion_tokens": 0,
    "total_tokens": 0
  },
  "latency_ms": 0,
  "provider": "ollama",
  "model": "llama3.2",
  "status": "ok",
  "reasoning_trace": ""
}
```

## Portfolio Notes

What this project demonstrates:

- End-to-end AI feature integration in a production-style API
- Provider-agnostic LLM design (local and cloud)
- Streaming UX for better perceived responsiveness
- Prompt engineering grounded to a business schema
- Structured logging and basic automated testing

## Roadmap

- Persist chat sessions in a database instead of memory
- Add authentication and role-based data access
- Execute generated SQL against a real database safely
- Add containerized deployment (Docker + CI)

## Author

Abdelrahman Ibrahim  
If you are reviewing this for hiring/collaboration, I would be happy to walk through architecture decisions and trade-offs.

