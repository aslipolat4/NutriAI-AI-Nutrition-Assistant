using LLama;
using LLama.Common;
using LLama.Sampling;
using Microsoft.Extensions.Configuration;

namespace NutriAI.API.Services;

public class LlamaService : IDisposable
{
    private readonly string _embeddingModelPath;
    private LLamaEmbedder? _embedder;
    private LLamaWeights? _embeddingModel;

    public LlamaService(IConfiguration configuration)
    {
        _embeddingModelPath =
            configuration["LlamaConfig:EmbeddingModelPath"]
            ?? throw new Exception("Embedding model yolu bulunamadı.");
    }

    
    public async Task<float[]> GetEmbeddingAsync(string text)
    {
        if (_embedder == null)
        {
            var embedParams = new ModelParams(_embeddingModelPath)
            {
                ContextSize = 2048,
                GpuLayerCount = 0
            };

            _embeddingModel = LLamaWeights.LoadFromFile(embedParams);
            _embedder = new LLamaEmbedder(_embeddingModel, embedParams);
        }
        const int maxChars = 3000;
    if (text.Length > maxChars)
        text = text.Substring(0, maxChars);

    var result = await _embedder.GetEmbeddings(text);
    return result[0].ToArray();
    
    }

    public void Dispose()
    {
        _embedder?.Dispose();
        _embeddingModel?.Dispose();
    }
}
