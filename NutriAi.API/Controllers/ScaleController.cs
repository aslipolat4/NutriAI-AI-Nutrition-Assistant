using Microsoft.AspNetCore.Mvc;

namespace NutriAi.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ScaleController : ControllerBase
    {
        private static long _latestRaw = 0;

        // ESP32 buraya RAW değerini gönderiyor
        [HttpPost("weight")]
        public IActionResult ReceiveWeight([FromBody] ScaleData data)
        {
            _latestRaw = data.Raw;

            Console.WriteLine($"ESP32 RAW: {_latestRaw}");

            return Ok(new
            {
                success = true,
                raw = _latestRaw
            });
        }

        // JavaScript buradan son RAW değerini alacak
        [HttpGet("weight")]
        public IActionResult GetWeight()
        {
            return Ok(new
            {
                raw = _latestRaw
            });
        }
    }

    public class ScaleData
    {
        public long Raw { get; set; }
    }
}