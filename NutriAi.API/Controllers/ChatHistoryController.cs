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
    public class ChatHistoryController : ControllerBase
    {
        private readonly AppDbContext _db;

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        public ChatHistoryController(AppDbContext db)
        {
            _db = db;
        }

        [HttpPost("save")]
        public async Task<IActionResult> SaveMessage([FromBody] SaveMessageRequest request)
        {
            var message = new ChatMessage
            {
                UserId = CurrentUserId,
                ConversationId = request.ConversationId,
                Role = request.Role,
                Content = request.Content
            };

            _db.ChatMessages.Add(message);
            await _db.SaveChangesAsync();

            return Ok(new { success = true });
        }


        [HttpGet("conversations")]
        public async Task<IActionResult> GetConversations()
        {
            var messages = await _db.ChatMessages
                .Where(m => m.UserId == CurrentUserId)
                .OrderBy(m => m.CreatedAt)
                .ToListAsync();

            var conversations = messages
                .GroupBy(m => m.ConversationId)
                .Select(g => new
                {
                    ConversationId = g.Key,
                    FirstQuestion = g.FirstOrDefault(m => m.Role == "user")?.Content ?? "Sohbet",
                    LastMessageAt = g.Max(m => m.CreatedAt),
                    MessageCount = g.Count()
                })
                .OrderByDescending(c => c.LastMessageAt)
                .ToList();

            return Ok(conversations);
        }


        [HttpGet("conversation/{conversationId}")]
        public async Task<IActionResult> GetConversation(string conversationId)
        {
            // UserId filtresi de eklendi - conversationId'yi bilen ama o sohbetin
            // sahibi olmayan biri artık başkasının sohbetini göremez.
            var messages = await _db.ChatMessages
                .Where(m => m.ConversationId == conversationId && m.UserId == CurrentUserId)
                .OrderBy(m => m.CreatedAt)
                .ToListAsync();

            return Ok(messages);
        }
    }
}