using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using NexusAsset.Api.Data;
using NexusAsset.Api.Models;
using Pgvector;
using Pgvector.EntityFrameworkCore;
using SmartComponents.LocalEmbeddings;
using UglyToad.PdfPig;

namespace NexusAsset.Api.Services;

public class RagService
{
    private readonly NexusDbContext _context;
    private readonly LocalEmbedder _embedder;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<RagService> _logger;

    // Chunking parameters tuned for the all-MiniLM-L6-v2 model (max 256 tokens ≈ ~200 words)
    private const int MaxChunkLength = 500;   // chars per chunk
    private const int ChunkOverlap = 50;      // overlap between chunks for context continuity
    private const int MinChunkLength = 20;    // ignore noise fragments
    private const int BatchSize = 50;         // DB save batch size to avoid memory pressure

    public RagService(NexusDbContext context, LocalEmbedder embedder, IWebHostEnvironment env, ILogger<RagService> logger)
    {
        _context = context;
        _embedder = embedder;
        _env = env;
        _logger = logger;
    }

    /// <summary>
    /// Index a document: extract text, chunk it, generate embeddings, and persist to pgvector.
    /// Designed for documents of any size (tested up to 200+ pages).
    /// </summary>
    public async Task IndexDocumentAsync(Guid documentId)
    {
        var doc = await _context.Documents.FindAsync(documentId);
        if (doc == null || doc.IndexadoRag) return;

        var filePath = Path.Combine(_env.ContentRootPath, "wwwroot", doc.UrlArmazenamento.TrimStart('/'));
        if (!File.Exists(filePath)) return;

        _logger.LogInformation("RAG: Starting indexation of document '{Title}' (ID: {Id})", doc.Titulo, doc.Id);

        int totalChunks = 0;

        if (doc.Tipo == "PDF")
        {
            totalChunks = await IndexPdfAsync(doc.Id, filePath);
        }
        else if (doc.Tipo == "TXT")
        {
            var text = await File.ReadAllTextAsync(filePath);
            var chunks = CreateChunks(text, 1);
            totalChunks = await SaveChunksBatchAsync(doc.Id, chunks);
        }

        doc.IndexadoRag = true;
        await _context.SaveChangesAsync();

        _logger.LogInformation("RAG: Finished indexing '{Title}'. Total chunks: {Count}", doc.Titulo, totalChunks);
    }

    /// <summary>
    /// Process a PDF page by page, extracting text and creating chunks.
    /// Saves in batches to keep memory usage constant regardless of document size.
    /// </summary>
    private async Task<int> IndexPdfAsync(Guid documentId, string filePath)
    {
        int totalChunks = 0;
        var pendingChunks = new List<(string Content, int Page)>();

        using var pdf = PdfDocument.Open(filePath);
        int pageCount = pdf.NumberOfPages;

        _logger.LogInformation("RAG: PDF has {PageCount} pages", pageCount);

        foreach (var page in pdf.GetPages())
        {
            var rawText = page.Text;
            if (string.IsNullOrWhiteSpace(rawText)) continue;

            // Clean the raw text: normalize whitespace but preserve sentence structure
            var cleanedText = CleanExtractedText(rawText);

            var pageChunks = CreateChunks(cleanedText, page.Number);
            pendingChunks.AddRange(pageChunks);

            // Save in batches to avoid large memory allocations
            if (pendingChunks.Count >= BatchSize)
            {
                totalChunks += await SaveChunksBatchAsync(documentId, pendingChunks);
                pendingChunks.Clear();
            }

            if (page.Number % 20 == 0)
            {
                _logger.LogInformation("RAG: Processed page {Current}/{Total}", page.Number, pageCount);
            }
        }

        // Save remaining chunks
        if (pendingChunks.Count > 0)
        {
            totalChunks += await SaveChunksBatchAsync(documentId, pendingChunks);
        }

        return totalChunks;
    }

