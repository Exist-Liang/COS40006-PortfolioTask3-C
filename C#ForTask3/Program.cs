using System.ComponentModel.DataAnnotations;
using System.Collections.Concurrent;
using System.Threading; 

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseHttpsRedirection();    
app.UseSwagger();
app.UseSwaggerUI();


app.MapGet("/", () => new {
    message = "Hello from Azure (Task 3.2)",
    by = "Zhida Liang - 105205211",   
    utc = DateTime.UtcNow
});

app.MapGet("/health", () => Results.Ok("OK"));

app.MapGet("/info", () => {
    var owner = Environment.GetEnvironmentVariable("APP_OWNER") ?? "unknown";
    var course = Environment.GetEnvironmentVariable("COURSE") ?? "unset";
    return Results.Json(new { owner, course, utc = DateTime.UtcNow });
});


var store = new ConcurrentDictionary<int, TodoItem>();
var idSeq = 0;



app.MapGet("/todos", () => Results.Ok(store.Values));

app.MapGet("/todos/{id:int}", (int id) =>
    store.TryGetValue(id, out var item) ? Results.Ok(item) : Results.NotFound()
);

app.MapPost("/todos", (CreateTodo dto) =>
{
    if (string.IsNullOrWhiteSpace(dto.Title) || dto.Title.Length > 100)
        return Results.BadRequest(new { error = "Title is required and <= 100 chars." });

    var id = Interlocked.Increment(ref idSeq);
    var item = new TodoItem { Id = id, Title = dto.Title.Trim(), IsDone = false };
    store[id] = item;
    return Results.Created($"/todos/{id}", item);
});

app.MapPut("/todos/{id:int}", (int id, UpdateTodo dto) =>
{
    if (!store.TryGetValue(id, out var existing))
        return Results.NotFound();

    if (!string.IsNullOrWhiteSpace(dto.Title))
    {
        if (dto.Title!.Length > 100) return Results.BadRequest(new { error = "Title <= 100 chars." });
        existing.Title = dto.Title.Trim();
    }
    if (dto.IsDone.HasValue) existing.IsDone = dto.IsDone.Value;

    return Results.Ok(existing);
});

app.MapDelete("/todos/{id:int}", (int id) =>
    store.TryRemove(id, out _) ? Results.NoContent() : Results.NotFound()
);

app.Run();

// ！！ DTO & Model ！！
record TodoItem
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public bool IsDone { get; set; }
}

record CreateTodo([Required] string Title);
record UpdateTodo(string? Title, bool? IsDone);