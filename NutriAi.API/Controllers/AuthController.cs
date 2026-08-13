using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authentication.MicrosoftAccount;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using NutriAI.API.Data;
using NutriAI.API.Models;
using NutriAI.API.Services;
using System.Security.Claims;
using System.Text.RegularExpressions;


namespace NutriAI.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IWebHostEnvironment _env;
        private readonly JwtService _jwtService;

        // Tek constructor - üç bağımlılığı da burada alıyoruz.
        // (Önceden iki ayrı constructor vardı, hangisi kullanılırsa diğerinin
        // doldurmadığı alan null kalıyordu - bu, o riski ortadan kaldırıyor.)
        public AuthController(AppDbContext db, IWebHostEnvironment env, JwtService jwtService)
        {
            _db = db;
            _env = env;
            _jwtService = jwtService;
        }

        [HttpPost("register")]
        [EnableRateLimiting("auth")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
                return BadRequest(new AuthResponse { Success = false, Message = "Kullanıcı adı ve şifre zorunludur." });

            bool exists = await _db.Users.AnyAsync(u => u.Username == request.Username || u.Email == request.Email);
            if (exists)
                return BadRequest(new AuthResponse { Success = false, Message = "Bu kullanıcı adı veya e-posta zaten kayıtlı." });
            if (!Regex.IsMatch(request.Email, @"^[^\s@]+@[^\s@]+\.[^\s@]+$"))
                return BadRequest(new AuthResponse { Success = false, Message = "Geçerli bir e-posta adresi giriniz." });

            if (request.Password.Length < 8)
                return BadRequest(new AuthResponse { Success = false, Message = "Şifre en az 8 karakter olmalıdır." });

            var user = new User
            {
                FullName = request.FullName,
                Email = request.Email,
                Username = request.Username,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password)
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            var token = _jwtService.GenerateToken(user.Id, user.Username, user.IsAdmin);

            return Ok(new AuthResponse { Success = true, Message = "Kayıt başarılı.", FullName = user.FullName, UserId = user.Id, ProfilePhotoPath = user.ProfilePhotoPath, Token = token, IsAdmin = user.IsAdmin });
        }

        [HttpPost("login")]
        [EnableRateLimiting("auth")]

        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == request.Username);

            if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
                return BadRequest(new AuthResponse { Success = false, Message = "Kullanıcı adı veya şifre hatalı." });

            var token = _jwtService.GenerateToken(user.Id, user.Username, user.IsAdmin);

            return Ok(new AuthResponse { Success = true, Message = "Giriş başarılı.", FullName = user.FullName, UserId = user.Id, ProfilePhotoPath = user.ProfilePhotoPath, Token = token, IsAdmin = user.IsAdmin });
        }

        // Frontend'de: <a href="/api/auth/google-login">Google ile giriş yap</a>
        // (fetch DEĞİL, gerçek sayfa yönlendirmesi olmalı çünkü Google'ın kendi sayfasına gidiyoruz)
        [HttpGet("google-login")]
        public IActionResult GoogleLogin()
        {
            var redirectUrl = Url.Action(nameof(ExternalCallback), "Auth");
            var props = new AuthenticationProperties { RedirectUri = redirectUrl };
            return Challenge(props, GoogleDefaults.AuthenticationScheme);
        }

        [HttpGet("microsoft-login")]
        public IActionResult MicrosoftLogin()
        {
            var redirectUrl = Url.Action(nameof(ExternalCallback), "Auth");
            var props = new AuthenticationProperties { RedirectUri = redirectUrl };
            return Challenge(props, MicrosoftAccountDefaults.AuthenticationScheme);
        }

        // Google/Microsoft kullanıcıyı doğruladıktan sonra buraya geri döner.
        // index.html zaten ?externalLogin=1&name=...&userId=...&photo=... parametrelerini
        // okuyup localStorage'a yazacak şekilde hazır - o yüzden aynı isimlerle döndürüyoruz.
        [HttpGet("external-callback")]
        public async Task<IActionResult> ExternalCallback()
        {
            var result = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            if (!result.Succeeded || result.Principal == null)
                return Redirect("/index.html?authError=1");

            var email = result.Principal.FindFirstValue(ClaimTypes.Email);
            var name = result.Principal.FindFirstValue(ClaimTypes.Name) ?? email;

            if (string.IsNullOrWhiteSpace(email))
                return Redirect("/index.html?authError=1");

            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null)
            {
                user = new User
                {
                    FullName = name ?? email,
                    Email = email,
                    Username = await UniqueUsername(email.Split('@')[0]),
                    // OAuth ile gelen kullanıcının şifresi yok. BCrypt.Verify boş/geçersiz
                    // bir hash ile exception fırlatabildiği için rastgele, hiçbir zaman
                    // eşleşmeyecek geçerli formatlı bir hash üretip kaydediyoruz.
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString())
                };
                _db.Users.Add(user);
                await _db.SaveChangesAsync();
            }

            return Redirect(
                $"/index.html?externalLogin=1&userId={user.Id}&name={Uri.EscapeDataString(user.FullName)}&photo={Uri.EscapeDataString(user.ProfilePhotoPath ?? "")}");
        }

        [HttpPost("profile-photo/{userId:int}")]
        [RequestSizeLimit(5_000_000)]
        public async Task<IActionResult> UploadProfilePhoto(int userId, IFormFile file)
        {
            var user = await _db.Users.FindAsync(userId);
            if (user == null) return NotFound();

            if (file == null || file.Length == 0 || file.Length > 5_000_000)
                return BadRequest(new { message = "Fotoğraf en fazla 5 MB olabilir." });

            var allowed = new[] { "image/jpeg", "image/png", "image/webp" };
            if (!allowed.Contains(file.ContentType))
                return BadRequest(new { message = "Yalnızca JPEG, PNG veya WebP yükleyin." });

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (extension is not ".jpg" and not ".jpeg" and not ".png" and not ".webp")
                return BadRequest(new { message = "Geçersiz dosya uzantısı." });

            // Statik dosyalar "html" klasöründen sunuluyor, "wwwroot" değil
            var folder = Path.Combine(
                _env.ContentRootPath,
                "html",
                "uploads",
                "profiles");
            Directory.CreateDirectory(folder);

            var fileName = $"{userId}_{Guid.NewGuid():N}{extension}";
            await using var output = System.IO.File.Create(Path.Combine(folder, fileName));
            await file.CopyToAsync(output);

            user.ProfilePhotoPath = $"/uploads/profiles/{fileName}";
            await _db.SaveChangesAsync();

            return Ok(new { success = true, profilePhotoPath = user.ProfilePhotoPath });
        }

        private async Task<string> UniqueUsername(string seed)
        {
            var cleaned = new string(seed.Where(char.IsLetterOrDigit).ToArray());
            if (string.IsNullOrWhiteSpace(cleaned)) cleaned = "user";
            var candidate = cleaned;
            var number = 1;
            while (await _db.Users.AnyAsync(u => u.Username == candidate)) candidate = $"{cleaned}{number++}";
            return candidate;
        }
    }
}