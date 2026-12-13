using System.Net;
using System.Text.Json;

namespace FoodDelivery.Tests.Integration;

[Collection(ApiCollection.Name)]
public class OrderFlowTests
{
    private readonly ApiFactory _factory;

    public OrderFlowTests(ApiFactory factory)
    {
        _factory = factory;
    }

    private static async Task<(string RestaurantId, JsonElement Dish, decimal MinOrder)> PickDishAsync(HttpClient client, string restaurant)
    {
        var id = await AuthAndCatalogTests.FindRestaurantIdAsync(client, restaurant);
        var details = await client.GetJsonAsync($"/api/restaurants/{id}");
        var dish = details.GetProperty("menu").EnumerateArray()
            .SelectMany(c => c.GetProperty("dishes").EnumerateArray())
            .First(d => d.GetProperty("isAvailable").GetBoolean());
        return (id, dish, details.GetProperty("minOrderAmount").GetDecimal());
    }

    private static async Task<string> PrepareCartAsync(HttpClient customer, string restaurant = "Burger Yard")
    {
        var (_, dish, minOrder) = await PickDishAsync(customer, restaurant);
        var price = dish.GetProperty("price").GetDecimal();
        var quantity = (int)Math.Ceiling(minOrder / price) + 1;

        var added = await customer.PostJsonAsync("/api/cart/items", new { dishId = dish.GetProperty("id").GetString(), quantity, replaceCart = true });
        Assert.Equal(HttpStatusCode.OK, added.StatusCode);

        var address = await customer.PostJsonAsync("/api/profile/addresses", new
        {
            label = "Дім",
            street = "просп. Свободи, 20",
            city = "Львів",
            latitude = 49.8410,
            longitude = 24.0290,
            isDefault = true
        });
        Assert.Equal(HttpStatusCode.Created, address.StatusCode);
        return (await address.ReadJsonAsync()).GetProperty("id").GetString()!;
    }

