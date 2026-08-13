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
    public class FavoritesController : ControllerBase
    {
        private readonly AppDbContext _db;

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        public FavoritesController(AppDbContext db)
        {
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> GetFavorites()
        {
            var favorites = await _db.Favorites
                .Where(f => f.UserId == CurrentUserId)
                .OrderByDescending(f => f.CreatedAt)
                .ToListAsync();

            return Ok(favorites);
        }

        [HttpPost("add")]
        public async Task<IActionResult> AddFavorite([FromBody] FavoriteRequest request)
        {
            var favorite = new Favorite
            {
                UserId = CurrentUserId,
                Question = request.Question,
                Answer = request.Answer
            };

            _db.Favorites.Add(favorite);
            await _db.SaveChangesAsync();

            return Ok(new { success = true, id = favorite.Id });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteFavorite(int id)
        {
            var favorite = await _db.Favorites.FindAsync(id);
            if (favorite == null) return NotFound();
            if (favorite.UserId != CurrentUserId) return Forbid();

            _db.Favorites.Remove(favorite);
            await _db.SaveChangesAsync();

            return Ok(new { success = true });
        }
    }
}