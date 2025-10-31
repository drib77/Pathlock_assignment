using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Backend.Models;

public class User
{
	[Key]
	public Guid Id { get; set; } = Guid.NewGuid();

	[Required, MinLength(3), MaxLength(50)]
	public string Username { get; set; } = string.Empty;

	[Required]
	public byte[] PasswordHash { get; set; } = Array.Empty<byte>();

	[Required]
	public byte[] PasswordSalt { get; set; } = Array.Empty<byte>();

	public List<Project> Projects { get; set; } = new();
}

public class Project
{
	[Key]
	public Guid Id { get; set; } = Guid.NewGuid();
	[Required, MinLength(3), MaxLength(100)]
	public string Title { get; set; } = string.Empty;
	[MaxLength(500)]
	public string? Description { get; set; }
	public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

	[Required]
	public Guid OwnerId { get; set; }
	[ForeignKey(nameof(OwnerId))]
	public User? Owner { get; set; }

	public List<TaskItem> Tasks { get; set; } = new();
}

public class TaskItem
{
	[Key]
	public Guid Id { get; set; } = Guid.NewGuid();
	[Required]
	public string Title { get; set; } = string.Empty;
	public DateTime? DueDateUtc { get; set; }
	public bool Completed { get; set; }

	[Required]
	public Guid ProjectId { get; set; }
	[ForeignKey(nameof(ProjectId))]
	public Project? Project { get; set; }
}
