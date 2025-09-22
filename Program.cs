// using для работы с файлами и JSON
using System.IO;
using System.Text.Json;

// Остальные using-директивы, которые уже есть в вашем проекте
using System.Linq;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

// Это весь исполняемый код. Он будет проверять, есть ли файл с данными,
// и загружать его или создавать новый.
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Путь к файлу, где будут храниться данные
var dataFilePath = "friends.json";
List<Friend> friends;

// Проверяем, существует ли файл с данными
if (File.Exists(dataFilePath))
{
    // Если файл есть, загружаем данные из него
    var jsonContent = File.ReadAllText(dataFilePath);
    friends = JsonSerializer.Deserialize<List<Friend>>(jsonContent) ?? new List<Friend>();
}
else
{
    // Если файла нет, создаём начальный список друзей
    friends = new List<Friend>
    {
        new Friend { Id = 1, Name = "Иван", PhotoUrl = "https://i.pravatar.cc/150?u=ivan" },
        new Friend { Id = 2, Name = "Мария", PhotoUrl = "https://i.pravatar.cc/150?u=maria" },
        new Friend { Id = 3, Name = "Петр", PhotoUrl = "https://i.pravatar.cc/150?u=petr" },
        new Friend { Id = 4, Name = "Анна", PhotoUrl = "https://i.pravatar.cc/150?u=anna" },
        new Friend { Id = 5, Name = "Сергей", PhotoUrl = "https://i.pravatar.cc/150?u=sergey" },
        new Friend { Id = 6, Name = "Ольга", PhotoUrl = "https://i.pravatar.cc/150?u=olga" },
        new Friend { Id = 7, Name = "Дмитрий", PhotoUrl = "https://i.pravatar.cc/150?u=dmitry" },
        new Friend { Id = 8, Name = "Екатерина", PhotoUrl = "https://i.pravatar.cc/150?u=ekaterina" },
        new Friend { Id = 9, Name = "Алексей", PhotoUrl = "https://i.pravatar.cc/150?u=alexey" },
        new Friend { Id = 10, Name = "Наталья", PhotoUrl = "https://i.pravatar.cc/150?u=natalya" }
    };

    // И сразу сохраняем начальные данные в файл
    SaveFriendsToJson(friends, dataFilePath);
}

// Конфигурируем HTTP-запросы.
app.UseStaticFiles();
app.MapFallbackToFile("index.html");

app.MapGet("/api/friends", () =>
{
    return friends;
});

app.MapPost("/api/friends", async (HttpContext httpContext) =>
{
    var newFriend = await httpContext.Request.ReadFromJsonAsync<Friend>();
    
    if (newFriend == null || string.IsNullOrEmpty(newFriend.Name))
    {
        return Results.BadRequest("Имя друга не может быть пустым.");
    }
    
    newFriend.Id = friends.Count > 0 ? friends.Max(f => f.Id) + 1 : 1;
    friends.Add(newFriend);
    
    // Сохраняем изменения в файл после добавления
    SaveFriendsToJson(friends, dataFilePath);
    
    return Results.Ok($"Друг '{newFriend.Name}' добавлен с ID {newFriend.Id}.");
});

app.MapPut("/api/friends/{id}", async (int id, HttpContext httpContext) =>
{
    var friendToUpdate = friends.FirstOrDefault(f => f.Id == id);
    if (friendToUpdate == null)
    {
        return Results.NotFound($"Друг с ID '{id}' не найден.");
    }

    var updatedFriendData = await httpContext.Request.ReadFromJsonAsync<Friend>();
    if (updatedFriendData == null)
    {
        return Results.BadRequest("Неверные данные.");
    }

    friendToUpdate.Name = updatedFriendData.Name;
    friendToUpdate.PhotoUrl = updatedFriendData.PhotoUrl;
    
    // Сохраняем изменения в файл после обновления
    SaveFriendsToJson(friends, dataFilePath);
    
    return Results.Ok($"Друг с ID '{id}' обновлен.");
});

app.MapDelete("/api/friends/{id}", (int id) =>
{
    var friendToRemove = friends.FirstOrDefault(f => f.Id == id);
    if (friendToRemove == null)
    {
        return Results.NotFound($"Друг с ID '{id}' не найден.");
    }
    friends.Remove(friendToRemove);
    
    // Сохраняем изменения в файл после удаления
    SaveFriendsToJson(friends, dataFilePath);
    
    return Results.Ok($"Друг '{friendToRemove.Name}' удален.");
});

app.Run();

// Метод для сохранения списка друзей в JSON-файл
void SaveFriendsToJson(List<Friend> friendsList, string path)
{
    var jsonString = JsonSerializer.Serialize(friendsList, new JsonSerializerOptions { WriteIndented = true });
    File.WriteAllText(path, jsonString);
}

// Объявление класса Friend
public class Friend
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string PhotoUrl { get; set; }
}