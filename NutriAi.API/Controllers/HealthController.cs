using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NutriAI.API.Data;
using NutriAI.API.Models;
using System.Security.Claims;

namespace NutriAI.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class HealthController : ControllerBase
    {
        private readonly AppDbContext _db;

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        public HealthController(AppDbContext db)
        {
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> GetHealthInfo()
        {
            var info = await _db.HealthInfos.FirstOrDefaultAsync(h => h.UserId == CurrentUserId);

            if (info == null)
            {
                return Ok(new HealthInfoRequest { UserId = CurrentUserId });
            }

            return Ok(info);
        }

        [HttpPost("save")]
        public async Task<IActionResult> SaveHealthInfo([FromBody] HealthInfoRequest request)
        {
            //  saçma değerlerin DB'ye girmesini engeller
            if (request.HeightCm is < 50 or > 260)
                return BadRequest(new { message = "Geçerli bir boy (cm) giriniz." });
            if (request.WeightKg is < 2 or > 400)
                return BadRequest(new { message = "Geçerli bir kilo (kg) giriniz." });
            if (request.Age is < 1 or > 120)
                return BadRequest(new { message = "Geçerli bir yaş giriniz." });

            var existing = await _db.HealthInfos.FirstOrDefaultAsync(h => h.UserId == CurrentUserId);

            if (existing == null)
            {
                var newInfo = new HealthInfo
                {
                    UserId = CurrentUserId,
                    HasDiabetes = request.HasDiabetes,
                    HasHypertension = request.HasHypertension,
                    HasCeliac = request.HasCeliac,
                    HasGlutenSensitivity = request.HasGlutenSensitivity,
                    HasHashimoto = request.HasHashimoto,
                    HeightCm = request.HeightCm,
                    WeightKg = request.WeightKg,
                    Age = request.Age,
                    Notes = request.Notes,
                    UpdatedAt = DateTime.UtcNow
                };
                _db.HealthInfos.Add(newInfo);
            }
            else
            {
                existing.HasDiabetes = request.HasDiabetes;
                existing.HasHypertension = request.HasHypertension;
                existing.HasCeliac = request.HasCeliac;
                existing.HasGlutenSensitivity = request.HasGlutenSensitivity;
                existing.HasHashimoto = request.HasHashimoto;
                existing.HeightCm = request.HeightCm;
                existing.WeightKg = request.WeightKg;
                existing.Age = request.Age;
                existing.Notes = request.Notes;
                existing.UpdatedAt = DateTime.UtcNow;
            }

            await _db.SaveChangesAsync();

            return Ok(new { success = true, message = "Sağlık bilgileri kaydedildi." });
        }
    }
}