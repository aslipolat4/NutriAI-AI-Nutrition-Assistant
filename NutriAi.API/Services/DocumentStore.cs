using Microsoft.EntityFrameworkCore;
using NutriAI.API.Data;
using NutriAI.API.Models;
using System.Text.Json;

namespace NutriAI.API.Services
{
    public class DocumentStore
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly LlamaService _llamaService;

        public DocumentStore(IServiceScopeFactory scopeFactory, LlamaService llamaService)
        {
            _scopeFactory = scopeFactory;
            _llamaService = llamaService;
        }

        public void AddChunks(string userId, IEnumerable<DocumentChunk> chunks)
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            foreach (var chunk in chunks)
            {
                db.StoredChunks.Add(new StoredChunk
                {
                    UserId = userId,
                    SourceFile = chunk.SourceFile,
                    Content = chunk.Content,
                    EmbeddingJson = chunk.Embedding != null ? JsonSerializer.Serialize(chunk.Embedding) : null
                });
            }

            db.SaveChanges();
        }

        public List<string> ListDocuments(string userId)
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            return db.StoredChunks
                .Where(c => c.UserId == userId)
                .Select(c => c.SourceFile)
                .Distinct()
                .ToList();
        }

        public async Task<List<(DocumentChunk chunk, double score)>> SearchWithScoresAsync(List<string> userIds, string query, int topK = 4, double minScore = 0.2)
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var relevantChunks = db.StoredChunks.Where(c => userIds.Contains(c.UserId)).ToList();
            if (relevantChunks.Count == 0) return new List<(DocumentChunk, double)>();

            var queryEmbedding = await _llamaService.GetEmbeddingAsync(query);

            var scored = new List<(DocumentChunk chunk, double score)>();

            foreach (var c in relevantChunks)
            {
                if (string.IsNullOrEmpty(c.EmbeddingJson)) continue;

                var chunkEmbedding = JsonSerializer.Deserialize<float[]>(c.EmbeddingJson);
                if (chunkEmbedding == null) continue;

                double score = CosineSimilarity(queryEmbedding, chunkEmbedding);
                scored.Add((new DocumentChunk { SourceFile = c.SourceFile, Content = c.Content, PageNumber = c.PageNumber, UserId = c.UserId }, score));
            }

            foreach (var item in scored.OrderByDescending(x => x.score).Take(5))
            {
                Console.WriteLine("SKOR: " + item.score);
                Console.WriteLine(item.chunk.Content);
                Console.WriteLine("--------------------");
            }

            return scored
                .Where(x => x.score >= minScore)
                .OrderByDescending(x => x.score)
                .Take(topK)
                .ToList();
        }
        public async Task<List<DocumentChunk>> SearchAsync(string userId, string query, int topK = 2, double minScore = 0.35)
        {
            var results = await SearchWithScoresAsync(new List<string> { userId }, query, topK, minScore);
            return results.Select(r => r.chunk).ToList();
        }

        private double CosineSimilarity(float[] a, float[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return 0;

            double dot = 0, magA = 0, magB = 0;
            for (int i = 0; i < a.Length; i++)
            {
                dot += a[i] * b[i];
                magA += a[i] * a[i];
                magB += b[i] * b[i];
            }

            if (magA == 0 || magB == 0) return 0;
            return dot / (Math.Sqrt(magA) * Math.Sqrt(magB));
        }
    }
}
