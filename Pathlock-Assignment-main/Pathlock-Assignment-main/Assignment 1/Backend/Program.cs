using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Collections.Concurrent;

var builder = WebApplication.CreateBuilder(args);

// CORS for Vite dev server
const string CorsPolicyName = "DevCors";
builder.Services.AddCors(options =>
{
	options.AddPolicy(CorsPolicyName, policy =>
	{
		policy.WithOrigins("http://localhost:5173")
			.AllowAnyHeader()
			.AllowAnyMethod();
	});
});

var app = builder.Build();

app.UseCors(CorsPolicyName);

// In-memory task store
var tasks = new ConcurrentDictionary<Guid, TaskItem>();

app.MapGet("/tasks", () => tasks.Values.OrderBy(t => t.CreatedAtUtc));

app.MapPost("/tasks", async (HttpContext ctx) =>
{
	var payload = await ctx.Request.ReadFromJsonAsync<CreateTaskRequest>();
	if (payload is null || string.IsNullOrWhiteSpace(payload.Description))
	{
		return Results.BadRequest(new { message = "Description is required." });
	}
	var task = new TaskItem
	{
		Id = Guid.NewGuid(),
		Description = payload.Description.Trim(),
		IsCompleted = false,
		CreatedAtUtc = DateTime.UtcNow
	};
	tasks[task.Id] = task;
	return Results.Created($"/tasks/{task.Id}", task);
});

app.MapPut("/tasks/{id:guid}/toggle", (Guid id) =>
{
	if (!tasks.TryGetValue(id, out var task))
	{
		return Results.NotFound();
	}
	var updated = task with { IsCompleted = !task.IsCompleted };
	tasks[id] = updated;
	return Results.Ok(updated);
});

app.MapDelete("/tasks/{id:guid}", (Guid id) =>
{
	return tasks.TryRemove(id, out _)
		? Results.NoContent()
		: Results.NotFound();
});

app.Run();

record CreateTaskRequest(string Description);

record TaskItem
{
	public Guid Id { get; init; }
	public string Description { get; init; } = string.Empty;
	public bool IsCompleted { get; init; }
	public DateTime CreatedAtUtc { get; init; }
}
