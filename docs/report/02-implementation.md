# 2. Реалізація

## 2.1. Стек технологій

| Рівень | Технології | Чому обрано |
|---|---|---|
| Backend | .NET 8, ASP.NET Core Web API, C# 12 | LTS-платформа, вбудований DI, типізація, зручна реалізація патернів через інтерфейси |
| Доступ до даних | Entity Framework Core 8, Npgsql, міграції | ORM з міграціями схеми, LINQ-запити, транзакції через `SaveChanges` |
| База даних | PostgreSQL 16 | Надійна реляційна СУБД, підтримує `decimal`, `timestamptz`, індекси |
| Реальний час | ASP.NET Core SignalR (WebSocket) | Сповіщення про статуси й координати кур'єра без опитування сервера |
| Безпека | JWT Bearer, BCrypt, ролі `Customer` / `Courier` / `Admin` | Stateless-автентифікація для SPA, безпечне зберігання паролів |
| Документація API | Swagger / OpenAPI (Swashbuckle) | Інтерактивний опис усіх ендпоінтів |
| Frontend | React 19, TypeScript, Vite 7, React Router 7 | Компонентний підхід, типобезпека, швидка збірка |
| Карти | Leaflet, react-leaflet, OpenStreetMap | Відкриті карти без ключів API |
| Тести | xUnit, `WebApplicationFactory` | Юніт-тести патернів і інтеграційні тести API на реальній БД |
| Розгортання | Docker, Docker Compose, nginx | Запуск усієї системи однією командою |

## 2.2. Архітектура

Backend побудовано за принципами Clean Architecture. Кожен шар — окремий проєкт, залежності спрямовані до центру:

```
FoodDelivery.Api  ──►  FoodDelivery.Application  ──►  FoodDelivery.Domain
        │                       ▲
        └──►  FoodDelivery.Infrastructure ──┘
```

| Проєкт | Відповідальність |
|---|---|
| `FoodDelivery.Domain` | Сутності (`User`, `Restaurant`, `Dish`, `Order`, `Courier`, `Payment` …), стани замовлення, доменні події, правила (`Restaurant.IsOpenAt`, `GeoPoint.DistanceTo`). Не залежить ні від чого |
| `FoodDelivery.Application` | Сценарії використання (сервіси), DTO, інтерфейси сховищ і зовнішніх сервісів, реалізація більшості GoF-патернів |
| `FoodDelivery.Infrastructure` | `FoodDeliveryDbContext`, конфігурації сутностей, міграції, репозиторії та запити, `UnitOfWork`, адаптери оплати й маршрутів, JWT, BCrypt, початкові дані |
| `FoodDelivery.Api` | REST-контролери, SignalR-хаб, обробка помилок (`ProblemDetails`), фоновий симулятор руху кур'єрів, Swagger |

Читання і запис розділені. Сервіси змінюють дані через репозиторії та `IUnitOfWork`, а списки й картки для інтерфейсу будуються окремими запитами `I*Queries` з проєкцією одразу в DTO. Так запити на читання не тягнуть зайвих сутностей, а логіка запису лишається в доменних об'єктах.

Помилки обробляє `GlobalExceptionHandler`: `BadRequestException` → 400, `UnauthorizedException` → 401, `ForbiddenException` → 403, `NotFoundException` → 404, `ConflictException` → 409, `DomainException` (порушення бізнес-правила, наприклад недозволений перехід стану) → 409. Клієнт завжди отримує відповідь у форматі `application/problem+json`.

Розгортання показано на діаграмі:

![Deployment](../diagrams/deployment.png)

## 2.3. Реалізація GoF-патернів

### State — життєвий цикл замовлення

`Order` не містить `switch` за статусом. Кожна дія делегується об'єкту поточного стану, а базовий клас забороняє все, що стан явно не дозволяє.

```csharp
public abstract class OrderStateBase : IOrderState
{
    public abstract OrderStatus Status { get; }
    public virtual bool CanBeCancelled => false;
    public virtual void Accept(Order order) => throw Invalid("accepted");
    public virtual void StartDelivery(Order order, Guid courierId) => throw Invalid("handed over to a courier");
    public virtual void Cancel(Order order)
    {
        if (!CanBeCancelled) throw Invalid("cancelled");
        order.TransitionTo(OrderStatus.Cancelled);
    }
}

public sealed class PreparingState : OrderStateBase
{
    public override OrderStatus Status => OrderStatus.Preparing;
    public override void StartDelivery(Order order, Guid courierId)
    {
        if (order.DeliveryType == DeliveryType.Pickup)
            throw new DomainException("Pickup orders are not delivered by a courier.");
        order.AssignCourier(courierId);
        order.TransitionTo(OrderStatus.Delivering);
    }
}
```

