using System.Text;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
using GameApi_ASM_NguyenTriThinh.Data;
using GameApi_ASM_NguyenTriThinh.DTOs;
using GameApi_ASM_NguyenTriThinh.Models;
using GameApi_ASM_NguyenTriThinh.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

// ============================================================
// PROGRAM (top-level statements - phai dung truoc namespace)
// ============================================================

var builder = WebApplication.CreateBuilder(args);

// Dang ky DbContext voi SQL Server, connection string ten Default
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

// Dang ky service, controller khong duoc dung DbContext truc tiep
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<CharacterService>();

builder.Services.AddControllers();

// Cau hinh JWT Bearer
string jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Thieu cau hinh Jwt:Key");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });
builder.Services.AddAuthorization();

// CORS: chi cho phep origin cua website Next.js
builder.Services.AddCors(options =>
{
    options.AddPolicy("GameFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:3000")
              .WithMethods("GET", "POST", "PUT", "DELETE")
              .AllowAnyHeader();
    });
});

// Swagger: 2 nhom Auth va Characters, co nut Authorize nhan JWT
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("Auth", new OpenApiInfo { Title = "Game API - Auth", Version = "v1" });
    options.SwaggerDoc("Characters", new OpenApiInfo { Title = "Game API - Characters", Version = "v1" });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "Dan token vao day, khong can go them chu Bearer",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/Auth/swagger.json", "Auth");
    options.SwaggerEndpoint("/swagger/Characters/swagger.json", "Characters");
});

app.UseHttpsRedirection();

// Thu tu bat buoc: CORS truoc Authentication va Authorization
app.UseCors("GameFrontend");

// Thu tu bat buoc: Authentication truoc Authorization
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// ============================================================
// MODELS
// ============================================================
namespace GameApi_ASM_NguyenTriThinh.Models
{
    // Bang Accounts: mot account co nhieu nhan vat
    public class Account
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string Username { get; set; } = string.Empty;

        [Required]
        [MaxLength(255)]
        public string PasswordHash { get; set; } = string.Empty;

        // Luu thoi gian UTC
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<Character> Characters { get; set; } = new List<Character>();
    }

    // Bang Characters: moi nhan vat thuoc mot account
    public class Character
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(30)]
        public string Class { get; set; } = string.Empty;

        public int Level { get; set; } = 1;

        public int Hp { get; set; } = 100;

        // Luu thoi gian UTC
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Khoa ngoai, khong cho client tu truyen len
        public int AccountId { get; set; }

        public Account? Account { get; set; }
    }
}

// ============================================================
// DTOs
// ============================================================
namespace GameApi_ASM_NguyenTriThinh.DTOs
{
    public class RegisterRequest
    {
        [Required]
        [StringLength(50, MinimumLength = 3)]
        public string Username { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 6)]
        public string Password { get; set; } = string.Empty;
    }

    public class LoginRequest
    {
        [Required]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;
    }

    public class LoginResponse
    {
        public string Token { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
    }

    // Khong tra PasswordHash ra API
    public class AccountResponse
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
    }

    public class CreateCharacterRequest
    {
        [Required]
        [StringLength(50, MinimumLength = 2)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [StringLength(30, MinimumLength = 1)]
        public string Class { get; set; } = string.Empty;
    }

    public class UpdateCharacterRequest
    {
        [Required]
        [StringLength(50, MinimumLength = 2)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [StringLength(30, MinimumLength = 1)]
        public string Class { get; set; } = string.Empty;

        // int? + Required: khong gui thi 400, khong tu dong thanh 0
        [Required]
        [Range(1, 100)]
        public int? Level { get; set; }

        [Required]
        [Range(0, 100000)]
        public int? Hp { get; set; }
    }

    public class CharacterResponse
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Class { get; set; } = string.Empty;
        public int Level { get; set; }
        public int Hp { get; set; }
        public int AccountId { get; set; }
    }
}

