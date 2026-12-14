using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

string databasePath = Path.Combine(builder.Environment.ContentRootPath, "tasks.db");

builder.Services.AddDbContext<TaskDbContext>(options =>
    options.UseSqlite($"Data Source={databasePath}"));

var app = builder.Build();

app.MapGet("/", () => "Hello World!");

app.MapGet("/tasks", async (bool? isCompleted, TaskDbContext db) =>
{
    var query = db.Tasks.AsNoTracking();

    // Если isCompleted имеет значение, добавь к query фильтр Where.

    if (isCompleted.HasValue)
    {
        query = query.Where(task => task.IsCompleted == isCompleted.Value);
    }

    return await query.OrderBy(task => task.Id).ToArrayAsync();
});

app.MapGet("/tasks/{id:int}", async(int  id, TaskDbContext db)  =>
{
    var task = await db.Tasks.FindAsync(id);
    if (task is null)
    {
        return Results.NotFound();
    }
    return Results.Json(task);
});



app.MapPost("/tasks", async (CreateTaskRequest request, TaskDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(request.Title))
    {
        return Results.BadRequest("Укажи название задачи.");
    }

    var task = new TaskItem
    {
        Title = request.Title.Trim(),
        Description = request.Description,
        IsCompleted = false
    };

    db.Tasks.Add(task);
    await db.SaveChangesAsync();

    return Results.Created($"/tasks/{task.Id}", task);
});

app.MapPatch("/tasks/{id:int}/complete", async (int id, TaskDbContext db) =>
{
    TaskItem? task = await db.Tasks.FindAsync(id);

    if (task is null)
    {
        return Results.NotFound();
    }

    task.IsCompleted = true;
    await db.SaveChangesAsync();

    return Results.Ok(task);
});

app.MapPatch("/tasks/{id:int}/reopen", async (int id, TaskDbContext db) =>
{
    TaskItem? task = await  db.Tasks.FindAsync(id);

    if (task is null)
    {
        return Results.NotFound();
    }

    task.IsCompleted = false;
    await db.SaveChangesAsync();

    return Results.Ok(task);
    
});

app.MapDelete("/tasks/{id:int}", async (int id, TaskDbContext db) =>
{
    int deletedCount = await db.Tasks
        .Where(task => task.Id == id)
        .ExecuteDeleteAsync();

    if (deletedCount == 0)
    {
        return Results.NotFound();
    }

    return Results.NoContent();
});

app.Run();


record CreateTaskRequest(string? Title, string? Description);

public partial class Program { }