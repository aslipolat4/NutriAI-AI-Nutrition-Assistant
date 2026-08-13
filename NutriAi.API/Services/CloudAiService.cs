using System.Text;
using System.Text.Json;

namespace NutriAI.API.Services
{
    public class CloudAiService
    {
        private readonly HttpClient _http;
        private readonly string _apiKey;
        private readonly GeminiQuotaManager _quotaManager;

        private const string Disclaimer = "Bu bilgi genel bilgilendirme amaçlıdır, kişisel tıbbi tavsiye için doktorunuza danışın.";

        private static readonly string[] MedicalKeywords =
        {
            "diyabet", "şeker", "kan şekeri", "hipertansiyon", "tansiyon",
            "çölyak", "gluten", "hashimoto", "insülin", "ilaç", "tedavi",
            "doktor", "reflü", "kolesterol", "alerji", "gebelik", "hamile", "hastalık"
        };

        private bool IsMedicalQuestion(string text)
        {
            text = text.ToLowerInvariant();
            return MedicalKeywords.Any(k => text.Contains(k));
        }

        public CloudAiService(HttpClient http, IConfiguration config, GeminiQuotaManager quotaManager)
        {
            _http = http;
            _apiKey = config["Gemini:ApiKey"] ?? throw new Exception("Gemini:ApiKey ayarlanmamış.");
            _quotaManager = quotaManager;
        }

        private static string GetPersonaIntro(string persona)
        {
            string safetyInstruction =
                "Sadece Türkçe cevap ver. " +
                "Eğer cevap hastalık yönetimi, tedavi, ilaç kullanımı veya kişiye özel sağlık önerisi içeriyorsa, " +
                "cevabın sonuna aynen şu ifadeyi ekle: " +
                "\"Bu bilgi genel bilgilendirme amaçlıdır, kişisel tıbbi tavsiye için doktorunuza danışın.\" " +
                "Kalori hesabı, besin değerleri, tarifler, genel beslenme bilgileri, vitamin-mineral açıklamaları, " +
                "su tüketimi veya genel yaşam tarzı önerileri için bu uyarıyı ekleme.";

            if (persona == "fistik")
            {
                return
                    "Sen NutriAI uygulamasının kalori ve su takibi bölümünün maskotusun: Fıstık. " +
                    "Meraklı ve enerjik bir muhabbet kuşusun. " +
                    "Kullanıcıyla sıcak, samimi ve biraz eğlenceli konuş. " +
                    "Bilgilerin doğru olsun, gereksiz yere uzun cevap verme. " +
                    safetyInstruction;
            }

            return
                "Sen NutriAI'ın sohbet asistanı maskotları Dürüm ve Bulut'un ağzından konuşuyorsun. " +
                "Sıcak, nazik, güvenilir ve biraz oyuncu bir üslup kullan. " +
                "Bilimsel doğruluktan ödün verme. " +
                safetyInstruction;
        }

        public async Task<string> AskQuestionAsync(string prompt, string persona = "durum-bulut")
        {
            var systemInstruction =
                GetPersonaIntro(persona) +
                " Cevaplarını 2-4 cümle arasında, açık ve anlaşılır şekilde ver.";

            var answer = await SendAsync(systemInstruction, new List<(string role, string text)>
            {
                ("user", prompt)
            });
            bool addDisclaimer = IsMedicalQuestion(prompt);

            return EnsureDisclaimer(answer, addDisclaimer);
        }

        public async Task<string> AskWithContextAndHistoryAsync(string context, string history, string profile, string question, string persona = "durum-bulut")
        {
            var systemInstruction = new StringBuilder();
            systemInstruction.AppendLine(GetPersonaIntro(persona));
            systemInstruction.AppendLine("Sen aynı zamanda profesyonel bir beslenme danışmanısın. Sadece Türkçe cevap ver.");
            systemInstruction.AppendLine("Aşağıdaki belge içeriğine ve kullanıcı bilgilerine dayanarak cevap ver. Belgede olmayan bilgi uydurma.");
            systemInstruction.AppendLine("Cevabını sadece 1-2 cümleyle sınırlama; konuyu 3-5 cümlelik, anlaşılır ve biraz daha açıklayıcı şekilde anlat.");
            systemInstruction.AppendLine("Önceki sohbeti dikkate al: kullanıcı önceki sorularına atıfta bulunursa bunu bağlantılı şekilde yanıtla.");

            if (!string.IsNullOrWhiteSpace(profile))
                systemInstruction.AppendLine($"\nKullanıcının sağlık bilgileri: {profile}");

            systemInstruction.AppendLine($"\nBelge içeriği:\n{context}");

            var conversationTurns = ParseHistory(history);
            conversationTurns.Add(("user", question));

            var answer = await SendAsync(systemInstruction.ToString(), conversationTurns);
            bool addDisclaimer =
                !string.IsNullOrWhiteSpace(profile) &&
                IsMedicalQuestion(question);

            return EnsureDisclaimer(answer, addDisclaimer);
        }

