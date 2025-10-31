using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Backend.DTOs;
using Backend.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// CORS for frontend
const string CorsPolicy = "DevCors";
builder.Services.AddCors(o =>
{
	o.AddPolicy(CorsPolicy, p => p.WithOrigins("http://localhost:5173").AllowAnyHeader().AllowAnyMethod());
});

// Database: SQLite by default; InMemory when USE_INMEMORY=true
var useInMemory = Environment.GetEnvironmentVariable("USE_INMEMORY")?.Equals("true", StringComparison.OrdinalIgnoreCase) == true;
if (useInMemory)
{
	builder.Services.AddDbContext<AppDbContext>(opt => opt.UseInMemoryDatabase("app"));
}
else
{
	builder.Services.AddDbContext<AppDbContext>(opt => opt.UseSqlite("Data Source=app.db"));
}

// JWT
var jwtSecret = Environment.GetEnvironmentVariable("JWT_SECRET") ?? "dev_secret_change_me_please";
var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
	.AddJwtBearer(options =>
	{
		options.TokenValidationParameters = new TokenValidationParameters
		{
			ValidateIssuer = false,
			ValidateAudience = false,
			ValidateIssuerSigningKey = true,
			IssuerSigningKey = signingKey,
			ClockSkew = TimeSpan.Zero
		};
	});

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseCors(CorsPolicy);
app.UseAuthentication();
app.UseAuthorization();

// Ensure DB
using (var scope = app.Services.CreateScope())
{
	var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
	db.Database.EnsureCreated();
}

var api = app.MapGroup("/api/v1");

// Auth endpoints
api.MapPost("/auth/register", async (AppDbContext db, RegisterRequest req) =>
{
	if (!MiniValidator.TryValidate(req, out var errors)) return Results.ValidationProblem(errors);
	var exists = await db.Users.AnyAsync(u => u.Username == req.Username);
	if (exists) return Results.Conflict(new { message = "Username already exists" });
	CreatePasswordHash(req.Password, out var hash, out var salt);
	var user = new User { Username = req.Username, PasswordHash = hash, PasswordSalt = salt };
	db.Users.Add(user);
	await db.SaveChangesAsync();
	var token = GenerateJwt(user, signingKey);
	return Results.Ok(new AuthResponse(token, user.Username));
});

api.MapPost("/auth/login", async (AppDbContext db, LoginRequest req) =>
{
	if (!MiniValidator.TryValidate(req, out var errors)) return Results.ValidationProblem(errors);
	var user = await db.Users.FirstOrDefaultAsync(u => u.Username == req.Username);
	if (user is null) return Results.Unauthorized();
	if (!VerifyPassword(req.Password, user.PasswordHash, user.PasswordSalt)) return Results.Unauthorized();
	var token = GenerateJwt(user, signingKey);
	return Results.Ok(new AuthResponse(token, user.Username));
});

// Projects endpoints (authorized)
var projects = api.MapGroup("/projects").RequireAuthorization();

projects.MapGet("/", async (AppDbContext db, ClaimsPrincipal user) =>
{
	var userId = GetUserId(user);
	var list = await db.Projects.Where(p => p.OwnerId == userId)
		.OrderByDescending(p => p.CreatedAtUtc)
		.Select(p => new ProjectDto(p.Id, p.Title, p.Description, p.CreatedAtUtc))
		.ToListAsync();
	return Results.Ok(list);
});

projects.MapPost("/", async (AppDbContext db, ClaimsPrincipal user, ProjectCreateDto dto) =>
{
	if (!MiniValidator.TryValidate(dto, out var errors)) return Results.ValidationProblem(errors);
	var proj = new Project { Title = dto.Title.Trim(), Description = dto.Description?.Trim(), OwnerId = GetUserId(user) };
	db.Projects.Add(proj);
	await db.SaveChangesAsync();
	return Results.Created($"/api/v1/projects/{proj.Id}", new ProjectDto(proj.Id, proj.Title, proj.Description, proj.CreatedAtUtc));
});

projects.MapDelete("/{id:guid}", async (AppDbContext db, ClaimsPrincipal user, Guid id) =>
{
	var ownerId = GetUserId(user);
	var proj = await db.Projects.FirstOrDefaultAsync(p => p.Id == id && p.OwnerId == ownerId);
	if (proj is null) return Results.NotFound();
	db.Projects.Remove(proj);
	await db.SaveChangesAsync();
	return Results.NoContent();
});

// Tasks
projects.MapGet("/{id:guid}/tasks", async (AppDbContext db, ClaimsPrincipal user, Guid id) =>
{
	var ownerId = GetUserId(user);
	var allowed = await db.Projects.AnyAsync(p => p.Id == id && p.OwnerId == ownerId);
	if (!allowed) return Results.NotFound();
	var tasks = await db.Tasks.Where(t => t.ProjectId == id)
		.OrderBy(t => t.DueDateUtc ?? DateTime.MaxValue)
		.Select(t => new TaskDto(t.Id, t.Title, t.DueDateUtc, t.Completed, t.ProjectId))
		.ToListAsync();
	return Results.Ok(tasks);
});

