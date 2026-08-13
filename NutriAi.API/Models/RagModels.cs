namespace NutriAI.API.Models
{
    public class AskRequest
    {
        public string Question { get; set; } = string.Empty;
        public string? UserId { get; set; }
        public string? GuestId { get; set; }
        public string? ConversationId { get; set; }
        public string? Persona { get; set; }
    }

    public class AskResponse
    {
        public string Answer { get; set; } = string.Empty;
        public List<string> Sources { get; set; } = new();
        public string? QuoteText { get; set; }
        public string? QuoteSourceFile { get; set; }
        public string? QuoteSourceUserId { get; set; }
        public int? QuotePageNumber { get; set; }

    }

    public class UploadResponse
    {
        public string FileName { get; set; } = string.Empty;
        public int ChunkCount { get; set; }
    }

    public class AskWithPdfRequest
    {
        public string Question { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string? GuestId { get; set; }
        public string? ConversationId { get; set; }
        public string? Persona { get; set; }
    }

    public class DocumentChunk
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string SourceFile { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public float[]? Embedding { get; set; }
        public int PageNumber { get; set; }
        public string UserId { get; set; } = string.Empty;
       
    }

    public class ScaleQuestionRequest
    {
        public string FoodName { get; set; } = string.Empty;
        public double WeightGrams { get; set; }
    }
}
