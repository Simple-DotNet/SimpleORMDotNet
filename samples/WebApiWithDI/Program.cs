using SimpleORMDotNet;
using SimpleORMDotNet.Core;
using SimpleORMDotNet.Core.Migrations;
using WebApiWithDI;

var builder = WebApplication.CreateBuilder(args);

// Configure SimpleORMDotNet with dependency injection
builder.Services.AddSingleton<DbContextOptions>(sp =>
{
    return new DbContextOptionsBuilder()
        .UseConnectionString("Data Source=webapi.db")
        .UseDatabaseType(DatabaseType.Sqlite)
        .UseMigrationStrategy(MigrationStrategy.SafeMigrate)
        .ConfigureMigrations(opts =>
        {
            opts.LogSchemaChanges = true;
        })
        .Build();
});

// Register DbContext as scoped (one per request)
builder.Services.AddScoped<TodoDbContext>();

// Add services
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure middleware
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// ==================== API Endpoints ====================

// GET /todos - Get all todos
app.MapGet("/todos", async (TodoDbContext db) =>
{
    var todos = await db.Todos.ToListAsync();
    return Results.Ok(todos);
})
.WithName("GetTodos")
.WithOpenApi();

// GET /todos/{id} - Get single todo
app.MapGet("/todos/{id:int}", async (int id, TodoDbContext db) =>
{
    var todo = await db.Todos.FindAsync(id);
    return todo is not null ? Results.Ok(todo) : Results.NotFound();
})
.WithName("GetTodo")
.WithOpenApi();

// POST /todos - Create todo
app.MapPost("/todos", async (CreateTodoRequest request, TodoDbContext db) =>
{
    var todo = new Todo
    {
        Title = request.Title,
        IsCompleted = false,
        CreatedAt = DateTime.UtcNow
    };

    db.Todos.Add(todo);
    await db.SaveChangesAsync();

    return Results.Created($"/todos/{todo.Id}", todo);
})
.WithName("CreateTodo")
.WithOpenApi();

// PUT /todos/{id} - Update todo
app.MapPut("/todos/{id:int}", async (int id, UpdateTodoRequest request, TodoDbContext db) =>
{
    var todo = await db.Todos.FindAsync(id);
    if (todo is null)
    {
        return Results.NotFound();
    }

    todo.Title = request.Title ?? todo.Title;
    todo.IsCompleted = request.IsCompleted ?? todo.IsCompleted;

    db.Todos.Update(todo);
    await db.SaveChangesAsync();

    return Results.Ok(todo);
})
.WithName("UpdateTodo")
.WithOpenApi();

// DELETE /todos/{id} - Delete todo
app.MapDelete("/todos/{id:int}", async (int id, TodoDbContext db) =>
{
    var todo = await db.Todos.FindAsync(id);
    if (todo is null)
    {
        return Results.NotFound();
    }

    db.Todos.Remove(todo);
    await db.SaveChangesAsync();

    return Results.NoContent();
})
.WithName("DeleteTodo")
.WithOpenApi();

// GET /stats - Get statistics
app.MapGet("/stats", async (TodoDbContext db) =>
{
    var todos = await db.Todos.ToListAsync();
    var stats = new
    {
        Total = todos.Count,
        Completed = todos.Count(t => t.IsCompleted),
        Pending = todos.Count(t => !t.IsCompleted)
    };

    return Results.Ok(stats);
})
.WithName("GetStats")
.WithOpenApi();

app.Run();

// ==================== DTOs ====================

public record CreateTodoRequest(string Title);
public record UpdateTodoRequest(string? Title, bool? IsCompleted);