projects.MapPost("/{id:guid}/tasks", async (AppDbContext db, ClaimsPrincipal user, Guid id, TaskCreateDto dto) =>
{
	if (!MiniValidator.TryValidate(dto, out var errors)) return Results.ValidationProblem(errors);
	var ownerId = GetUserId(user);
	var allowed = await db.Projects.AnyAsync(p => p.Id == id && p.OwnerId == ownerId);
	if (!allowed) return Results.NotFound();
	var task = new TaskItem { ProjectId = id, Title = dto.Title.Trim(), DueDateUtc = dto.DueDateUtc, Completed = false };
	db.Tasks.Add(task);
	await db.SaveChangesAsync();
	return Results.Created($"/api/v1/projects/{id}/tasks/{task.Id}", new TaskDto(task.Id, task.Title, task.DueDateUtc, task.Completed, task.ProjectId));
});

projects.MapPut("/{id:guid}/tasks/{taskId:guid}", async (AppDbContext db, ClaimsPrincipal user, Guid id, Guid taskId, TaskUpdateDto dto) =>
{
	if (!MiniValidator.TryValidate(dto, out var errors)) return Results.ValidationProblem(errors);
	var ownerId = GetUserId(user);
	var task = await db.Tasks.Include(t => t.Project).FirstOrDefaultAsync(t => t.Id == taskId && t.ProjectId == id);
	if (task is null || task.Project?.OwnerId != ownerId) return Results.NotFound();
	task.Title = dto.Title.Trim();
	task.DueDateUtc = dto.DueDateUtc;
	task.Completed = dto.Completed;
	await db.SaveChangesAsync();
	return Results.Ok(new TaskDto(task.Id, task.Title, task.DueDateUtc, task.Completed, task.ProjectId));
});

projects.MapDelete("/{id:guid}/tasks/{taskId:guid}", async (AppDbContext db, ClaimsPrincipal user, Guid id, Guid taskId) =>
{
	var ownerId = GetUserId(user);
	var task = await db.Tasks.Include(t => t.Project).FirstOrDefaultAsync(t => t.Id == taskId && t.ProjectId == id);
	if (task is null || task.Project?.OwnerId != ownerId) return Results.NotFound();
	db.Tasks.Remove(task);
	await db.SaveChangesAsync();
	return Results.NoContent();
});

// Smart Scheduler: naive earliest due first; if no due dates, assign sequential days from today
projects.MapPost("/{projectId:guid}/schedule", async (AppDbContext db, ClaimsPrincipal user, Guid projectId) =>
{
	var ownerId = GetUserId(user);
	var proj = await db.Projects.Include(p => p.Tasks).FirstOrDefaultAsync(p => p.Id == projectId && p.OwnerId == ownerId);
	if (proj is null) return Results.NotFound();
	var tasks = proj.Tasks.OrderBy(t => t.DueDateUtc ?? DateTime.MaxValue).ToList();
	var now = DateTime.UtcNow.Date;
	int offset = 0;
	foreach (var t in tasks)
	{
		if (t.DueDateUtc is null)
		{
			t.DueDateUtc = now.AddDays(offset);
			offset++;
		}
	}
	await db.SaveChangesAsync();
	var dto = tasks.Select(t => new TaskDto(t.Id, t.Title, t.DueDateUtc, t.Completed, t.ProjectId));
	return Results.Ok(dto);
});

app.Run();

static Guid GetUserId(ClaimsPrincipal user)
{
	var sub = user.FindFirstValue(ClaimTypes.NameIdentifier);
	return Guid.Parse(sub);
}

static string GenerateJwt(User user, SymmetricSecurityKey key)
{
	var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
	var claims = new[]
	{
		new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
		new Claim(ClaimTypes.Name, user.Username)
	};
	var token = new JwtSecurityToken(
		claims: claims,
		expires: DateTime.UtcNow.AddHours(12),
		signingCredentials: creds
	);
	return new JwtSecurityTokenHandler().WriteToken(token);
}

static void CreatePasswordHash(string password, out byte[] hash, out byte[] salt)
{
	using var hmac = new HMACSHA256();
	salt = hmac.Key;
	hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(password));
}

static bool VerifyPassword(string password, byte[] hash, byte[] salt)
{
	using var hmac = new HMACSHA256(salt);
	var computed = hmac.ComputeHash(Encoding.UTF8.GetBytes(password));
	return CryptographicOperations.FixedTimeEquals(computed, hash);
}

class AppDbContext : DbContext
{
	public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
	public DbSet<User> Users => Set<User>();
	public DbSet<Project> Projects => Set<Project>();
	public DbSet<TaskItem> Tasks => Set<TaskItem>();
	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		modelBuilder.Entity<User>().HasIndex(u => u.Username).IsUnique();
		modelBuilder.Entity<Project>()
			.HasOne(p => p.Owner)
			.WithMany(u => u.Projects)
			.HasForeignKey(p => p.OwnerId)
			.OnDelete(DeleteBehavior.Cascade);
		modelBuilder.Entity<TaskItem>()
			.HasOne(t => t.Project)
			.WithMany(p => p.Tasks)
			.HasForeignKey(t => t.ProjectId)
			.OnDelete(DeleteBehavior.Cascade);
	}
}

// Minimal validation helper (avoids MVC)
static class MiniValidator
{
	public static bool TryValidate(object obj, out Dictionary<string, string[]> errors)
	{
		var ctx = new ValidationContext(obj);
		var results = new List<ValidationResult>();
		var valid = Validator.TryValidateObject(obj, ctx, results, true);
		errors = results
			.GroupBy(r => r.MemberNames.FirstOrDefault() ?? string.Empty)
			.ToDictionary(g => g.Key, g => g.Select(r => r.ErrorMessage ?? "Invalid").ToArray());
		return valid;
	}
}