    private static async Task<JsonElement> CheckoutAsync(HttpClient customer, string addressId, string delivery = "Standard", string payment = "Cash")
    {
        var response = await customer.PostJsonAsync("/api/orders/checkout", new { deliveryType = delivery, paymentType = payment, addressId, comment = "Тест" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.ReadJsonAsync();
    }

    private static async Task<JsonElement> ActAsync(HttpClient admin, string orderId, string action)
    {
        var response = await admin.PostJsonAsync($"/api/admin/orders/{orderId}/status", new { action });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.ReadJsonAsync();
    }

    [IntegrationFact]
    public async Task Quote_MatchesPlacedOrderAndCartIsCleared()
    {
        var customer = await _factory.NewCustomerAsync();
        var addressId = await PrepareCartAsync(customer);

        var quote = await (await customer.PostJsonAsync("/api/orders/quote", new { deliveryType = "Standard", paymentType = "Cash", addressId })).ReadJsonAsync();
        var order = await CheckoutAsync(customer, addressId);
        var cart = await customer.GetJsonAsync("/api/cart");

        Assert.Equal(quote.GetProperty("total").GetDecimal(), order.GetProperty("total").GetDecimal());
        Assert.True(order.GetProperty("deliveryFee").GetDecimal() > 0);
        Assert.Equal("Created", order.GetProperty("status").GetString());
        Assert.Empty(cart.GetProperty("items").EnumerateArray());
    }

    [IntegrationFact]
    public async Task Checkout_WithEmptyCartIsRejected()
    {
        var customer = await _factory.NewCustomerAsync();

        var response = await customer.PostJsonAsync("/api/orders/checkout", new { deliveryType = "Pickup", paymentType = "Cash", addressId = (string?)null });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Cart is empty.", (await response.ReadJsonAsync()).GetProperty("detail").GetString());
    }

    [IntegrationFact]
    public async Task Customer_CanCancelNewOrder_OnlinePaymentIsRefunded()
    {
        var customer = await _factory.NewCustomerAsync();
        var addressId = await PrepareCartAsync(customer);
        var order = await CheckoutAsync(customer, addressId, payment: "Online");
        Assert.Equal("Paid", order.GetProperty("paymentStatus").GetString());

        var cancelled = await (await customer.PostJsonAsync($"/api/orders/{order.GetProperty("id").GetString()}/cancel", new { })).ReadJsonAsync();

        Assert.Equal("Cancelled", cancelled.GetProperty("status").GetString());
        Assert.Equal("Refunded", cancelled.GetProperty("paymentStatus").GetString());
    }

    [IntegrationFact]
    public async Task Customer_CannotSeeAnotherCustomersOrder()
    {
        var owner = await _factory.NewCustomerAsync();
        var stranger = await _factory.NewCustomerAsync();
        var order = await CheckoutAsync(owner, await PrepareCartAsync(owner));

        var response = await stranger.GetAsync($"/api/orders/{order.GetProperty("id").GetString()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [IntegrationFact]
    public async Task InvalidTransition_ReturnsConflict()
    {
        var customer = await _factory.NewCustomerAsync();
        var admin = await _factory.AdminAsync();
        var order = await CheckoutAsync(customer, await PrepareCartAsync(customer));

        var response = await admin.PostJsonAsync($"/api/admin/orders/{order.GetProperty("id").GetString()}/status", new { action = "MarkDelivered" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [IntegrationFact]
    public async Task FullDelivery_DispatchSimulationLoyaltyAndReview()
    {
        var customer = await _factory.NewCustomerAsync();
        var admin = await _factory.AdminAsync();
        var order = await CheckoutAsync(customer, await PrepareCartAsync(customer), "Express");
        var orderId = order.GetProperty("id").GetString()!;
        var total = order.GetProperty("total").GetDecimal();

        await ActAsync(admin, orderId, "Accept");
        await ActAsync(admin, orderId, "StartPreparing");
        var dispatch = await admin.PostJsonAsync($"/api/admin/orders/{orderId}/dispatch", new { courierId = (string?)null });
        Assert.Equal(HttpStatusCode.OK, dispatch.StatusCode);
        var dispatched = await dispatch.ReadJsonAsync();
        Assert.Equal("Delivering", dispatched.GetProperty("status").GetString());

        var tracking = await customer.GetJsonAsync($"/api/orders/{orderId}/tracking");
        Assert.True(tracking.GetProperty("route").GetArrayLength() >= 2);

        JsonElement current = default;
        for (var attempt = 0; attempt < 100; attempt++)
        {
            current = await customer.GetJsonAsync($"/api/orders/{orderId}");
            if (current.GetProperty("status").GetString() == "Delivered") break;
            await Task.Delay(200);
        }

        Assert.Equal("Delivered", current.GetProperty("status").GetString());
        Assert.Equal("Paid", current.GetProperty("paymentStatus").GetString());

        var loyalty = await customer.GetJsonAsync("/api/loyalty");
        Assert.Equal(Math.Floor(total * 0.03m), loyalty.GetProperty("bonusBalance").GetDecimal());

        var notifications = await customer.GetJsonAsync("/api/notifications?pageSize=20");
        Assert.True(notifications.GetProperty("totalCount").GetInt32() >= 5);

        var restaurantId = current.GetProperty("restaurantId").GetString();
        var review = await customer.PostJsonAsync($"/api/restaurants/{restaurantId}/reviews", new { orderId, rating = 5, text = "Смачно і швидко" });
        Assert.Equal(HttpStatusCode.Created, review.StatusCode);
        var duplicate = await customer.PostJsonAsync($"/api/restaurants/{restaurantId}/reviews", new { orderId, rating = 4, text = "Ще раз" });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        var couriers = await admin.GetJsonAsync("/api/admin/couriers");
        Assert.All(couriers.EnumerateArray(), c => Assert.True(c.GetProperty("activeOrderId").ValueKind == JsonValueKind.Null));

        var today = DateTime.UtcNow.ToString("yyyy-MM-dd");
        var sales = await admin.GetJsonAsync($"/api/admin/reports/sales?from={today}&to={today}");
        Assert.True(sales.GetProperty("rows")[0].GetProperty("revenue").GetDecimal() >= total);
        var popular = await admin.GetJsonAsync($"/api/admin/reports/popular-dishes?from={today}&to={today}");
        Assert.NotEmpty(popular.GetProperty("rows").EnumerateArray());
    }

    [IntegrationFact]
    public async Task Admin_CanAdjustBonusesAndCard()
    {
        var customer = await _factory.NewCustomerAsync();
        var admin = await _factory.AdminAsync();
        var profile = await customer.GetJsonAsync("/api/profile");
        var userId = profile.GetProperty("id").GetString();

        var credited = await (await admin.PostJsonAsync($"/api/admin/users/{userId}/bonus", new { amount = 50, reason = "Компенсація" })).ReadJsonAsync();
        var overdraw = await admin.PostJsonAsync($"/api/admin/users/{userId}/bonus", new { amount = -100, reason = "Списання" });
        var premium = await (await admin.PutJsonAsync($"/api/admin/users/{userId}/loyalty-card", new { card = "Premium" })).ReadJsonAsync();

        Assert.Equal(50, credited.GetProperty("bonusBalance").GetDecimal());
        Assert.Equal(HttpStatusCode.BadRequest, overdraw.StatusCode);
        Assert.Equal("Premium", premium.GetProperty("loyaltyCard").GetString());
        Assert.Equal(50, (await customer.GetJsonAsync("/api/loyalty")).GetProperty("bonusBalance").GetDecimal());
    }
}
