using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

public class TaskApiTests : IAsyncLifetime
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
private readonly WebApplicationFactory<Program> _rootFactory = new();
private HttpClient _client = null!;

public async Task InitializeAsync()
{
    await _connection.OpenAsync();

    var factory = _rootFactory.WithWebHostBuilder(builder =>
    {
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<TaskDbContext>>();
            services.AddDbContext<TaskDbContext>(options =>
                options.UseSqlite(_connection));
        });
    });

    _client = factory.CreateClient();

    await using var scope = factory.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();
    await db.Database.MigrateAsync();
}

public async Task DisposeAsync()
{
    _client?.Dispose();
    await _rootFactory.DisposeAsync();
    await _connection.DisposeAsync();
}

    [Fact]
    public async Task PostTask_ReturnsLocationThatCanBeOpened()
    {
        
        using var created = await _client.PostAsJsonAsync(
            "/tasks", new { title = "Изучить EF Core" });

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var location = created.Headers.Location;
        Assert.NotNull(location);

        var postedTask = await created.Content.ReadFromJsonAsync<TaskItem>();
        Assert.NotNull(postedTask);
        Assert.True(postedTask.Id > 0);
        Assert.Equal($"/tasks/{postedTask.Id}", location.ToString());

        using var fetched = await _client.GetAsync(location);

        Assert.Equal(HttpStatusCode.OK, fetched.StatusCode);
        var task = await fetched.Content.ReadFromJsonAsync<TaskItem>();
        Assert.NotNull(task);
        Assert.Equal(postedTask.Id, task.Id);
        Assert.Equal("Изучить EF Core", task.Title);
        Assert.False(task.IsCompleted);
    }

    [Fact]
    public async Task CompleteTask_MovesTaskToCompletedList()
    {
        using var created = await _client.PostAsJsonAsync(
            "/tasks", new { title = "Проверить фильтр" });

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var location = created.Headers.Location;
        Assert.NotNull(location);

        var task = await created.Content.ReadFromJsonAsync<TaskItem>();
        Assert.NotNull(task);

        var openBefore = await _client.GetFromJsonAsync<TaskItem[]>(
            "/tasks?isCompleted=false");

        Assert.NotNull(openBefore);
        Assert.Contains(openBefore, item => item.Id == task.Id);

        using var patched = await _client.PatchAsync(
            $"{location}/complete", content: null);

        Assert.Equal(HttpStatusCode.OK, patched.StatusCode);

        var openAfter = await _client.GetFromJsonAsync<TaskItem[]>(
            "/tasks?isCompleted=false");
        var completedAfter = await _client.GetFromJsonAsync<TaskItem[]>(
            "/tasks?isCompleted=true");

        Assert.NotNull(openAfter);
        Assert.NotNull(completedAfter);

        Assert.DoesNotContain(openAfter, item => item.Id == task.Id);
        Assert.Contains(completedAfter, item => item.Id == task.Id && item.IsCompleted);
    }

    [Fact]
    public async Task ReopenTask_MarksTaskAsIncomplete()
    {
        using var created =  await _client.PostAsJsonAsync(
            "/tasks", new { title = "Проверить повторное открытие" });

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var  location = created.Headers.Location;
        Assert.NotNull(location);

        using var completed = await _client.PatchAsync(
            $"{location}/complete", content: null);
        Assert.Equal(HttpStatusCode.OK, completed.StatusCode);

        var before = await _client.GetFromJsonAsync<TaskItem>(location);
        Assert.NotNull(before);
        Assert.True(before.IsCompleted);

        using var reopened = await _client.PatchAsync(
        $"{location}/reopen", content: null);
        Assert.Equal(HttpStatusCode.OK, reopened.StatusCode);

        var after = await _client.GetFromJsonAsync<TaskItem>(location);
        Assert.NotNull(after);
        Assert.False(after.IsCompleted);
    }

    [Fact]
    public async Task DeleteTask_RemovesTask()
    {
        using var created = await _client.PostAsJsonAsync(
            "/tasks", new { title = "Проверить удаление" });

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var location = created.Headers.Location;
        Assert.NotNull(location);

        var task = await created.Content.ReadFromJsonAsync<TaskItem>();
        Assert.NotNull(task);

        var openBefore = await _client.GetFromJsonAsync<TaskItem[]>(
            "/tasks?isCompleted=false");

        Assert.NotNull(openBefore);
        Assert.Contains(openBefore, item => item.Id == task.Id);

        using var deleted = await _client.DeleteAsync(location);

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        var openAfter = await _client.GetFromJsonAsync<TaskItem[]>(
            "/tasks?isCompleted=false");

        Assert.NotNull(openAfter);
        Assert.DoesNotContain(openAfter, item => item.Id == task.Id);

        using var fetched = await _client.GetAsync(location);
        Assert.Equal(HttpStatusCode.NotFound, fetched.StatusCode);
    }

    [Fact]
    public async Task PostTask_RejectsEmptyTitle_AndDoesNotSaveTask()
    {
        using var created = await _client.PostAsJsonAsync(
            "/tasks", new { title = "" });

        Assert.Equal(HttpStatusCode.BadRequest, created.StatusCode);

        using var response = await _client.GetAsync("/tasks");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var tasks = await response.Content.ReadFromJsonAsync<TaskItem[]>();
        Assert.NotNull(tasks);
        Assert.Empty(tasks);
}
}