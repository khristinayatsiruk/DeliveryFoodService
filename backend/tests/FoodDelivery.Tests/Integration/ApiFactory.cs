using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FoodDelivery.Application.Common.Abstractions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;

namespace FoodDelivery.Tests.Integration;

public sealed class IntegrationFactAttribute : FactAttribute
{
    public const string ConnectionVariable = "FOODDELIVERY_TEST_DB";

    public IntegrationFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ConnectionVariable)))
        {
            Skip = $"Set {ConnectionVariable} to a PostgreSQL connection string to run integration tests.";
        }
    }
}

public sealed class NoonClock : IRestaurantClock
{
    public TimeOnly LocalTimeNow() => new(12, 0);
    public DateOnly LocalToday() => DateOnly.FromDateTime(DateTime.UtcNow);
    public DateTime ToLocal(DateTime utc) => utc;
    public DateTime StartOfDayUtc(DateOnly localDate) => localDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
}

public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminEmail = "admin@fooddelivery.local";
    public const string AdminPassword = "Admin12345!";

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string? _serverConnection = Environment.GetEnvironmentVariable(IntegrationFactAttribute.ConnectionVariable);
    private readonly string _database = $"food_delivery_test_{Guid.NewGuid():N}";

    private string DatabaseConnection => new NpgsqlConnectionStringBuilder(_serverConnection) { Database = _database }.ConnectionString;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Database", DatabaseConnection);
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.UseSetting("Seed:DemoCatalog", "true");
        builder.UseSetting("Tracking:TickSeconds", "0.2");
        builder.UseSetting("Tracking:SpeedMultiplier", "200");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IRestaurantClock>();
            services.AddSingleton<IRestaurantClock, NoonClock>();
        });
    }

    public Task InitializeAsync() => Task.CompletedTask;

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        if (_serverConnection is null)
        {
            return;
        }

        NpgsqlConnection.ClearAllPools();
        await using var connection = new NpgsqlConnection(_serverConnection);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{_database}\" WITH (FORCE)", connection);
        await command.ExecuteNonQueryAsync();
    }

    public async Task<HttpClient> ClientForAsync(string email, string password)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password }, Json);
        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<JsonElement>(Json);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.GetProperty("accessToken").GetString());
        return client;
    }

    public Task<HttpClient> AdminAsync() => ClientForAsync(AdminEmail, AdminPassword);

    public async Task<HttpClient> NewCustomerAsync(string? name = null)
    {
        var email = $"customer-{Guid.NewGuid():N}@test.local";
        const string password = "Customer123!";
        var response = await CreateClient().PostAsJsonAsync("/api/auth/register",
            new { email, password, fullName = name ?? "Тестовий Клієнт", phone = "+380501112233" }, Json);
        response.EnsureSuccessStatusCode();
        return await ClientForAsync(email, password);
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "api";
}

public static class HttpJson
{
    public static async Task<JsonElement> ReadJsonAsync(this HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(ApiFactory.Json);

    public static Task<HttpResponseMessage> PostJsonAsync(this HttpClient client, string url, object body) =>
        client.PostAsJsonAsync(url, body, ApiFactory.Json);

    public static Task<HttpResponseMessage> PutJsonAsync(this HttpClient client, string url, object body) =>
        client.PutAsJsonAsync(url, body, ApiFactory.Json);

    public static async Task<JsonElement> GetJsonAsync(this HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        response.EnsureSuccessStatusCode();
        return await response.ReadJsonAsync();
    }
}
