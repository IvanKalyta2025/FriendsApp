using Npgsql;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Строка подключения к PostgreSQL
var connectionString = "Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=mysecretpassword";

// Автоматическое создание таблицы, если она не существует
await using (var conn = new NpgsqlConnection(connectionString))
{
    await conn.OpenAsync();
    var createTableCmd = new NpgsqlCommand(@"
        CREATE TABLE IF NOT EXISTS ""Friends"" (
            ""Id"" SERIAL PRIMARY KEY,
            ""Name"" TEXT NOT NULL,
            ""PhotoUrl"" TEXT NOT NULL
        );", conn);
    await createTableCmd.ExecuteNonQueryAsync();
}

// Обработка статических файлов и fallback
app.UseStaticFiles();
app.MapFallbackToFile("index.html");




app.MapGet("/api/friends", async () =>
{
    var friends = new List<FriendDto>();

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
            car_id = reader.GetInt32(2),
            CarName = reader.IsDBNull(3) ? null : reader.GetString(3),
            CarPhotoUrl = reader.IsDBNull(4) ? null : reader.GetString(4),
            CarColor = reader.IsDBNull(5) ? null : reader.GetString(5)
        });
    }

    return friends;
});

// // Получение списка друзей
// app.MapGet("/api/friends", async () =>
// {
//     var friends = new List<FriendDto>();

//     await using var conn = new NpgsqlConnection(connectionString);
//     await conn.OpenAsync();

//     var cmdFriends = new NpgsqlCommand(@"SELECT ""Name"", ""PhotoUrl"", ""car_id"" FROM ""Friends""", conn);
//     await using var readerFriends = await cmdFriends.ExecuteReaderAsync();

//     while (await readerFriends.ReadAsync())
//     {
//         var friendName = readerFriends.GetString(0);
//         var friendPhotoUrl = readerFriends.GetString(1);
//         var carId = readerFriends.GetInt32(2);

//         // Закрываем reader перед новым запросом
//         readerFriends.Close();

//         var cmdCars = new NpgsqlCommand(@"SELECT ""Name"", ""PhotoUrl"", ""color"" FROM ""Cars"" WHERE ""Id"" = @carId", conn);
//         cmdCars.Parameters.AddWithValue("carId", carId);

//         await using var readerCars = await cmdCars.ExecuteReaderAsync();

//         string carName = "", carPhotoUrl = "", carColor = "";

//         if (await readerCars.ReadAsync())
//         {
//             carName = readerCars.GetString(0);
//             carPhotoUrl = readerCars.GetString(1);
//             carColor = readerCars.GetString(2);
//         }


//         friends.Add(new FriendDto
//         {
//             Name = friendName,
//             PhotoUrl = friendPhotoUrl,
//             car_id = carId,
//             CarName = carName,
//             CarPhotoUrl = carPhotoUrl,
//         });

//         // Возобновляем чтение следующего друга
//         await readerFriends.ReadAsync();
//     }

//     return friends;
// });


// Добавление нового друга
app.MapPost("/api/friends", async (Friend newFriend) =>
{
    if (newFriend == null || string.IsNullOrWhiteSpace(newFriend.Name))
        return Results.BadRequest("Имя друга не может быть пустым.");

    await using var conn = new NpgsqlConnection(connectionString);
    await conn.OpenAsync();

    var cmd = new NpgsqlCommand(@"
        INSERT INTO ""Friends"" (""Name"", ""PhotoUrl"") 
        VALUES (@name, @photourl) RETURNING ""Id""", conn);

    cmd.Parameters.AddWithValue("name", newFriend.Name);
    cmd.Parameters.AddWithValue("photourl", newFriend.PhotoUrl);

    var result = await cmd.ExecuteScalarAsync();
    if (result != null)
        newFriend.Id = (int)result;

    return Results.Ok(newFriend);
});

// Обновление информации о друге
app.MapPut("/api/friends/{id}", async (int id, Friend updatedFriend) =>
{
    if (updatedFriend == null)
        return Results.BadRequest("Неверные данные.");

    await using var conn = new NpgsqlConnection(connectionString);
    await conn.OpenAsync();

    var cmd = new NpgsqlCommand(@"
        UPDATE ""Friends"" 
        SET ""Name"" = @name, ""PhotoUrl"" = @photourl 
        WHERE ""Id"" = @id", conn);

    cmd.Parameters.AddWithValue("name", updatedFriend.Name);
    cmd.Parameters.AddWithValue("photourl", updatedFriend.PhotoUrl);
    cmd.Parameters.AddWithValue("id", id);

    var rowsAffected = await cmd.ExecuteNonQueryAsync();

    return rowsAffected > 0
        ? Results.Ok($"Друг с ID {id} обновлен.")
        : Results.NotFound($"Друг с ID {id} не найден.");
});

// Удаление друга
app.MapDelete("/api/friends/{id}", async (int id) =>
{
    await using var conn = new NpgsqlConnection(connectionString);
    await conn.OpenAsync();

    var cmd = new NpgsqlCommand(@"DELETE FROM ""Friends"" WHERE ""Id"" = @id", conn);
    cmd.Parameters.AddWithValue("id", id);

    var rowsAffected = await cmd.ExecuteNonQueryAsync();

    return rowsAffected > 0
        ? Results.Ok($"Друг с ID {id} удален.")
        : Results.NotFound($"Друг с ID {id} не найден.");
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


