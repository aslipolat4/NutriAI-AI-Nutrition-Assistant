using System.ComponentModel.DataAnnotations;

namespace NutriAI.API.Models
{
    public class User
    {
        public int Id { get; set; }

        [Required]
        public string FullName { get; set; } = string.Empty;

        [Required]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        public string? ProfilePhotoPath { get; set; }
        public string? ExternalProvider { get; set; }
        public string? ExternalProviderId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool IsAdmin { get; set; } = false;
    }

    public class RegisterRequest
    {
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class LoginRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class AuthResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? FullName { get; set; }
        public int? UserId { get; set; }
        public string? ProfilePhotoPath { get; set; }
        public string? Token { get; set; }   

        public bool IsAdmin { get; set; }
    }


    public class HealthInfo
    {
        public int Id { get; set; }
        public int UserId { get; set; }

        public bool HasDiabetes { get; set; }
        public bool HasHypertension { get; set; }
        public bool HasCeliac { get; set; }
        public bool HasGlutenSensitivity { get; set; }
        public bool HasHashimoto { get; set; }

        public double? HeightCm { get; set; }
        public double? WeightKg { get; set; }
        public int? Age { get; set; }

        public string Notes { get; set; } = string.Empty;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    public class HealthInfoRequest
    {
        public int UserId { get; set; }

        public bool HasDiabetes { get; set; }
        public bool HasHypertension { get; set; }
        public bool HasCeliac { get; set; }
        public bool HasGlutenSensitivity { get; set; }
        public bool HasHashimoto { get; set; }

        public double? HeightCm { get; set; }
        public double? WeightKg { get; set; }
        public int? Age { get; set; }

        public string Notes { get; set; } = string.Empty;
    }

    public class Favorite
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string Question { get; set; } = string.Empty;
        public string Answer { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class FavoriteRequest
    {
        public int UserId { get; set; }
        public string Question { get; set; } = string.Empty;
        public string Answer { get; set; } = string.Empty;
    }

    public class StoredChunk
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string SourceFile { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public string? EmbeddingJson { get; set; }
        public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
        public int PageNumber { get; set; }
        
    }

    public class ChatMessage
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string ConversationId { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty; // "user" veya "ai"
        public string Content { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public class GuestUsage
    {
        public int Id { get; set; }
        public string GuestId { get; set; } = string.Empty;
        public int QuestionCount { get; set; }
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }

    public class SaveMessageRequest
    {
        public int UserId { get; set; }
        public string ConversationId { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
    }

  

}