    /// <summary>
    /// Clean raw text extracted from PDF pages.
    /// PdfPig often returns text with odd spacing and no line breaks.
    /// </summary>
    private static string CleanExtractedText(string raw)
    {
        // Replace multiple whitespace (but not newlines) with single space
        var cleaned = Regex.Replace(raw, @"[^\S\n]+", " ");
        // Collapse multiple newlines into double newline (paragraph break)
        cleaned = Regex.Replace(cleaned, @"\n{3,}", "\n\n");
        return cleaned.Trim();
    }

    /// <summary>
    /// Create semantic chunks from text using a sliding window approach.
    /// Splits first by paragraph, then by sentence, and uses fixed-size windows as fallback.
    /// This ensures each chunk is self-contained and within embedding model limits.
    /// </summary>
    private static List<(string Content, int Page)> CreateChunks(string text, int pageNumber)
    {
        var result = new List<(string Content, int Page)>();

        // 1. Split into paragraphs (double newline or period followed by newline)
        var paragraphs = Regex.Split(text, @"\n\s*\n");

        foreach (var para in paragraphs)
        {
            var trimmed = para.Trim();
            if (trimmed.Length < MinChunkLength) continue;

            if (trimmed.Length <= MaxChunkLength)
            {
                // Paragraph fits in one chunk
                result.Add((trimmed, pageNumber));
            }
            else
            {
                // Split long paragraphs by sentences
                var sentences = Regex.Split(trimmed, @"(?<=[.!?;])\s+");
                var currentChunk = new StringBuilder();

                foreach (var sentence in sentences)
                {
                    var s = sentence.Trim();
                    if (s.Length < 5) continue;

                    if (currentChunk.Length + s.Length + 1 > MaxChunkLength)
                    {
                        // Save current chunk
                        if (currentChunk.Length >= MinChunkLength)
                        {
                            result.Add((currentChunk.ToString().Trim(), pageNumber));
                        }

                        // Start new chunk with overlap (last part of previous chunk)
                        var prev = currentChunk.ToString();
                        currentChunk.Clear();
                        if (prev.Length > ChunkOverlap)
                        {
                            // Take last N chars as overlap context
                            var overlapText = prev[^ChunkOverlap..];
                            var spaceIdx = overlapText.IndexOf(' ');
                            if (spaceIdx > 0)
                                currentChunk.Append(overlapText[(spaceIdx + 1)..]);
                        }
                    }

                    if (currentChunk.Length > 0) currentChunk.Append(' ');
                    currentChunk.Append(s);
                }

                // Don't forget the last chunk
                if (currentChunk.Length >= MinChunkLength)
                {
                    result.Add((currentChunk.ToString().Trim(), pageNumber));
                }
            }
        }

        // Fallback: if no chunks were created (text has no paragraph/sentence structure),
        // use a simple fixed-size sliding window
        if (result.Count == 0 && text.Length >= MinChunkLength)
        {
            for (int i = 0; i < text.Length; i += MaxChunkLength - ChunkOverlap)
            {
                var end = Math.Min(i + MaxChunkLength, text.Length);
                var chunk = text[i..end].Trim();
                if (chunk.Length >= MinChunkLength)
                    result.Add((chunk, pageNumber));
            }
        }

        return result;
    }

    /// <summary>
    /// Save a batch of chunks: generate embeddings and persist to DB.
    /// Uses a fresh SaveChanges per batch to avoid tracking explosion on large documents.
    /// </summary>
    private async Task<int> SaveChunksBatchAsync(Guid documentId, List<(string Content, int Page)> chunks)
    {
        foreach (var (content, page) in chunks)
        {
            var embeddingValue = _embedder.Embed(content);
            var vector = new Vector(embeddingValue.Values);

            _context.DocumentChunks.Add(new DocumentChunk
            {
                Id = Guid.NewGuid(),
                DocumentId = documentId,
                Content = content,
                PageNumber = page,
                Embedding = vector
            });
        }

        await _context.SaveChangesAsync();

        // Detach saved entities to free memory for long-running indexing
        foreach (var entry in _context.ChangeTracker.Entries<DocumentChunk>().ToList())
        {
            entry.State = EntityState.Detached;
        }

        return chunks.Count;
    }

