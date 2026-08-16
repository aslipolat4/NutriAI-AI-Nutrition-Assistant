using System.Text.RegularExpressions;

namespace NutriAI.API.Services
{
    
    public static class GreetingGuard
    {
        private static readonly string[] CasualPhrases =
        {
            "naber", "selam", "selamlar", "merhaba", "merhabalar",
            "nasılsın", "nasilsin", "iyi misin", "ne haber",
            "günaydın", "gunaydin", "iyi akşamlar", "iyi geceler",
            "hey", "hi", "hello", "sa", "s.a", "eyvallah",
            "teşekkürler", "tesekkurler", "sağol", "sagol", "tamam", "ok",
            "görüşürüz", "gorusuruz", "hoşçakal", "hoscakal", "bye"
        };

      
        public static bool IsCasualOrNonFood(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return true;

            var normalized = text.Trim().ToLowerInvariant().TrimEnd('?', '!', '.', ',');

        
            if (!Regex.IsMatch(normalized, @"[a-zçğıöşü0-9]"))
                return true;

            if (normalized.Replace(" ", "").Length < 2)
                return true;

            return CasualPhrases.Any(phrase =>
                normalized == phrase ||
                (normalized.Length <= 20 && normalized.Contains(phrase)));
        }
    }
}
