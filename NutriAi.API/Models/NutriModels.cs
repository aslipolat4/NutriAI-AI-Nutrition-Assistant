using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace NutriAIBackend
{
    
    public class NutriAssistantConfig
    {
        [JsonPropertyName("assistantName")]
        public string AssistantName { get; set; } = "NutriAI";

        [JsonPropertyName("categories")]
        public List<IBaseCategory> Categories { get; set; } = new List<IBaseCategory>();
    }

    
    [JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
    [JsonDerivedType(typeof(SingleCategory), "single")]
    [JsonDerivedType(typeof(DiseaseGroupCategory), "group")]
    public interface IBaseCategory
    {
        string Type { get; }
        string Title { get; set; }
    }

    
    public class SingleCategory : IBaseCategory
    {
        [JsonIgnore]
        public string Type => "single";

        [JsonPropertyName("title")]
        public string Title { get; set; } = null!;

        [JsonPropertyName("sourceFile")]
        public string SourceFile { get; set; } = null!;
    }

    
    public class DiseaseGroupCategory : IBaseCategory
    {
        [JsonIgnore]
        public string Type => "group";

        [JsonPropertyName("title")]
        public string Title { get; set; } = null!;

        [JsonPropertyName("articles")]
        public List<MedicalArticle> Articles { get; set; } = new List<MedicalArticle>();
    }

    
    public class MedicalArticle
    {
        [JsonPropertyName("title")]
        public string Title { get; set; } = null!;

        [JsonPropertyName("sourceFile")]
        public string SourceFile { get; set; } = null!;

        [JsonIgnore]
        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    }
}