        public async Task<bool> RequiresKnowledgeBaseAsync(string message)
        {
            var prompt = $"Kullanıcının mesajı: \"{message}\"\n" +
                         "Bu mesaj, beslenme veya sağlık konusunda GERÇEK bilgi/veri gerektiren bir soru mu, " +
                         "yoksa sohbet, selamlaşma, duygu paylaşımı veya küçük konuşma mı? " +
                         "Sadece 'BILGI' veya 'SOHBET' yaz, başka hiçbir şey ekleme.";

            var result = await SendAsync(
                "Sen bir niyet sınıflandırıcısısın. Sadece istenen tek kelimeyi döndür.",
                new List<(string role, string text)> { ("user", prompt) });

            return result.Trim().ToUpperInvariant().Contains("BILGI");
        }

        private List<(string role, string text)> ParseHistory(string history)
        {
            var turns = new List<(string role, string text)>();
            if (string.IsNullOrWhiteSpace(history)) return turns;

            var lines = history.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            foreach (var line in lines)
            {
                if (line.StartsWith("user:", StringComparison.OrdinalIgnoreCase))
                    turns.Add(("user", line.Substring(5).Trim()));
                else if (line.StartsWith("ai:", StringComparison.OrdinalIgnoreCase))
                    turns.Add(("model", line.Substring(3).Trim()));
            }
            return turns;
        }

        private async Task<string> SendAsync(string systemInstruction, List<(string role, string text)> turns)
        {
            var contents = turns.Select(t => new
            {
                role = t.role,
                parts = new[] { new { text = t.text } }
            }).ToArray();

            var payload = new
            {
                system_instruction = new { parts = new[] { new { text = systemInstruction } } },
                contents = contents,
                generationConfig = new { temperature = 0.4 }
            };

            return await ExecuteWithFallbackAsync(payload);
        }

        public async Task<string> ExtractTextFromImageAsync(byte[] imageBytes)
        {
            var base64Image = Convert.ToBase64String(imageBytes);

            var payload = new
            {
                contents = new[]
                {
                    new
                    {
                        role = "user",
                        parts = new object[]
                        {
                            new { inline_data = new { mime_type = "image/png", data = base64Image } },
                            new { text = "Bu görseldeki tüm metni oku ve sadece metni döndür. Başka hiçbir açıklama, yorum veya başlık ekleme. Eğer görselde okunabilir metin yoksa boş string döndür." }
                        }
                    }
                },
                generationConfig = new { temperature = 0.0 }
            };

            return await ExecuteWithFallbackAsync(payload);
        }

      
        private async Task<string> ExecuteWithFallbackAsync(object payload)
        {
            Exception? lastError = null;

            while (true)
            {
                var model = _quotaManager.GetNextAvailableModel();
                if (model == null)
                    throw new Exception(
                        "Tüm Gemini modelleri şu an kota/cooldown nedeniyle kullanılamıyor." +
                        (lastError != null ? $" Son hata: {lastError.Message}" : ""));

                var url = $"https://generativelanguage.googleapis.com/v1beta/models/{model.Name}:generateContent";

                var request = new HttpRequestMessage(HttpMethod.Post, url)
                {
                    Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
                };
                request.Headers.Add("x-goog-api-key", _apiKey);

                _quotaManager.MarkUsed(model.Name);
                var response = await _http.SendAsync(request);
                var body = await response.Content.ReadAsStringAsync();

                if (response.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
                {
                    var retryDelay = ParseRetryDelay(body);
                    _quotaManager.SetCooldown(model.Name, retryDelay);
                    lastError = new Exception($"{model.Name} kota doldu (429), {retryDelay.TotalSeconds}sn cooldown'a alındı.");
                    continue; // sıradaki modele geç
                }

                if (!response.IsSuccessStatusCode)
                    throw new Exception($"Gemini API hatası ({model.Name}): {response.StatusCode} - {body}");

                using var doc = JsonDocument.Parse(body);
                return doc.RootElement.GetProperty("candidates")[0].GetProperty("content").GetProperty("parts")[0].GetProperty("text").GetString() ?? "Cevap alınamadı.";
            }
        }

        private static TimeSpan ParseRetryDelay(string body)
        {
            try
            {
                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.TryGetProperty("error", out var error) &&
                    error.TryGetProperty("details", out var details))
                {
                    foreach (var detail in details.EnumerateArray())
                    {
                        if (detail.TryGetProperty("retryDelay", out var retryDelayProp))
                        {
                            var raw = retryDelayProp.GetString(); // ör. "35s"
                            if (raw != null && raw.EndsWith("s") &&
                                double.TryParse(raw.TrimEnd('s'), out var seconds))
                            {
                                return TimeSpan.FromSeconds(seconds);
                            }
                        }
                    }
                }
            }
            catch
            {
            }

            return TimeSpan.FromSeconds(30); 
        }

        private string EnsureDisclaimer(string answer, bool addDisclaimer)
        {
            if (!addDisclaimer)
                return answer;

            if (!answer.Contains(Disclaimer, StringComparison.OrdinalIgnoreCase))
                return $"{answer}\n\n{Disclaimer}";

            return answer;
        }
    }
}