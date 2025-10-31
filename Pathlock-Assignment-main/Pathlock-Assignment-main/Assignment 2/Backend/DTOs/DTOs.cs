using System.ComponentModel.DataAnnotations;

namespace Backend.DTOs;

public class RegisterRequest
{
	[Required, MinLength(3), MaxLength(50)]
	public string Username { get; set; } = string.Empty;
	[Required, MinLength(6), MaxLength(100)]
	public string Password { get; set; } = string.Empty;
}

public class LoginRequest
{
	[Required]
	public string Username { get; set; } = string.Empty;
	[Required]
	public string Password { get; set; } = string.Empty;
}

public record AuthResponse(string Token, string Username);

public class ProjectCreateDto
{
	[Required, MinLength(3), MaxLength(100)]
	public string Title { get; set; } = string.Empty;
	[MaxLength(500)]
	public string? Description { get; set; }
}

public record ProjectDto(Guid Id, string Title, string? Description, DateTime CreatedAtUtc);

public class TaskCreateDto
{
	[Required]
	public string Title { get; set; } = string.Empty;
	public DateTime? DueDateUtc { get; set; }
}

public class TaskUpdateDto
{
	[Required]
	public string Title { get; set; } = string.Empty;
	public DateTime? DueDateUtc { get; set; }
	public bool Completed { get; set; }
}

public record TaskDto(Guid Id, string Title, DateTime? DueDateUtc, bool Completed, Guid ProjectId);
