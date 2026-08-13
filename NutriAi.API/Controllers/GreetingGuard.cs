using System.Text.RegularExpressions;

namespace NutriAI.API.Services
{
    /// <summary>
    /// "naber", "selam" gibi sohbet/selamlaşma ifadelerinin yanlışlıkla gıda adı
    /// olarak işlenip USDA/Gemini'ye sorulmasını (ve dolayısıyla anlamsız bir
    /// kalori sonucu üretilmesini) engellemek için kullanılan ortak kontrol.
   
    /// Hem NutriAIController (genel sohbet) hem de TrackerController /
    /// UsdaService (Fıstık'ın kalori sorgulama akışı) bunu kullanır.
    /// </summary>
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

        /// <summary>
        /// Metin, gerçek bir gıda adı yerine bir selamlama/sohbet/dolgu ifadesi
        /// gibi görünüyorsa true döner. Kısa ve tam eşleşme veya çok kısa
        /// metinlerde alt-dize eşleşmesiyle kontrol eder.
        /// </summary>
        public static bool IsCasualOrNonFood(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return true;

            var normalized = text.Trim().ToLowerInvariant().TrimEnd('?', '!', '.', ',');

            // Sadece harf/rakam/boşluk içermeyen (emoji, tek karakter vs.) gıda adı olamaz
            if (!Regex.IsMatch(normalized, @"[a-zçğıöşü0-9]"))
                return true;

            // Tek karakterlik ya da anlamsız kadar kısa girişler
            if (normalized.Replace(" ", "").Length < 2)
                return true;

            return CasualPhrases.Any(phrase =>
                normalized == phrase ||
                (normalized.Length <= 20 && normalized.Contains(phrase)));
        }
    }
}