// ============================================================
// DATA
// ============================================================
namespace GameApi_ASM_NguyenTriThinh.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Account> Accounts => Set<Account>();
        public DbSet<Character> Characters => Set<Character>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Account>(entity =>
            {
                entity.HasKey(a => a.Id);
                entity.Property(a => a.Username).IsRequired().HasMaxLength(50);
                // Username la duy nhat
                entity.HasIndex(a => a.Username).IsUnique();
                entity.Property(a => a.PasswordHash).IsRequired().HasMaxLength(255);
                entity.Property(a => a.CreatedAt).IsRequired().HasColumnType("datetime");
            });

            modelBuilder.Entity<Character>(entity =>
            {
                entity.HasKey(c => c.Id);
                entity.Property(c => c.Name).IsRequired().HasMaxLength(50);
                entity.Property(c => c.Class).IsRequired().HasMaxLength(30);
                entity.Property(c => c.Level).HasDefaultValue(1);
                entity.Property(c => c.Hp).HasDefaultValue(100);
                entity.Property(c => c.CreatedAt).IsRequired().HasColumnType("datetime");

                // 1 account - nhieu nhan vat; xoa account thi xoa cac nhan vat
                entity.HasOne(c => c.Account)
                      .WithMany(a => a.Characters)
                      .HasForeignKey(c => c.AccountId)
                      .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}

// ============================================================
// SERVICES
// ============================================================
namespace GameApi_ASM_NguyenTriThinh.Services
{
    public class AuthService
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly PasswordHasher<Account> _passwordHasher = new PasswordHasher<Account>();

        public AuthService(AppDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        // Dang ky: kiem tra username trung, bam mat khau roi luu vao DB
        public async Task<(bool Success, string Message, AccountResponse? Account)> RegisterAsync(RegisterRequest request)
        {
            bool exists = await _context.Accounts.AnyAsync(a => a.Username == request.Username);
            if (exists)
            {
                return (false, "Username da ton tai", null);
            }

            var account = new Account
            {
                Username = request.Username,
                CreatedAt = DateTime.UtcNow
            };
            account.PasswordHash = _passwordHasher.HashPassword(account, request.Password);

            _context.Accounts.Add(account);
            await _context.SaveChangesAsync();

            var response = new AccountResponse { Id = account.Id, Username = account.Username };
            return (true, string.Empty, response);
        }

        // Dang nhap: sai username hoac mat khau deu tra null de controller tra 401
        public async Task<LoginResponse?> LoginAsync(LoginRequest request)
        {
            var account = await _context.Accounts.SingleOrDefaultAsync(a => a.Username == request.Username);
            if (account == null)
            {
                return null;
            }

            var verify = _passwordHasher.VerifyHashedPassword(account, account.PasswordHash, request.Password);
            if (verify == PasswordVerificationResult.Failed)
            {
                return null;
            }

            return new LoginResponse
            {
                Token = CreateJwtToken(account),
                Username = account.Username
            };
        }

        // Tao JWT: NameIdentifier = Id, Name = Username, han 1 ngay, HMAC SHA-256
        private string CreateJwtToken(Account account)
        {
            string key = _configuration["Jwt:Key"]
                ?? throw new InvalidOperationException("Thieu cau hinh Jwt:Key");

            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            Claim[] claims =
            {
                new Claim(ClaimTypes.NameIdentifier, account.Id.ToString()),
                new Claim(ClaimTypes.Name, account.Username)
            };

            var token = new JwtSecurityToken(
                claims: claims,
                expires: DateTime.UtcNow.AddDays(1),
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }

    public class CharacterService
    {
        private readonly AppDbContext _context;

        public CharacterService(AppDbContext context)
        {
            _context = context;
        }

        // Tao nhan vat: AccountId do controller lay tu JWT
        public async Task<CharacterResponse> CreateAsync(int accountId, CreateCharacterRequest request)
        {
            var character = new Character
            {
                Name = request.Name,
                Class = request.Class,
                Level = 1,
                Hp = 100,
                AccountId = accountId,
                CreatedAt = DateTime.UtcNow
            };

            _context.Characters.Add(character);
            await _context.SaveChangesAsync();

            return ToResponse(character);
        }

        // Sua nhan vat: chi sua duoc nhan vat cua chinh account do
        public async Task<CharacterResponse?> UpdateAsync(int accountId, int characterId, UpdateCharacterRequest request)
        {
            var character = await _context.Characters
                .FirstOrDefaultAsync(c => c.Id == characterId && c.AccountId == accountId);

            if (character == null)
            {
                return null;
            }

            character.Name = request.Name;
            character.Class = request.Class;
            character.Level = request.Level!.Value;
            character.Hp = request.Hp!.Value;

            await _context.SaveChangesAsync();

            return ToResponse(character);
        }

        // Lay danh sach nhan vat cua account hien tai (JWT)
        public async Task<List<CharacterResponse>> GetMineAsync(int accountId)
        {
            return await _context.Characters
                .Where(c => c.AccountId == accountId)
                .OrderBy(c => c.Id)
                .Select(c => new CharacterResponse
                {
                    Id = c.Id,
                    Name = c.Name,
                    Class = c.Class,
                    Level = c.Level,
                    Hp = c.Hp,
                    AccountId = c.AccountId
                })
                .ToListAsync();
        }

        // Xoa nhan vat: chi xoa duoc nhan vat cua chinh account do
        public async Task<bool> DeleteAsync(int accountId, int characterId)
        {
            var character = await _context.Characters
                .FirstOrDefaultAsync(c => c.Id == characterId && c.AccountId == accountId);

            if (character == null)
            {
                return false;
            }

            _context.Characters.Remove(character);
            await _context.SaveChangesAsync();

            return true;
        }

        private static CharacterResponse ToResponse(Character character)
        {
            return new CharacterResponse
            {
                Id = character.Id,
                Name = character.Name,
                Class = character.Class,
                Level = character.Level,
                Hp = character.Hp,
                AccountId = character.AccountId
            };
        }
    }
}

// ============================================================
// CONTROLLERS
// ============================================================
namespace GameApi_ASM_NguyenTriThinh.Controllers
{
    [ApiController]
    [Route("api/auth")]
    [Tags("Auth")]
    [ApiExplorerSettings(GroupName = "Auth")]
    public class AuthController : ControllerBase
    {
        private readonly AuthService _authService;

        public AuthController(AuthService authService)
        {
            _authService = authService;
        }

        // POST api/auth/register
        [HttpPost("register")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var result = await _authService.RegisterAsync(request);
            if (!result.Success)
            {
                return Conflict(new { message = result.Message });
            }

            return StatusCode(StatusCodes.Status201Created, result.Account);
        }

        // POST api/auth/login
        [HttpPost("login")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var result = await _authService.LoginAsync(request);
            if (result == null)
            {
                // Sai username hoac mat khau deu chung mot thong bao
                return Unauthorized(new { message = "Sai ten dang nhap hoac mat khau" });
            }

            return Ok(result);
        }
    }

    [ApiController]
    [Route("api/characters")]
    [Authorize]
    [Tags("Characters")]
    [ApiExplorerSettings(GroupName = "Characters")]
    public class CharactersController : ControllerBase
    {
        private readonly CharacterService _characterService;

        public CharactersController(CharacterService characterService)
        {
            _characterService = characterService;
        }

        // GET api/characters - danh sach nhan vat cua account hien tai
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetAll()
        {
            return await GetMine();
        }

        // DELETE api/characters/{id} - chi xoa duoc nhan vat cua chinh minh
        [HttpDelete("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(int id)
        {
            var authError = TryGetAccountId(out int accountId);
            if (authError != null)
            {
                return authError;
            }

            bool deleted = await _characterService.DeleteAsync(accountId, id);
            if (!deleted)
            {
                return NotFound(new { message = "Không tìm thấy nhân vật của bạn" });
            }

            return NoContent();
        }

        // GET api/characters/mine - danh sach nhan vat cua account hien tai
        [HttpGet("mine")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> GetMine()
        {
            var authError = TryGetAccountId(out int accountId);
            if (authError != null)
            {
                return authError;
            }

            return Ok(await _characterService.GetMineAsync(accountId));
        }

        // POST api/characters - can JWT
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Create([FromBody] CreateCharacterRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var authError = TryGetAccountId(out int accountId);
            if (authError != null)
            {
                return authError;
            }

            var result = await _characterService.CreateAsync(accountId, request);
            return StatusCode(StatusCodes.Status201Created, result);
        }

        // PUT api/characters/{id} - chi sua duoc nhan vat cua chinh minh
        [HttpPut("{id:int}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateCharacterRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var authError = TryGetAccountId(out int accountId);
            if (authError != null)
            {
                return authError;
            }

            var result = await _characterService.UpdateAsync(accountId, id, request);
            if (result == null)
            {
                return NotFound(new { message = "Khong tim thay nhan vat" });
            }

            return Ok(result);
        }

        // AccountId luon lay tu claim cua JWT, khong doc tu body
        private IActionResult? TryGetAccountId(out int accountId)
        {
            string? value = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(value, out accountId))
            {
                return null;
            }

            return Unauthorized(new { message = "Token khong hop le" });
        }
    }
}
