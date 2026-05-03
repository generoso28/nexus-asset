# 🏭 Nexus Asset — Gestão Inteligente de Ativos Industriais

<div align="center">

**Plataforma de gestão de ativos industriais com Gêmeo Digital e assistente IA baseado em RAG (Retrieval-Augmented Generation) com LLM local.**

[![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![Astro](https://img.shields.io/badge/Astro-5-FF5D01?logo=astro)](https://astro.build/)
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16+pgvector-336791?logo=postgresql)](https://www.postgresql.org/)
[![Ollama](https://img.shields.io/badge/Ollama-Gemma_3_4B-000?logo=ollama)](https://ollama.com/)

</div>

---

## 📋 Sobre o Projeto

O **Nexus Asset** é uma plataforma industrial que permite a gestão completa de maquinários, com funcionalidades de:

- **Gêmeo Digital** — Visualização completa do ativo com dados em tempo real
- **Gestão de Manutenção** — Registro e acompanhamento de intervenções
- **Documentação Técnica** — Upload e leitura de manuais em PDF
- **Assistente IA (RAG)** — Consulta inteligente de manuais técnicos com LLM local

## 🏗️ Arquitetura

```
┌─────────────────────────────────────────────────────────┐
│                    Frontend (Astro 5)                     │
│              SPA com fetch API + Dark Mode                │
├─────────────────────────────────────────────────────────┤
│                 Backend (.NET 10 API)                     │
│         Controllers → Services → EF Core                 │
├──────────────────┬──────────────────────────────────────┤
│   PostgreSQL 16  │        Ollama (Gemma 3 4B)            │
│   + pgvector     │        LLM Local (GPU)                │
│   Embeddings     │        Síntese de respostas           │
└──────────────────┴──────────────────────────────────────┘
```

## 🚀 Como Executar

### Pré-requisitos

- [Docker](https://www.docker.com/) (para PostgreSQL + pgvector)
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js 18+](https://nodejs.org/)
- [Ollama](https://ollama.com/) (opcional, para IA com LLM)

### 1. Banco de Dados

```bash
docker compose up -d
```

### 2. Backend (.NET)

```bash
cd backend
dotnet restore
dotnet ef database update   # Cria as tabelas (incluindo pgvector)
dotnet run                  # Inicia na porta 5262
```

### 3. Frontend (Astro)

```bash
cd frontend
npm install
npm run dev                 # Inicia na porta 4321
```

### 4. Ollama (opcional — IA com LLM)

```bash
# Instalar Ollama (https://ollama.com/download)
ollama serve &
ollama pull gemma3:4b       # Modelo recomendado (~3.3GB)
```

Sem Ollama, o assistente funciona em modo **fallback** (retorna trechos relevantes do manual sem síntese).

## 📡 API Endpoints

| Método | Rota | Descrição |
|--------|------|-----------|
| `GET` | `/api/assets` | Lista todos os ativos |
| `GET` | `/api/assets/{id}` | Detalhes de um ativo |
| `POST` | `/api/assets` | Cadastra novo ativo |
| `POST` | `/api/documents/upload` | Upload de manual (PDF/TXT) |
| `GET` | `/api/documents/asset/{id}` | Documentos de um ativo |
| `POST` | `/api/rag/index/{docId}` | Indexa documento para IA |
| `POST` | `/api/rag/ask` | Pergunta à IA sobre um ativo |
| `GET` | `/api/rag/chunks/{docId}` | Lista chunks indexados |
| `POST` | `/api/maintenance` | Registra evento de manutenção |

## 🧠 Como Funciona o RAG

1. **Upload**: O técnico sobe um manual PDF do equipamento
2. **Chunking**: O sistema extrai o texto, divide em fragmentos semânticos (~500 chars) com overlap
3. **Embedding**: Cada chunk é convertido em vetor 384D via `all-MiniLM-L6-v2`
4. **Indexação**: Vetores são salvos no PostgreSQL via extensão `pgvector`
5. **Pergunta**: O técnico faz uma pergunta em linguagem natural
6. **Busca**: `Cosine Distance` encontra os 5 chunks mais relevantes
7. **Síntese**: O Gemma 3 4B (via Ollama) formula uma resposta inteligente em PT-BR

## 🛠️ Stack Tecnológica

| Componente | Tecnologia |
|------------|-----------|
| Frontend | Astro 5 + Vanilla JS + CSS |
| Backend | .NET 10 + Entity Framework Core |
| Banco de Dados | PostgreSQL 16 + pgvector |
| Embeddings | SmartComponents.LocalEmbeddings (MiniLM) |
| LLM Local | Ollama + Gemma 3 4B |
| PDF Parser | UglyToad.PdfPig |

## 📄 Licença

Este projeto é de uso acadêmico / demonstrativo.
