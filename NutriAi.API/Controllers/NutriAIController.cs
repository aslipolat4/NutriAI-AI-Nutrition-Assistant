using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NutriAI.API.Data;
using NutriAI.API.Models;
using NutriAI.API.Services;


namespace NutriAI.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class NutriAIController : ControllerBase
    {
        private readonly LlamaService _llamaService;
        private readonly CloudAiService _cloudAiService;
        private readonly PdfService _pdfService;
        private readonly DocumentStore _documentStore;
        private readonly AppDbContext _db;
        private readonly UsdaService _usdaService;
        private readonly IWebHostEnvironment _env;

        public NutriAIController(LlamaService llamaService, CloudAiService cloudAiService, PdfService pdfService,
            DocumentStore documentStore, AppDbContext db, UsdaService usdaService, IWebHostEnvironment env)
        {
            _llamaService = llamaService;
            _cloudAiService = cloudAiService;
            _pdfService = pdfService;
            _documentStore = documentStore;
            _db = db;
            _usdaService = usdaService;
            _env = env;
        }

        // Statik dosyalar Program.cs'de "html" klasöründen sunuluyor (wwwroot DEĞİL).
        // Önceden buradaki upload metodları "wwwroot/uploads/..." yazıyordu, bu yüzden
        // yüklenen PDF'ler frontend'in beklediği /uploads/{userId}/{dosya} adresinde
        // hiç görünmüyordu. Artık ikisi tutarlı.
        private string GetUploadsRoot() => Path.Combine(_env.ContentRootPath, "html", "uploads");

        [HttpPost("ask")]
        public async Task<IActionResult> AskQuestion([FromBody] AskRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Question))
                return BadRequest("Lütfen geçerli bir soru girin.");

            try
            {
                return await AnswerWithKnowledgeBase(request.Question, request.UserId, request.GuestId, request.ConversationId, request.Persona);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = $"Yapay zeka motorunda hata oluştu: {ex.Message}" });
            }
        }

        private (string message, string image) GetTeachMeMessage()
        {
            string[] messages =
            {
                "Ups! Dürüm ve Bulut'un çalışmadığı yerden sordun! 🐾 Bu iki meraklı patili dostuna güvenilir bir kaynak yükle, hemen okuyup sana en doğru cevabı versinler.",
                "Miyav! Bu konu Dürüm ile Bulut'un henüz öğrenmediği bir şey. Onlara bir PDF öğret, hemen çalışıp sana en doğru cevabı bulsunlar!",
                "Vay canına, bu soru bizi çok meraklandırdı ama emin olamadık! Dürüm ile Bulut'a güvenilir bir kaynak yükler misin? Hemen ders çalışıp sana doğrusunu getirsinler."
            };
            string[] images = { "images/yanlıs.png", "images/real.png" };

            var random = new Random();
            return (messages[random.Next(messages.Length)], images[random.Next(images.Length)]);
        }

        [HttpPost("upload")]
        [Authorize]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(50_000_000)] // 50 MB - 900MB gereksiz büyük bir DoS yüzeyiydi
        public async Task<IActionResult> Upload(List<IFormFile> files, [FromForm] string knowledgeUserId)
        {
            if (files == null || files.Count == 0)
                return BadRequest(new { message = "Dosya yüklenmedi." });
            if (string.IsNullOrWhiteSpace(knowledgeUserId))
                return BadRequest(new { message = "Kullanıcı kimliği gerekli." });

            var results = new List<UploadResponse>();
            var userFolder = Path.Combine(GetUploadsRoot(), knowledgeUserId);
            Directory.CreateDirectory(userFolder);

            foreach (var file in files)
            {
                if (!file.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) || file.ContentType != "application/pdf")
                    continue;

                try
                {
                    var safeFileName = Path.GetFileName(file.FileName);
                    var permanentPath = Path.Combine(userFolder, safeFileName);

                    using (var stream = new FileStream(permanentPath, FileMode.Create))
                    {
                        file.CopyTo(stream);
                    }

                    List<DocumentChunk> chunks = await _pdfService.ExtractChunksAsync(permanentPath, safeFileName);

                    foreach (var chunk in chunks)
                        chunk.Embedding = await _llamaService.GetEmbeddingAsync(chunk.Content);

                    _documentStore.AddChunks(knowledgeUserId, chunks);
                    results.Add(new UploadResponse { FileName = safeFileName, ChunkCount = chunks.Count });
                }
                catch (Exception ex)
                {
                    var innerMessage = ex.InnerException?.Message ?? "İç hata yok";
                    return StatusCode(500, new { message = $"'{file.FileName}' işlenirken hata oluştu: {ex.Message} | İç hata: {innerMessage}" });
                }
            }

            return Ok(results);
        }

        // NOT: Bu uç, herkese açık paylaşılan bilgi tabanına (tüm kullanıcılar tarafından
        // sorgulanabilir) PDF ekliyor. Önceden [Authorize] yorum satırındaydı, yani
        // giriş yapmamış biri de sisteme kalıcı dosya yükleyebiliyordu. Sadece adminlerin
        // paylaşılan kütüphaneye ekleme yapabilmesi gerektiği için auth zorunlu kılındı -
        // rolünüz farklıysa (örn. ayrı bir "IsAdmin" alanı) buraya onu da ekleyebiliriz.
        [HttpPost("upload-shared")]
        [Authorize]
        [RequestSizeLimit(50_000_000)]
        public async Task<IActionResult> UploadShared(List<IFormFile> files)
        {
            var isAdminClaim = User.FindFirst("IsAdmin")?.Value;
            if (!string.Equals(isAdminClaim, "true", StringComparison.OrdinalIgnoreCase))
                return Forbid(); 

            if (files == null || files.Count == 0)
                return BadRequest(new { message = "Dosya yüklenmedi." });

            var results = new List<UploadResponse>();
            var sharedFolder = Path.Combine(GetUploadsRoot(), "shared");
            Directory.CreateDirectory(sharedFolder);

            foreach (var file in files)
            {
                if (!file.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase) ||
                    file.ContentType != "application/pdf")
                    continue;

                try
                {
                    var safeFileName = Path.GetFileName(file.FileName);
                    var permanentPath = Path.Combine(sharedFolder, safeFileName);

                    using (var stream = new FileStream(permanentPath, FileMode.Create))
                    {
                        file.CopyTo(stream);
                    }

                    var chunks = await _pdfService.ExtractChunksAsync(permanentPath, safeFileName);

                    foreach (var chunk in chunks)
                        chunk.Embedding = await _llamaService.GetEmbeddingAsync(chunk.Content);

                    _documentStore.AddChunks("shared", chunks);

                    results.Add(new UploadResponse { FileName = safeFileName, ChunkCount = chunks.Count });
                }
                catch (Exception ex)
                {
                    var innerMessage = ex.InnerException?.Message ?? "İç hata yok";
                    return StatusCode(500, new { message = $"'{file.FileName}' işlenirken hata oluştu: {ex.Message} | İç hata: {innerMessage}" });
                }
            }

            return Ok(results);
        }

        [HttpGet("documents")]
        public IActionResult ListDocuments([FromQuery] string userId)
        {
            return Ok(_documentStore.ListDocuments(userId));
        }

        [HttpPost("ask-with-pdf")]
        public async Task<IActionResult> AskWithPdf([FromBody] AskWithPdfRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Question))
                return BadRequest("Lütfen geçerli bir soru girin.");
            if (string.IsNullOrWhiteSpace(request.UserId))
                return BadRequest("Kullanıcı kimliği gerekli.");

            try
            {
                return await AnswerWithKnowledgeBase(request.Question, request.UserId, request.GuestId, request.ConversationId, request.Persona);
            }
            catch (Exception ex)
            {
                var innerMessage = ex.InnerException?.Message ?? "İç hata yok";
                return StatusCode(500, new { message = $"İşlem sırasında bir hata oluştu: {ex.Message} | İç hata: {innerMessage}" });
            }
        }

        [HttpPost("ask-with-scale")]
        public async Task<IActionResult> AskWithScale([FromBody] ScaleQuestionRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.FoodName) || request.WeightGrams <= 0)
                return BadRequest(new { message = "Gıda adı ve geçerli bir gramaj giriniz." });

            // tartıya "naber" yazılmasın diye burada da aynı koruma 
            if (GreetingGuard.IsCasualOrNonFood(request.FoodName))
                return Ok(new { answer = "Bu bir gıda adına benzemiyor  Tartıya gerçek bir gıda adı yazar mısın?" });

            try
            {
                var nutritionInfo = await _usdaService.GetNutritionSummaryAsync(request.FoodName, request.WeightGrams);

                if (nutritionInfo == null)
                    return Ok(new { answer = $"'{request.FoodName}' için besin veritabanında bilgi bulamadım. Farklı bir isimle (İngilizce deneyebilirsin, örn. 'banana') tekrar dener misin?" });

                var prompt = $"Kullanıcı '{request.FoodName}' adlı gıdayı {request.WeightGrams} gram olarak tarttı. " +
                             $"Besin değerleri:\n{nutritionInfo}\n\n" +
                             $"Bu bilgilere dayanarak, kullanıcının '{request.FoodName} yiyebilir miyim?' sorusuna " +
                             $"kısa, anlaşılır, SADECE Türkçe bir cevap ver. Karbonhidrat, şeker ve tuz miktarını belirt.";

                var answer = await _cloudAiService.AskQuestionAsync(prompt);

                return Ok(new { answer, nutritionInfo, weightGrams = request.WeightGrams });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = $"Hata oluştu: {ex.Message}" });
            }
        }

        private async Task<IActionResult> AnswerWithKnowledgeBase(string question, string? userId, string? guestId, string? conversationId, string? persona)
        {
            persona = string.IsNullOrWhiteSpace(persona) ? "durum-bulut" : persona;
            var isGuest = string.IsNullOrWhiteSpace(userId) || userId == "guest";

            if (isGuest)
            {
                guestId ??= "anonymous";
                var usage = await _db.GuestUsages.FirstOrDefaultAsync(x => x.GuestId == guestId);
                if (usage?.QuestionCount >= 3)
                    return StatusCode(StatusCodes.Status403Forbidden, new { requiresRegistration = true, message = "Ücretsiz 3 soru hakkınız doldu. Devam etmek için üye olun veya giriş yapın." });

                if (usage == null)
                {
                    usage = new GuestUsage { GuestId = guestId, QuestionCount = 1 };
                    _db.GuestUsages.Add(usage);
                }
                else { usage.QuestionCount++; usage.UpdatedAt = DateTime.UtcNow; }
                await _db.SaveChangesAsync();
            }

            // Önce ucuz/hızlı yerel kontrol: bariz bir selamlama ise AI sınıflandırma
            // çağrısını (RequiresKnowledgeBaseAsync) hiç yapmadan direkt kısa cevap ver.
            // Bariz olmayan durumlarda (örn. "kahvaltıda ne yesem" gibi konuşma diliyle
            // yazılmış gerçek sorular) AI sınıflandırmasına devam edilir.
            bool needsKnowledgeBase = GreetingGuard.IsCasualOrNonFood(question)
                ? false
                : await _cloudAiService.RequiresKnowledgeBaseAsync(question);

            if (!needsKnowledgeBase)
            {
                var casualAnswer = await _cloudAiService.AskQuestionAsync(
                    $"Kullanıcı sana '{question}' diye bir selamlama/sohbet mesajı gönderdi. Kısa, sıcak, samimi bir karşılık ver. Beslenme konusuna girme, sadece doğal bir sohbet cevabı ver.",
                    persona);

                return Ok(new AskResponse { Answer = casualAnswer, Sources = new List<string>() });
            }

            var knowledgeUserIds = isGuest
                ? new List<string> { "shared" }
                : new List<string> { userId!, "shared" };

            var retrievalQuestion = question;
            if (!isGuest && int.TryParse(userId, out var retrievalMemberId) && !string.IsNullOrWhiteSpace(conversationId))
            {
                var previousQuestion = await _db.ChatMessages
                    .Where(m => m.UserId == retrievalMemberId && m.ConversationId == conversationId && m.Role == "user")
                    .OrderByDescending(m => m.CreatedAt).Select(m => m.Content).FirstOrDefaultAsync();
                if (!string.IsNullOrWhiteSpace(previousQuestion)) retrievalQuestion = $"{previousQuestion}\nTakip sorusu: {question}";
            }

            double requiredScore = 0.15;
            var scoredChunks = await _documentStore.SearchWithScoresAsync(knowledgeUserIds, retrievalQuestion, topK: 5, minScore: requiredScore);

            if (scoredChunks.Count == 0)
            {
                var (message, image) = GetTeachMeMessage();
                return Ok(new { answer = message, needsSource = true, confusedImage = image, sources = Array.Empty<string>() });
            }

            var chunks = scoredChunks.Select(x => x.chunk).ToList();

            var history = "";
            var profile = "";
            int memberId;
            if (!isGuest && int.TryParse(userId, out memberId))
            {
                var conversation = string.IsNullOrWhiteSpace(conversationId) ? null : conversationId;
                var messages = await _db.ChatMessages.Where(m => m.UserId == memberId && (conversation == null || m.ConversationId == conversation))
                    .OrderByDescending(m => m.CreatedAt).Take(8).OrderBy(m => m.CreatedAt).ToListAsync();
                history = string.Join("\n", messages.Select(m => $"{m.Role}: {m.Content}"));
                var health = await _db.HealthInfos.FirstOrDefaultAsync(h => h.UserId == memberId);
                if (health != null)
                    profile = $"Diyabet: {health.HasDiabetes}; Hipertansiyon: {health.HasHypertension}; Çölyak: {health.HasCeliac}; Gluten duyarlılığı: {health.HasGlutenSensitivity}; Haşimato: {health.HasHashimoto}; " +
                              $"Boy: {health.HeightCm?.ToString() ?? "belirtilmemiş"} cm; Kilo: {health.WeightKg?.ToString() ?? "belirtilmemiş"} kg; Yaş: {health.Age?.ToString() ?? "belirtilmemiş"}; Notlar: {health.Notes}";
            }

            var combinedContext = string.Join("\n\n---\n\n", chunks.Select(c => c.Content));

            var answer = await _cloudAiService.AskWithContextAndHistoryAsync(combinedContext, history, profile, question, persona);

            if (!isGuest && int.TryParse(userId, out memberId))
            {
                var id = string.IsNullOrWhiteSpace(conversationId) ? Guid.NewGuid().ToString("N") : conversationId;
                _db.ChatMessages.AddRange(
                    new ChatMessage { UserId = memberId, ConversationId = id, Role = "user", Content = question },
                    new ChatMessage { UserId = memberId, ConversationId = id, Role = "ai", Content = answer });
                await _db.SaveChangesAsync();
            }

            var topChunk = scoredChunks.OrderByDescending(x => x.score).First().chunk;
            const int maxQuoteLength = 300;
            string quoteText = topChunk.Content.Length > maxQuoteLength
                ? topChunk.Content.Substring(0, maxQuoteLength) + "..."
                : topChunk.Content;

            return Ok(new AskResponse
            {
                Answer = answer,
                Sources = chunks.Select(c => c.SourceFile).Distinct().ToList(),
                QuoteText = quoteText,
                QuoteSourceFile = topChunk.SourceFile,
                QuoteSourceUserId = topChunk.UserId,
                QuotePageNumber = topChunk.PageNumber
            });
        }
    }
}