`Order.TransitionTo` записує історію статусів і створює доменну подію `OrderStatusChanged`. Стани не мають полів, тому `OrderStateFactory` тримає по одному екземпляру кожного й повертає потрібний за статусом із БД.

### Builder — збирання замовлення

```csharp
var builder = new OrderBuilder()
    .ForCustomer(customer)
    .FromRestaurant(restaurant)
    .WithItems(cartItems.Select(i => (i.Dish!, i.Quantity)))
    .WithDelivery(request.DeliveryType)
    .PayWith(request.PaymentType)
    .WithComment(request.Comment);

if (request.DeliveryType != DeliveryType.Pickup && ResolveAddress(customer, request.AddressId) is { } address)
{
    builder.DeliverTo($"{address.Street}, {address.City}", address.Location);
}

var order = builder.Build();
```

Адреса додається лише для кур'єрської доставки, тому builder зручніший за конструктор із десятком параметрів. `Build()` перевіряє обов'язкові частини (клієнт, заклад, тип доставки й оплати, хоча б одна позиція, усі страви з обраного закладу) і копіює назву й ціну страви в `OrderItem`, щоб зміна меню не змінювала історію.

### Chain of Responsibility — перевірка замовлення

```csharp
public abstract class OrderValidationHandler
{
    private OrderValidationHandler? _next;
    public OrderValidationHandler SetNext(OrderValidationHandler next) { _next = next; return next; }
    public OrderValidationResult Handle(OrderValidationContext context)
    {
        var result = Check(context);
        if (!result.IsValid || _next is null) return result;
        return _next.Handle(context);
    }
    protected abstract OrderValidationResult Check(OrderValidationContext context);
}
```

`OrderValidator` збирає ланцюжок: `RestaurantOpenHandler` → `DishAvailabilityHandler` → `MinOrderAmountHandler` → `DeliveryAddressHandler`. Перша невдала перевірка зупиняє ланцюжок, і клієнт бачить зрозуміле повідомлення. Щоб додати перевірку, достатньо нового класу й одного рядка в `OrderValidator`.

### Strategy + Factory Method — доставка і оплата

`IDeliveryStrategy` має три реалізації. `StandardDeliveryStrategy` і `ExpressDeliveryStrategy` успадковують `TariffDeliveryStrategy`: вартість = базова ціна + ціна за км, час = приготування + дорога. Експрес дорожчий і швидший на 15 хв. `PickupStrategy` повертає нульову вартість. `DeliveryStrategyFactory.Create(type)` обирає стратегію за типом із запиту.

Так само `PaymentStrategyFactory` створює `OnlinePaymentStrategy` (списання через платіжний шлюз, повернення коштів при скасуванні) або `CashOnDeliveryStrategy` (оплата в статусі `Pending`, стає `Paid` після доставки).

### Decorator — знижки

```csharp
public static IPriceCalculator Compose() =>
    new BonusRedemptionDecorator(
        new PremiumFreeDeliveryDecorator(
            new RegularCustomerDiscountDecorator(
                new BasePriceCalculator())));

public abstract class PriceCalculatorDecorator : IPriceCalculator
{
    private readonly IPriceCalculator _inner;
    protected PriceCalculatorDecorator(IPriceCalculator inner) => _inner = inner;
    public PriceBreakdown Calculate(PriceContext context) => Adjust(_inner.Calculate(context), context);
    protected abstract PriceBreakdown Adjust(PriceBreakdown price, PriceContext context);
}
```

Кожен декоратор застосовує одне правило лояльності й додає рядок у `PriceBreakdown.Adjustments`. Ці рядки клієнт бачить у кошику: «Знижка постійного клієнта 5%», «Безкоштовна доставка з преміум-карткою», «Оплачено бонусами».

### Facade — оформлення замовлення

`CheckoutFacade` приховує від контролера всі підсистеми: кошик, builder, валідацію, стратегії, ціноутворення, оплату, бонуси, збереження. Контролер викликає один метод:

```csharp
[HttpPost("checkout")]
public async Task<ActionResult<OrderDetailsDto>> Checkout(CheckoutRequest request, CancellationToken ct)
{
    var order = await _checkout.PlaceOrderAsync(request, ct);
    return CreatedAtAction(nameof(Get), new { id = order.Id }, order);
}
```

Той самий фасад рахує попередню ціну (`QuoteAsync`) для кошика і виконує повторне замовлення (`ReorderAsync`).

### Prototype — «Повторити замовлення в 1 клік»

```csharp
var order = original.Clone();
order.PaymentType = request.PaymentType ?? original.PaymentType;
order.RefreshItemPrices(dishes.ToDictionary(d => d.Id));
```

`Order.Clone()` копіює заклад, адресу, спосіб доставки й оплати та викликає `OrderItem.Clone()` для кожної позиції. Копія отримує новий ідентифікатор, порожню історію і без оплати. Ціни оновлюються з актуального меню, після чого копія проходить ті самі перевірки й розрахунок, що й нове замовлення.

### Observer — реакції на зміну статусу

```csharp
public async Task PublishAsync(OrderStatusChanged change, CancellationToken cancellationToken = default)
{
    foreach (var observer in _observers.ToList())
        await observer.OnStatusChangedAsync(change, cancellationToken);
}
```

`UnitOfWork.SaveChangesAsync` після успішного збереження забирає події з усіх змінених замовлень і публікує їх. Спостерігачі реєструються в DI і нічого не знають один про одного:

| Спостерігач | Реакція |
|---|---|
| `NotificationObserver` | Зберігає сповіщення і надсилає його клієнту й адміністраторам через SignalR |
| `LoyaltyObserver` | Після доставки нараховує бонуси (3/5/7% залежно від картки) і підвищує картку |
| `StatisticsObserver` | Оновлює лічильники для дашборда адміністратора |
| `CourierReleaseObserver` | Звільняє кур'єра і зупиняє симуляцію руху, коли замовлення доставлено чи скасовано |

### Adapter — зовнішні сервіси

```csharp
public sealed class LiqPayGatewayAdapter : IPaymentGateway
{
    public async Task<GatewayResult> ChargeAsync(decimal amount, string reference, string description, CancellationToken ct = default)
    {
        var response = await _client.SendAsync(
            new LiqPayRequest("pay", ToKopecks(amount), "UAH", reference, description), ct);
        return response.Status == "success"
            ? new GatewayResult(true, response.PaymentId, null)
            : new GatewayResult(false, null, response.ErrDescription ?? response.ErrCode);
    }
}
```

`FakeLiqPayClient` імітує API платіжної системи з власним форматом: суми в копійках, рядкові статуси. Адаптер приводить його до інтерфейсу застосунку. Аналогічно `SimulatedRoutingAdapter` перетворює відповідь `RouteSimulator` (масив точок, метри, секунди) у `RoutePlan` для `DispatchService`. Щоб підключити справжній LiqPay або OSRM, достатньо замінити адаптер у DI.

### Template Method — звіти

```csharp
public async Task<ReportDto> GenerateAsync(ReportPeriod period, CancellationToken ct = default)
{
    Validate(period);
    var facts = await LoadAsync(Clock.StartOfDayUtc(period.From), Clock.StartOfDayUtc(period.To.AddDays(1)), ct);
    var rows = Order(Aggregate(facts, period)).ToList();
    var visible = Limit(rows).ToList();
    return new ReportDto(Descriptor.Code, Descriptor.Title, Descriptor.Description, period.From, period.To,
        DateTime.UtcNow, Columns, visible.Select(ToCells).ToList(), Summarize(rows, facts), Chart);
}
```

Скелет алгоритму однаковий для всіх звітів. `SalesReport` групує замовлення за днями, `PopularDishesReport` рахує продані порції й виручку за стравами (топ-50), `RestaurantRatingReport` поєднує рейтинг закладу з кількістю замовлень і часткою скасувань. `ReportService` знаходить звіт за кодом і вміє вивантажити його в CSV.

### Singleton — тарифи доставки

`DeliveryTariffProvider` реєструється як `AddSingleton`. Він один раз читає тарифи з БД, кешує їх і віддає стратегіям доставки. Доступ до кешу захищено `lock`. Коли адміністратор змінює тариф, `Invalidate()` скидає кеш, і наступний запит завантажує нові значення.

## 2.4. Відстеження доставки в реальному часі