    /// <summary>
    /// Answer a question using RAG: embed the question, find nearest chunks via pgvector,
    /// then send the context + question to a local LLM (Ollama) for intelligent synthesis.
    /// </summary>
    public async Task<string> AskQuestionAsync(Guid assetId, string question)
    {
        var questionEmbedding = new Vector(_embedder.Embed(question).Values);

        // Cosine distance gives best results for semantic similarity with MiniLM
        var relevantChunks = await _context.DocumentChunks
            .Where(c => c.Document!.AssetId == assetId)
            .OrderBy(c => c.Embedding!.CosineDistance(questionEmbedding))
            .Take(5)
            .Select(c => new { c.Content, c.Document!.Titulo, c.PageNumber })
            .ToListAsync();

        if (!relevantChunks.Any())
        {
            return "Desculpe, não encontrei informações sobre isso nos manuais deste ativo.";
        }

        // Build context from retrieved chunks
        var contextBuilder = new StringBuilder();
        foreach (var chunk in relevantChunks)
        {
            contextBuilder.AppendLine($"[Fonte: {chunk.Titulo}, Página {chunk.PageNumber}]");
            contextBuilder.AppendLine(chunk.Content);
            contextBuilder.AppendLine();
        }

        // Try LLM synthesis via Ollama
        try
        {
            var llmResponse = await CallOllamaAsync(question, contextBuilder.ToString());
            if (!string.IsNullOrWhiteSpace(llmResponse))
            {
                var sb = new StringBuilder();
                sb.Append(llmResponse.Replace("\n", "<br/>"));
                sb.Append("<br/><br/><em>Fontes consultadas: ");
                var sources = relevantChunks.Select(c => $"{c.Titulo} (p. {c.PageNumber})").Distinct();
                sb.Append(string.Join(", ", sources));
                sb.Append("</em>");
                return sb.ToString();
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "RAG: Ollama LLM unavailable, falling back to raw chunks");
        }

        // Fallback: return raw chunks if Ollama is down
        var fallback = new StringBuilder();
        fallback.Append("Trechos relevantes encontrados nos manuais:");
        foreach (var chunk in relevantChunks)
        {
            fallback.Append($"<br/><br/><strong>📄 {chunk.Titulo} (p. {chunk.PageNumber})</strong>");
            fallback.Append($"<br/>{chunk.Content}");
        }
        return fallback.ToString();
    }

    /// <summary>
    /// Call Ollama's local API to synthesize a human-readable answer from retrieved context.
    /// Uses Gemma 3 4B which runs well on 4GB VRAM GPUs.
    /// </summary>
    private async Task<string> CallOllamaAsync(string question, string context)
    {
        using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(120) };

        var prompt = $@"Você é um assistente técnico especializado em manutenção industrial. 
Responda a pergunta do técnico usando APENAS as informações dos trechos de manuais fornecidos abaixo.
Regras:
- Seja direto, preciso e objetivo.
- Responda SEMPRE em português brasileiro.
- Cite a página do manual entre parênteses quando mencionar dados específicos.
- Se encontrar valores numéricos (torque, temperatura, intervalos), destaque-os.
- Se os trechos contêm informação parcialmente relevante, sintetize o que encontrou e indique o que está presente.
- Só diga que não encontrou se os trechos forem COMPLETAMENTE irrelevantes para a pergunta.

TRECHOS DOS MANUAIS TÉCNICOS:
{context}

PERGUNTA DO TÉCNICO: {question}

RESPOSTA:";

        var requestBody = new
        {
            model = "gemma3:4b",
            prompt = prompt,
            stream = false,
            options = new
            {
                temperature = 0.1,
                num_predict = 512,
                top_p = 0.9
            }
        };

        var json = System.Text.Json.JsonSerializer.Serialize(requestBody);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await httpClient.PostAsync("http://127.0.0.1:11434/api/generate", content);
        response.EnsureSuccessStatusCode();

        var responseJson = await response.Content.ReadAsStringAsync();
        using var doc = System.Text.Json.JsonDocument.Parse(responseJson);
        return doc.RootElement.GetProperty("response").GetString() ?? "";
    }
}

