using System.Text.Json;

namespace NutriAI.API.Services
{
    public class UsdaService
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;
        private readonly CloudAiService _cloudAiService;

        public UsdaService(IConfiguration configuration, HttpClient httpClient, CloudAiService cloudAiService)
        {
            _httpClient = httpClient;
            _apiKey = configuration["Usda:ApiKey"] ?? throw new Exception("USDA API key bulunamadı.");
            _cloudAiService = cloudAiService;
        }

        private async Task<string> TranslateToEnglishAsync(string foodName)
        {
            try
            {
                var prompt = $"Şu gıda adını sadece 1-3 kelimelik, en yaygın kullanılan İngilizce karşılığına çevir: \"{foodName}\". " +
                             "Sadece çeviriyi yaz, başka hiçbir açıklama, tırnak işareti veya noktalama ekleme.";

                var translated = await _cloudAiService.AskQuestionAsync(prompt);
                translated = translated.Trim().Trim('"', '.', '\n');

                return string.IsNullOrWhiteSpace(translated) ? foodName : translated;
            }
            catch
            {
                return foodName;
            }
        }

        public async Task<string?> GetNutritionSummaryAsync(string foodName, double weightGrams)
        {
            if (GreetingGuard.IsCasualOrNonFood(foodName))
                return null;

            var englishFoodName = await TranslateToEnglishAsync(foodName);
            var searchUrl = $"https://api.nal.usda.gov/fdc/v1/foods/search?query={Uri.EscapeDataString(englishFoodName)}&api_key={_apiKey}&pageSize=10";

            var response = await _httpClient.GetAsync(searchUrl);
            if (!response.IsSuccessStatusCode) return null;

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);

            if (!doc.RootElement.TryGetProperty("foods", out var foods) || foods.GetArrayLength() == 0)
                return null;

            var firstFood = foods[0];
            var description = firstFood.GetProperty("description").GetString();

            var nutrients = new List<string>();

            if (firstFood.TryGetProperty("foodNutrients", out var foodNutrients))
            {
                foreach (var nutrient in foodNutrients.EnumerateArray())
                {
                    if (!nutrient.TryGetProperty("nutrientName", out var nameEl)) continue;
                    if (!nutrient.TryGetProperty("value", out var valueEl)) continue;

                    var name = nameEl.GetString();
                    var per100g = valueEl.GetDouble();
                    var actualAmount = (per100g * weightGrams) / 100.0;

                    if (name != null && (name.Contains("Carbohydrate") || name.Contains("Sugars") ||
                                          name.Contains("Fiber") || name.Contains("Total lipid") || name.Contains("Fat, total") ||
                                          name.Contains("Protein") || name.Contains("Energy") ||
                                          name.Contains("Sodium")))
                    {
                        nutrients.Add($"{name}: {actualAmount:F1} (100g'da {per100g:F1})");
                    }
                }
            }

            return $"Gıda: {description} (aranan: {foodName})\nMiktar: {weightGrams}g\nBesin değerleri:\n{string.Join("\n", nutrients)}";
        }

     
        public async Task<NutritionData?> GetNutritionDataAsync(string foodName, double weightGrams)
        {
            if (GreetingGuard.IsCasualOrNonFood(foodName))
                return null;

            var englishFoodName = await TranslateToEnglishAsync(foodName);
            var searchUrl = $"https://api.nal.usda.gov/fdc/v1/foods/search?query={Uri.EscapeDataString(englishFoodName)}&api_key={_apiKey}&pageSize=1";

            var response = await _httpClient.GetAsync(searchUrl);
            if (!response.IsSuccessStatusCode) return null;

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);

            if (!doc.RootElement.TryGetProperty("foods", out var foods) || foods.GetArrayLength() == 0)
                return null;

            var firstFood = foods[0];
            var description = firstFood.GetProperty("description").GetString() ?? foodName;

            double calories = 0, protein = 0, carbs = 0, fat = 0, sugar = 0, sodiumMg = 0;

            if (firstFood.TryGetProperty("foodNutrients", out var foodNutrients))
            {
                foreach (var nutrient in foodNutrients.EnumerateArray())
                {
                    if (!nutrient.TryGetProperty("nutrientName", out var nameEl)) continue;
                    if (!nutrient.TryGetProperty("value", out var valueEl)) continue;

                    var name = nameEl.GetString();
                    if (name == null) continue;

                    var per100g = valueEl.GetDouble();
                    var actualAmount = (per100g * weightGrams) / 100.0;

                    if (name.Contains("Energy")) calories = actualAmount;
                    else if (name.Contains("Protein")) protein = actualAmount;
                    else if (name.Contains("Carbohydrate")) carbs = actualAmount;
                    else if (name.Contains("Total lipid") || name.Contains("Fat, total")) fat = actualAmount;
                    else if (name.Contains("Sugars")) sugar = actualAmount;
                    else if (name.Contains("Sodium")) sodiumMg = actualAmount;
                }
            }

            double saltG = sodiumMg * 2.5 / 1000.0;

            return new NutritionData
            {
                Description = description,
                Calories = Math.Round(calories, 1),
                ProteinG = Math.Round(protein, 1),
                CarbsG = Math.Round(carbs, 1),
                FatG = Math.Round(fat, 1),
                SugarG = Math.Round(sugar, 1),
                SaltG = Math.Round(saltG, 2)
            };
        }
    }

    public class NutritionData
    {
        public string Description { get; set; } = "";
        public double Calories { get; set; }
        public double ProteinG { get; set; }
        public double CarbsG { get; set; }
        public double FatG { get; set; }
        public double SugarG { get; set; }
        public double SaltG { get; set; }
    }
}