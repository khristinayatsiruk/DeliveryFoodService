using System.Net;
using System.Text.Json;

namespace FoodDelivery.Tests.Integration;

[Collection(ApiCollection.Name)]
public class AuthAndCatalogTests
{
    private readonly ApiFactory _factory;

    public AuthAndCatalogTests(ApiFactory factory)
    {
        _factory = factory;
    }

    [IntegrationFact]
    public async Task Health_ReportsDatabaseIsReachable()
    {
        var response = await _factory.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [IntegrationFact]
    public async Task Register_CreatesCustomerWithStandardCard()
    {
        var client = await _factory.NewCustomerAsync("Олена Тестова");

        var profile = await client.GetJsonAsync("/api/profile");

        Assert.Equal("Олена Тестова", profile.GetProperty("fullName").GetString());
        Assert.Equal("Customer", profile.GetProperty("role").GetString());
        Assert.Equal("Standard", profile.GetProperty("loyaltyCard").GetString());
    }

    [IntegrationFact]
    public async Task Register_RejectsDuplicateEmail()
    {
        var response = await _factory.CreateClient().PostJsonAsync("/api/auth/register",
            new { email = ApiFactory.AdminEmail, password = "Password123!", fullName = "Copy", phone = (string?)null });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("A user with this email already exists.", (await response.ReadJsonAsync()).GetProperty("detail").GetString());
    }

    [IntegrationFact]
    public async Task Register_ValidatesInputWithProblemDetails()
    {
        var response = await _factory.CreateClient().PostJsonAsync("/api/auth/register",
            new { email = "not-an-email", password = "123", fullName = "A", phone = (string?)null });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.ReadJsonAsync();
        var errors = problem.GetProperty("errors");
        Assert.True(errors.TryGetProperty("Email", out _));
        Assert.True(errors.TryGetProperty("Password", out _));
    }

    [IntegrationFact]
    public async Task Login_WithWrongPasswordIsUnauthorized()
    {
        var response = await _factory.CreateClient().PostJsonAsync("/api/auth/login",
            new { email = ApiFactory.AdminEmail, password = "wrong-password" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [IntegrationFact]
    public async Task Catalog_IsPublicAndSupportsSearch()
    {
        var client = _factory.CreateClient();

        var all = await client.GetJsonAsync("/api/restaurants?pageSize=50");
        var search = await client.GetJsonAsync("/api/restaurants?search=burger");

        Assert.True(all.GetProperty("totalCount").GetInt32() >= 5);
        var found = search.GetProperty("items").EnumerateArray().Select(r => r.GetProperty("name").GetString()).ToList();
        Assert.Contains("Burger Yard", found);
        Assert.DoesNotContain("Trattoria Bella", found);
    }

    [IntegrationFact]
    public async Task RestaurantDetails_ContainsMenu()
    {
        var client = _factory.CreateClient();
        var id = await FindRestaurantIdAsync(client, "Burger Yard");

        var details = await client.GetJsonAsync($"/api/restaurants/{id}");

        var dishes = details.GetProperty("menu").EnumerateArray().SelectMany(c => c.GetProperty("dishes").EnumerateArray()).ToList();
        Assert.NotEmpty(dishes);
        Assert.All(dishes, d => Assert.True(d.GetProperty("price").GetDecimal() > 0));
    }

    [IntegrationFact]
    public async Task ProtectedEndpoints_RequireProperRole()
    {
        var anonymous = _factory.CreateClient();
        var customer = await _factory.NewCustomerAsync();
        var admin = await _factory.AdminAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/orders")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await customer.GetAsync("/api/admin/orders")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await customer.GetAsync("/api/admin/reports")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/admin/orders")).StatusCode);
    }

    internal static async Task<string> FindRestaurantIdAsync(HttpClient client, string name)
    {
        var page = await client.GetJsonAsync($"/api/restaurants?search={Uri.EscapeDataString(name)}");
        return page.GetProperty("items").EnumerateArray()
            .First(r => r.GetProperty("name").GetString() == name)
            .GetProperty("id").GetString()!;
    }
}
