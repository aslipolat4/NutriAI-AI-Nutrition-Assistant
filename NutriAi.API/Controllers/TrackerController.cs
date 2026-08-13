using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NutriAI.API.Data;
using NutriAI.API.Models;
using NutriAI.API.Services;
using System.Security.Claims;

namespace NutriAI.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class TrackerController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly UsdaService _usdaService;

        public TrackerController(AppDbContext db, UsdaService usdaService)
        {
            _db = db;
            _usdaService = usdaService;
        }

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpPost("food-lookup")]
        public async Task<IActionResult> LookupFood([FromBody] FoodLookupRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.FoodName) || request.WeightGrams <= 0)
                return BadRequest(new { message = "Gıda adı ve geçerli bir gramaj gerekli." });

            if (GreetingGuard.IsCasualOrNonFood(request.FoodName))
            {
                return Ok(new
                {
                    found = false,
                    message = "Bu bir gıda adına benzemiyor  Kalori hesaplayabilmem için gerçek bir gıda adı yazmalısın (örn. \"yulaf ezmesi\")."
                });
            }

            var data = await _usdaService.GetNutritionDataAsync(request.FoodName, request.WeightGrams);

            if (data == null)
            {
                return Ok(new
                {
                    found = false,
                    message = $"'{request.FoodName}' için besin veritabanında bilgi bulamadım. Farklı bir isimle (İngilizce deneyebilirsin, örn. 'oatmeal') tekrar dener misin?"
                });
            }

            return Ok(new
            {
                found = true,
                description = data.Description,
                calories = data.Calories,
                proteinG = data.ProteinG,
                carbsG = data.CarbsG,
                fatG = data.FatG,
                sugarG = data.SugarG,
                saltG = data.SaltG
            });
        }

        [HttpGet("day")]
        public async Task<IActionResult> GetDay([FromQuery] string? date)
        {
            var userId = CurrentUserId;
            var day = ParseDateOrToday(date);

            var foodEntries = await _db.NutritionEntries
                .Where(e => e.UserId == userId && e.Date == day)
                .OrderByDescending(e => e.CreatedAt)
                .ToListAsync();

            var waterEntries = await _db.WaterEntries
                .Where(e => e.UserId == userId && e.Date == day)
                .OrderByDescending(e => e.CreatedAt)
                .ToListAsync();

            return Ok(new
            {
                date = day.ToString("yyyy-MM-dd"),
                foodEntries,
                waterEntries,
                totals = new
                {
                    calories = foodEntries.Sum(e => e.Calories),
                    proteinG = foodEntries.Sum(e => e.ProteinG),
                    carbsG = foodEntries.Sum(e => e.CarbsG),
                    fatG = foodEntries.Sum(e => e.FatG),
                    sugarG = foodEntries.Sum(e => e.SugarG),
                    saltG = foodEntries.Sum(e => e.SaltG),
                    waterMl = waterEntries.Sum(e => e.AmountMl)
                }
            });
        }

        [HttpPost("food")]
        public async Task<IActionResult> AddFood([FromBody] AddFoodEntryRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.FoodName))
                return BadRequest(new { message = "Gıda adı gerekli." });
            if (request.FoodName.Length > 200)
                return BadRequest(new { message = "Gıda adı çok uzun." });

            if (GreetingGuard.IsCasualOrNonFood(request.FoodName))
                return BadRequest(new { message = "Lütfen geçerli bir gıda adı girin." });

            if (request.Calories < 0 || request.ProteinG < 0 || request.CarbsG < 0 ||
                request.FatG < 0 || request.SugarG < 0 || request.SaltG < 0)
                return BadRequest(new { message = "Besin değerleri negatif olamaz." });
            if (request.Calories > 10000)
                return BadRequest(new { message = "Geçersiz kalori değeri." });

            var entry = new NutritionEntry
            {
                UserId = CurrentUserId,
                Date = ParseDateOrToday(request.Date),
                FoodName = request.FoodName,
                Calories = request.Calories,
                ProteinG = request.ProteinG,
                CarbsG = request.CarbsG,
                FatG = request.FatG,
                SugarG = request.SugarG,
                SaltG = request.SaltG
            };

            _db.NutritionEntries.Add(entry);
            await _db.SaveChangesAsync();

            return Ok(new { success = true, entry });
        }

        [HttpPost("water")]
        public async Task<IActionResult> AddWater([FromBody] AddWaterEntryRequest request)
        {
            if (request.AmountMl <= 0)
                return BadRequest(new { message = "Geçerli bir miktar girin." });

            var entry = new WaterEntry
            {
                UserId = CurrentUserId,
                Date = ParseDateOrToday(request.Date),
                AmountMl = request.AmountMl
            };

            _db.WaterEntries.Add(entry);
            await _db.SaveChangesAsync();

            return Ok(new { success = true, entry });
        }

        [HttpDelete("food/{id:int}")]
        public async Task<IActionResult> DeleteFood(int id)
        {
            var entry = await _db.NutritionEntries.FindAsync(id);
            if (entry == null) return NotFound();
            if (entry.UserId != CurrentUserId) return Forbid();
            _db.NutritionEntries.Remove(entry);
            await _db.SaveChangesAsync();
            return Ok(new { success = true });
        }

        [HttpDelete("water/{id:int}")]
        public async Task<IActionResult> DeleteWater(int id)
        {
            var entry = await _db.WaterEntries.FindAsync(id);
            if (entry == null) return NotFound();
            if (entry.UserId != CurrentUserId) return Forbid();
            _db.WaterEntries.Remove(entry);
            await _db.SaveChangesAsync();
            return Ok(new { success = true });
        }

        private static DateTime ParseDateOrToday(string? date)
        {
            if (!string.IsNullOrWhiteSpace(date) && DateTime.TryParse(date, out var parsed))
                return parsed.Date;
            return DateTime.Today;
        }
    }
}