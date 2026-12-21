# Сервіс доставки їжі

Курсова робота з дисципліни «Документування програмного забезпечення та шаблони проектування» (варіант 8).

Веб-застосунок для замовлення та доставки їжі з ресторанів і кафе: каталог, кошик, оплата, відстеження кур’єра, відгуки, програма лояльності та адмін-панель.

**Стек:** .NET 8 (ASP.NET Core, EF Core, SignalR), PostgreSQL 16, React 19, TypeScript, Vite, Docker.

## Запуск через Docker (рекомендовано)

Потрібні Git і Docker Desktop (має бути запущений).

```bash
git clone https://github.com/khristinayatsiruk/DeliveryFoodService.git
cd DeliveryFoodService
docker compose up --build
```

- Сайт: http://localhost:8080
- API (Swagger): http://localhost:5080/swagger

База створюється й наповнюється демо-даними під час першого запуску.

Зупинити: `Ctrl+C`, потім `docker compose down`. Щоб також видалити дані бази: `docker compose down -v`.

## Запуск для розробки

Потрібні .NET 8 SDK, Node.js 22 і Docker (для бази).

```bash
docker compose up -d db
dotnet run --project backend/src/FoodDelivery.Api
```

В іншому терміналі:

```bash
cd frontend
npm install
npm run dev
```

Сайт буде на http://localhost:5173.

## Демо-акаунти

| Роль | Email | Пароль |
|---|---|---|
| Адміністратор | `admin@fooddelivery.local` | `Admin12345!` |
| Кур’єр | `andrii.courier@fooddelivery.local` | `Courier12345!` |

Клієнт реєструється на сайті. Паролі призначені лише для локального запуску.

## Як залишити відгук

1. Клієнт оформлює замовлення (найшвидше із самовивозом).
2. Адміністратор натискає «Прийняти» → «Почати готувати» → «Видати клієнту».
3. Клієнт відкриває замовлення й натискає «Залишити відгук».

## Тести

```bash
cd backend
dotnet test
```

Інтеграційні тести виконуються, лише якщо задано змінну `FOODDELIVERY_TEST_DB` з рядком підключення до PostgreSQL.

## Структура

- `backend/src` — API, Application, Domain, Infrastructure
- `backend/tests` — тести
- `frontend` — клієнтська та адмін-частина
- `docs` — [звіт](docs/report/00-title.md), діаграми, скріншоти
