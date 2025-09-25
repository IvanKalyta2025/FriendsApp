using Npgsql;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Строка подключения к PostgreSQL
var connectionString = "Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=mysecretpassword";

// Создание таблиц, если они не существуют
await using (var conn = new NpgsqlConnection(connectionString))
{
    await conn.OpenAsync();

    var createFriendsTableCmd = new NpgsqlCommand(@"
        CREATE TABLE IF NOT EXISTS ""Friends"" (
            ""Id"" SERIAL PRIMARY KEY,
            ""Name"" TEXT NOT NULL,
            ""PhotoUrl"" TEXT NOT NULL,
            ""car_id"" INTEGER
        );", conn);
    await createFriendsTableCmd.ExecuteNonQueryAsync();

    var createCarsTableCmd = new NpgsqlCommand(@"
        CREATE TABLE IF NOT EXISTS ""Cars"" (
            ""Id"" SERIAL PRIMARY KEY,
            ""Name"" TEXT NOT NULL,
            ""PhotoUrl"" TEXT NOT NULL,
            ""color"" TEXT NOT NULL
        );", conn);
    await createCarsTableCmd.ExecuteNonQueryAsync();
}

// Обработка статических файлов и fallback
app.UseStaticFiles();
app.MapFallbackToFile("index.html");

// Получение списка друзей
app.MapGet("/api/friends", async () =>
{
    var friends = new List<FriendDto>();

    try
    {
        await using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync();

        var cmd = new NpgsqlCommand(@"
            SELECT 
                f.""Name"" AS FriendName,
                f.""PhotoUrl"" AS FriendPhoto,
                f.""car_id"",
                c.""Name"" AS CarName,
                c.""PhotoUrl"" AS CarPhoto,
                c.""color"" AS CarColor
            FROM ""Friends"" f
            LEFT JOIN ""Cars"" c ON f.""car_id"" = c.""Id""", conn);

        await using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            friends.Add(new FriendDto
            {
                Name = reader.GetString(0),
                PhotoUrl = reader.GetString(1),
                car_id = reader.IsDBNull(2) ? 0 : reader.GetInt32(2),
                CarName = reader.IsDBNull(3) ? null : reader.GetString(3),
                CarPhotoUrl = reader.IsDBNull(4) ? null : reader.GetString(4),
                CarColor = reader.IsDBNull(5) ? null : reader.GetString(5)
            });
        }
    }
    catch (Exception ex)
    {
        return Results.Problem($"Ошибка при получении данных: {ex.Message}");
    }

    return Results.Ok(friends);
});

// Добавление нового друга
app.MapPost("/api/friends", async (Friend newFriend) =>
{
    if (newFriend == null || string.IsNullOrWhiteSpace(newFriend.Name))
        return Results.BadRequest("Имя друга не может быть пустым.");

    try
    {
        await using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync();

        var cmd = new NpgsqlCommand(@"
            INSERT INTO ""Friends"" (""Name"", ""PhotoUrl"", ""car_id"") 
            VALUES (@name, @photourl, @carid) RETURNING ""Id""", conn);

        cmd.Parameters.AddWithValue("name", newFriend.Name);
        cmd.Parameters.AddWithValue("photourl", newFriend.PhotoUrl);
        cmd.Parameters.AddWithValue("carid", newFriend.car_id);

        var result = await cmd.ExecuteScalarAsync();
        if (result != null)
            newFriend.Id = (int)result;

        return Results.Ok(newFriend);
    }
    catch (Exception ex)
    {
        return Results.Problem($"Ошибка при добавлении друга: {ex.Message}");
    }
});

// Обновление информации о друге
app.MapPut("/api/friends/{id}", async (int id, Friend updatedFriend) =>
{
    if (updatedFriend == null)
        return Results.BadRequest("Неверные данные.");

    try
    {
        await using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync();

        var cmd = new NpgsqlCommand(@"
            UPDATE ""Friends"" 
            SET ""Name"" = @name, ""PhotoUrl"" = @photourl, ""car_id"" = @carid 
            WHERE ""Id"" = @id", conn);

        cmd.Parameters.AddWithValue("name", updatedFriend.Name);
        cmd.Parameters.AddWithValue("photourl", updatedFriend.PhotoUrl);
        cmd.Parameters.AddWithValue("carid", updatedFriend.car_id);
        cmd.Parameters.AddWithValue("id", id);

        var rowsAffected = await cmd.ExecuteNonQueryAsync();

        return rowsAffected > 0
            ? Results.Ok($"Друг с ID {id} обновлен.")
            : Results.NotFound($"Друг с ID {id} не найден.");
    }
    catch (Exception ex)
    {
        return Results.Problem($"Ошибка при обновлении: {ex.Message}");
    }
});

// Удаление друга
app.MapDelete("/api/friends/{id}", async (int id) =>
{
    try
    {
        await using var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync();

        var cmd = new NpgsqlCommand(@"DELETE FROM ""Friends"" WHERE ""Id"" = @id", conn);
        cmd.Parameters.AddWithValue("id", id);

        var rowsAffected = await cmd.ExecuteNonQueryAsync();

        return rowsAffected > 0
            ? Results.Ok($"Друг с ID {id} удален.")
            : Results.NotFound($"Друг с ID {id} не найден.");
    }
    catch (Exception ex)
    {
        return Results.Problem($"Ошибка при удалении: {ex.Message}");
    }
});

app.Run();

// Модель данных
public class Friend
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string PhotoUrl { get; set; }
    public required int car_id { get; set; }
}

public class Car
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string PhotoUrl { get; set; }
    public required string color { get; set; }
}

public class FriendDto
{
    public required string Name { get; set; }
    public required string PhotoUrl { get; set; }
    public int car_id { get; set; }
    public string? CarName { get; set; }
    public string? CarPhotoUrl { get; set; }
    public string? CarColor { get; set; }
}