1. Адміністратор призначає кур'єра (`POST /api/admin/orders/{id}/dispatch`). Без вказаного кур'єра обирається найближчий вільний.
2. `DispatchService` переводить замовлення в `Delivering`, будує маршрут через `IRoutingService` і реєструє `ActiveDelivery`.
3. Фоновий `DeliverySimulationWorker` кожні 2 секунди викликає `DeliverySimulator.TickAsync`: кур'єр зсувається маршрутом, позиція записується в `delivery_tracking` і надсилається клієнту через SignalR (`courierLocation`).
4. Коли кур'єр прибуває, замовлення переходить у `Delivered`, і спрацьовують спостерігачі.
5. Після перезапуску сервера `RestoreActiveDeliveriesAsync` відновлює незавершені доставки з останньої відомої точки.

Справжній кур'єр може передавати координати через `POST /api/courier/location`.

## 2.5. REST API

Повний інтерактивний опис доступний у Swagger (`/swagger`). Основні групи ендпоінтів:

| Префікс | Доступ | Призначення |
|---|---|---|
| `/api/auth` | усі | реєстрація, вхід (JWT) |
| `/api/restaurants`, `/api/cuisines` | усі (відгук — клієнт) | каталог з фільтрами й сортуванням, меню, відгуки |
| `/api/cart` | клієнт | кошик: додати, змінити, видалити, наповнити з попереднього замовлення |
| `/api/orders` | клієнт | розрахунок ціни, оформлення, історія, деталі, трекінг, повторення, скасування |
| `/api/profile`, `/api/cabinet` | авторизовані | профіль, пароль, адреси, огляд кабінету |
| `/api/favorites`, `/api/loyalty` | клієнт | улюблені заклади, картка і бонусні транзакції |
| `/api/notifications` | авторизовані | сповіщення, лічильник непрочитаних |
| `/api/courier` | кур'єр | активне замовлення, передача координат, підтвердження доставки |
| `/api/admin/restaurants`, `/api/admin/dishes` | адміністратор | заклади, категорії, страви, наявність |
| `/api/admin/orders` | адміністратор | замовлення, зміна статусу, призначення кур'єра, трекінг |
| `/api/admin/couriers` | адміністратор | кур'єри |
| `/api/admin/dashboard`, `/api/admin/users` | адміністратор | дашборд, клієнти, картки лояльності, коригування бонусів |
| `/api/admin/delivery-tariffs` | адміністратор | тарифи доставки |
| `/api/admin/reports` | адміністратор | звіти та експорт у CSV |
| `/api/admin/notifications/broadcast` | адміністратор | розсилка сповіщень клієнтам |
| `/hubs/notifications` | авторизовані | SignalR: `notification`, `orderStatus`, `courierLocation` |

Приклад запиту на оформлення замовлення:

```http
POST /api/orders/checkout
Authorization: Bearer <token>
Content-Type: application/json

{ "deliveryType": "Express", "paymentType": "Online", "addressId": "…", "comment": "Домофон 12", "useBonus": 20 }
```

## 2.6. База даних

Схема створюється міграціями EF Core (`dotnet ef migrations`), а під час першого запуску `DatabaseSeeder` заповнює її демо-даними: 6 закладів Львова з меню, 3 кур'єри, адміністратор, тарифи. Назви таблиць і колонок у `snake_case`, перелічення зберігаються рядками, гроші — `numeric(10,2)`. Структуру таблиць наведено на ER-діаграмі в розділі 1.4.

## 2.7. Frontend

SPA на React складається з двох частин зі спільним API-клієнтом:

- `src/api` — типізований клієнт (`client.ts`) з JWT і перетворенням `ProblemDetails` у зрозумілі українські повідомлення, ендпоінти та типи;
- `src/auth`, `src/cart`, `src/notifications` — контексти React: сесія, кошик, SignalR-з'єднання;
- `src/pages` — сторінки клієнта: каталог, заклад, кошик, замовлення, кабінет, сповіщення;
- `src/pages/admin` — адмін-панель з окремим макетом і захистом `RequireAdmin`;
- `src/components` — спільні компоненти: карта маршруту, графік, модальні вікна, тости, стани завантаження й помилки.

Карта (`OrderTrackingCard`) показує заклад, адресу, пройдений маршрут і поточне положення кур'єра, яке оновлюється через SignalR без перезавантаження сторінки.
