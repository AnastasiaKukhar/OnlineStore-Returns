# Online Store Returns: заявки на повернення товарів

[![.NET CI](https://github.com/AnastasiaKukhar/OnlineStore-Returns/actions/workflows/dotnet.yml/badge.svg)](https://github.com/AnastasiaKukhar/OnlineStore-Returns/actions/workflows/dotnet.yml)

**Версія: v1.0.0** ([опис випуску](docs/release-notes-v1.0.0.md))

Навчальний мініпроєкт (лабораторні №13–15, курс «Сучасне програмування», група 401ТК, варіант 1: Інтернет-магазин).
REST API на C# / .NET 10, яке дозволяє створювати заявки на повернення товарів із оплачених замовлень
і приймати щодо них рішення. Дані зберігаються в SQLite.

## Предметна область

Покупець оформив і оплатив замовлення, але хоче повернути частину товарів. Система:

1. приймає заявку на повернення (які товари, скільки штук, чому);
2. не дозволяє подавати заявки на неоплачені замовлення або повертати більше, ніж куплено;
3. дає працівнику магазину схвалити або відхилити заявку; остаточне рішення змінити не можна.

### Сутності

```text
Order (замовлення) 1 ──── * ReturnRequest (заявка) 1 ──── * ReturnItem (позиція заявки)
```

Життєвий цикл заявки: `Pending` → `Approved` або `Rejected` (обидва стани остаточні).
Детальний опис, діаграми та план: [docs/project-plan.md](docs/project-plan.md).

### Правила предметної області

| № | Правило | Відповідь API |
|---|---|---|
| R1 | Заявку без позицій не можна схвалити | 409 Conflict |
| R2 | Після рішення (схвалено або відхилено) статус змінити не можна | 409 Conflict |
| R3 | Кількість у позиції більша за 0; позиції додаються лише до заявки без рішення | 400 / 409 |
| R4 | Повернути можна лише оплачене замовлення | 409 Conflict |
| R5 | Товар має бути в замовленні, а кількість не більша за замовлену | 400 Bad Request |

## Команда

| Учасник | GitHub | Внесок |
|---|---|---|
| Анастасія Кухар | [@AnastasiaKukhar](https://github.com/AnastasiaKukhar) | Проєктування, предметна логіка, API, база даних, тести, CI (індивідуальне виконання) |

## Функціональність

| Метод і маршрут | Призначення |
|---|---|
| `GET /returns` | Список заявок; фільтр `?status=Pending\|Approved\|Rejected` |
| `GET /returns/{id}` | Заявка з позиціями |
| `POST /returns` | Створити заявку (`orderId`, `items[]`); відповідь 201 і заголовок `Location` |
| `POST /returns/{id}/approve` | Схвалити заявку |
| `POST /returns/{id}/reject` | Відхилити заявку (необов'язковий `note`) |

Також у проєкті є модуль замовлень з попередніх лабораторних: `GET /orders` (фільтр `?status=`), `GET /orders/{id}`,
`POST /orders`, `POST /orders/{id}/pay`, довідники `GET /customers` і `GET /products`, перевірка `GET /health`.
Усі помилки повертаються у форматі `application/problem+json`.

## Технології та залежності

- **.NET 10 SDK** (C# 14) — [завантажити](https://dotnet.microsoft.com/download)
- ASP.NET Core Minimal API, OpenAPI
- Entity Framework Core 10 + SQLite
- xUnit
- GitHub Actions
- Інструмент міграцій **dotnet-ef** (потрібен лише для створення нових міграцій):
  `dotnet tool install --global dotnet-ef --version "10.*"`

Пакети NuGet відновлюються автоматично командою `dotnet restore`.

## Запуск API

```bash
git clone https://github.com/AnastasiaKukhar/OnlineStore-Returns.git
cd OnlineStore-Returns

dotnet restore
dotnet build
dotnet run --project OnlineStore.Api
```

API слухає на `http://localhost:5080`. Під час першого запуску автоматично:

1. створюється файл бази `OnlineStore.Api/onlinestore.db` і застосовуються міграції;
2. база заповнюється тестовими даними: 8 покупців, 12 товарів і 24 замовлення (частина оплачена).

Шлях до бази журнал виводить при старті (`SQLite database: ...`). Файли `*.db` не входять до репозиторію.
Опис API у форматі OpenAPI в режимі Development: `http://localhost:5080/openapi/v1.json`.

## Міграції EF Core

Міграції застосовуються автоматично при запуску API. Вручну це робиться командою:

```bash
dotnet ef database update --project OnlineStore.Api
```

Створення нової міграції після зміни моделі даних:

```bash
dotnet ef migrations add НазваМіграції --project OnlineStore.Api
```

Файли міграцій лежать у `OnlineStore.Api/Migrations` і зберігаються в репозиторії. Щоб почати з порожньої бази,
зупини API й видали `OnlineStore.Api/onlinestore.db`.

## Тести

```bash
dotnet test
```

Запускає автоматизовані тести xUnit (`tests/OnlineStore.Tests`): правила заявок R1–R3, політика повернення R4–R5,
а також тести замовлень, платежів, подій та прикладного сервісу з попередніх лабораторних. Тести не потребують бази даних.
Ті самі кроки (`restore`, `build`, `test`) виконує GitHub Actions при кожному push до `main` та Pull Request
([.github/workflows/dotnet.yml](.github/workflows/dotnet.yml)).

## Приклади HTTP-запитів

Зручніше за все виконувати запити з файлу [`OnlineStore.Api/OnlineStore.Api.http`](OnlineStore.Api/OnlineStore.Api.http)
у Visual Studio чи VS Code. Нижче ті самі запити через `curl` (замінь `<ORDER_ID>` і `<PRODUCT_ID>` на значення з першої відповіді).

**1. Знайти оплачене замовлення і товар у ньому**

```bash
curl "http://localhost:5080/orders?status=Paid"
```

**2. Створити заявку на повернення** (відповідь `201 Created`, статус `Pending`)

```bash
curl -i -X POST http://localhost:5080/returns \
  -H "Content-Type: application/json" \
  -d '{"orderId":"<ORDER_ID>","items":[{"productId":"<PRODUCT_ID>","quantity":1,"reason":"Не підійшов розмір"}]}'
```

**3. Отримати заявку і схвалити її** (`200 OK`, статус `Approved`)

```bash
curl http://localhost:5080/returns/<RETURN_ID>
curl -X POST http://localhost:5080/returns/<RETURN_ID>/approve
```

**4. Очікувана помилка: повторне схвалення** (`409 Conflict`, правило R2)

```bash
curl -i -X POST http://localhost:5080/returns/<RETURN_ID>/approve
```

**5. Очікувана помилка: кількість більша за замовлену** (`400 Bad Request`, правило R5)

```bash
curl -i -X POST http://localhost:5080/returns \
  -H "Content-Type: application/json" \
  -d '{"orderId":"<ORDER_ID>","items":[{"productId":"<PRODUCT_ID>","quantity":999,"reason":"Брак"}]}'
```

## Структура репозиторію

```text
OnlineStore.Domain/   предметна модель і правила (Order, ReturnRequest, ReturnPolicy...)
OnlineStore.Api/      ASP.NET Core API, EF Core, міграції, прикладні сервіси, файл .http
OnlineStore.App/      консольний застосунок з навчальних лабораторних
tests/                автоматизовані тести xUnit
docs/                 план проєкту та Git Issues
.github/workflows/    CI (GitHub Actions)
```

## Обмеження поточної версії

- Немає авторизації: рішення щодо заявок може ухвалити будь-хто, хто має доступ до API.
- Кількість до повернення порівнюється з кількістю в замовленні в межах однієї заявки; повторні заявки на ті самі товари разом не враховуються.
- Схвалення заявки не повертає кошти: оплата й повернення коштів не інтегровані з платіжною системою.
- Захист від одночасних рішень працює в межах одного запущеного екземпляра API.
- Немає користувацького інтерфейсу: працює лише HTTP API.
- Дані створено для навчання (SQLite-файл і тестове наповнення).
