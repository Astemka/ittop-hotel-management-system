# IttopHotel.Data

Библиотека доступа к данным для системы управления отелем (`IttopHotel`). Реализация на чистом ADO.NET (`Microsoft.Data.SqlClient`) без ORM. Схема БД приведена к третьей нормальной форме (3НФ).

## Назначение

Проект предоставляет:
- SQL-схему для SQL Server 2022 (Docker) в 3НФ;
- идемпотентный инициализатор БД: создание базы, применение схемы и seed-данных, создание администратора;
- POCO-модели без атрибутов ORM;
- асинхронные репозитории на ADO.NET для пользователей, ролей, номеров, бронирований, услуг, сезонных цен, инвентаря и сообщений;
- хеширование паролей через PBKDF2-SHA256;
- интеграционные тесты xUnit.

## Технологии

- .NET 8 / C# 12
- `Microsoft.Data.SqlClient` (ADO.NET)
- `Microsoft.Extensions.Configuration.Json` (чтение строки подключения)
- SQL Server 2022 Developer в Docker
- xUnit
- ORM и микро-ORM не используются

## Структура решения

```text
ittop-hotel-management-system/
├── IttopHotel.sln
├── docker-compose.yml
├── .env.example               (пример; скопируйте в .env для смены пароля SA)
├── Directory.Build.props
├── src/
│   └── IttopHotel.Data/
│       ├── IttopHotel.Data.csproj
│       ├── DbConnectionFactory.cs
│       ├── DatabaseInitializer.cs
│       ├── Scripts/
│       │   ├── 01_create_schema.sql   (EmbeddedResource)
│       │   └── 02_seed_data.sql       (EmbeddedResource)
│       ├── Models/
│       ├── Repositories/
│       └── Security/PasswordHasher.cs
├── tests/
│   └── IttopHotel.Data.Tests/
│       ├── appsettings.Test.json
│       ├── SchemaTests.cs
│       ├── BookingRepositoryTests.cs
│       ├── PasswordHasherTests.cs
│       └── SeasonalPriceRepositoryTests.cs
└── README.md
```

## Требования к окружению

- Linux (команды ниже кроссплатформенны);
- .NET 8 SDK;
- Docker;
- `docker compose` (плагин Docker Compose v2);
- `mssql-tools18` (опционально) — для ручной проверки БД через `sqlcmd`;
- SQL Server 2022 Developer запускается в Docker-контейнере.

## Запуск

1. Поднять SQL Server:

   ```bash
   docker compose up -d
   ```

   По умолчанию контейнер называется `ittop-mssql`. Пароль SA задаётся переменной `MSSQL_SA_PASSWORD` (в `docker-compose.yml` или в файле `.env`, см. `.env.example`); значение по умолчанию — `YourStrong@Password123`.

2. Дождаться готовности SQL Server:

   ```bash
   docker logs ittop-mssql | grep "ready for client connections"
   ```

3. Восстановить пакеты и собрать решение:

   ```bash
   dotnet restore
   dotnet build
   ```

4. Запустить тесты:

   ```bash
   dotnet test
   ```

Тесты используют отдельную БД `IttopHotel_Tests` на `localhost,1433` (та же учётка `sa`, строка подключения — в `tests/IttopHotel.Data.Tests/appsettings.Test.json`). Перед каждым тестом база пересоздаётся: удаляется (если существует), затем вызывается `DatabaseInitializer.InitializeAsync()`.

Опционально, при установленном `mssql-tools18`, можно проверить подключение вручную:

```bash
sqlcmd -S localhost,1433 -U sa -P 'YourStrong@Password123' -C -Q "SELECT name FROM sys.databases;"
```

### Инициализация БД из кода

```csharp
var factory = new DbConnectionFactory(DbConnectionFactory.DefaultConnectionString);
var initializer = new DatabaseInitializer(factory);
await initializer.InitializeAsync();
```

`InitializeAsync` идемпотентно выполняет:
1. `EnsureDatabaseAsync` — создаёт БД `IttopHotel`, если её нет (подключение к `master` на том же сервере);
2. `ApplySchemaAsync` — применяет `Scripts/01_create_schema.sql`;
3. `ApplySeedAsync` — применяет `Scripts/02_seed_data.sql`;
4. `SeedAdminAsync` — создаёт администратора и назначает ему роль `Admin`.

Учётные данные администратора после seed:
- Email: `admin@ittop.local`
- Пароль: `Admin123!`

Повторный запуск `InitializeAsync` не создаёт дублей и не падает.

## Строка подключения по умолчанию

```text
Server=localhost,1433;Database=IttopHotel;User Id=sa;Password=YourStrong@Password123;TrustServerCertificate=True;
```

Она же доступна как константа `DbConnectionFactory.DefaultConnectionString`; конструктор `DbConnectionFactory()` использует её, а `DbConnectionFactory(string)` принимает произвольную строку.

## Схема БД (таблицы)

В перечне спецификации перечислены 14 таблиц (хотя в тексте указано «всего 13»), реализованы все 14:

1. `Users` — пользователи (email, хеш/соль пароля, ФИО, телефон, активность, дата создания).
2. `Roles` — роли.
3. `UserRoles` — связь M:N пользователей и ролей (составной PK).
4. `RoomTypes` — типы номеров (вместимость, базовая цена).
5. `Rooms` — номера (номер, тип, этаж, описание, изображение, активность).
6. `BookingStatuses` — справочник статусов брони (`1=Confirmed`, `2=Cancelled`, `3=CheckedIn`, `4=CheckedOut`).
7. `Bookings` — бронирования (пользователь, номер, статус, даты, гости, итоговая цена).
8. `Services` — услуги.
9. `RoomServices` — связь M:N номеров и услуг (составной PK).
10. `BookingServices` — услуги в брони (количество, snapshot цены).
11. `SeasonalPrices` — сезонные коэффициенты цен (для типа номера или глобальные при `RoomTypeId IS NULL`).
12. `InventoryItems` — справочник инвентаря.
13. `RoomInventories` — связь M:N номеров и инвентаря (количество, составной PK).
14. `Messages` — сообщения обратной связи.

### Seed-данные (`02_seed_data.sql`)

- Статусы броней: `Confirmed`, `Cancelled`, `CheckedIn`, `CheckedOut` (Id 1–4).
- Роли: `Admin`, `Customer`.
- Типы номеров: `Standard Double` (вместимость 2, цена 3500.00), `Suite` (вместимость 4, цена 8000.00).
- Номера: 101, 102 (Standard Double), 201 (Suite).
- Услуги: `Wi-Fi` (0.00), `Завтрак` (500.00), `Парковка` (300.00).
- Инвентарь: `Телевизор`, `Кондиционер`, `Мини-бар` (единица измерения — `шт`).

Пользователи в SQL-скрипте не создаются: администратор создаётся в коде через `DatabaseInitializer.SeedAdminAsync(...)` с хешированием пароля через `PasswordHasher`.

## ER-диаграмма (Mermaid)

```mermaid
erDiagram
    Users ||--o{ UserRoles : has
    Roles ||--o{ UserRoles : has
    Users ||--o{ Bookings : makes
    Users ||--o{ Messages : sends

    RoomTypes ||--o{ Rooms : categorizes
    RoomTypes ||--o{ SeasonalPrices : has

    Rooms ||--o{ Bookings : booked_in
    BookingStatuses ||--o{ Bookings : sets

    Rooms ||--o{ RoomServices : offers
    Services ||--o{ RoomServices : offered_as

    Bookings ||--o{ BookingServices : includes
    Services ||--o{ BookingServices : included_as

    Rooms ||--o{ RoomInventories : contains
    InventoryItems ||--o{ RoomInventories : stored_as

    Users {
        int Id PK
        nvarchar Email UK
        varbinary PasswordHash
        varbinary PasswordSalt
        nvarchar FullName
        nvarchar Phone
        bit IsActive
        datetime2 CreatedAt
    }

    Roles {
        int Id PK
        nvarchar Name UK
        nvarchar Description
    }

    UserRoles {
        int UserId PK,FK
        int RoleId PK,FK
    }

    RoomTypes {
        int Id PK
        nvarchar Name UK
        nvarchar Description
        int BaseCapacity
        decimal BasePrice
    }

    Rooms {
        int Id PK
        nvarchar Number UK
        int RoomTypeId FK
        int Floor
        nvarchar Description
        nvarchar ImageUrl
        bit IsActive
    }

    BookingStatuses {
        int Id PK
        nvarchar Name UK
    }

    Bookings {
        int Id PK
        int UserId FK
        int RoomId FK
        int StatusId FK
        date CheckIn
        date CheckOut
        int GuestCount
        decimal TotalPrice
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }

    Services {
        int Id PK
        nvarchar Name UK
        nvarchar Description
        decimal Price
        bit IsActive
    }

    RoomServices {
        int RoomId PK,FK
        int ServiceId PK,FK
    }

    BookingServices {
        int BookingId PK,FK
        int ServiceId PK,FK
        int Quantity
        decimal UnitPrice
    }

    SeasonalPrices {
        int Id PK
        int RoomTypeId FK
        date StartDate
        date EndDate
        decimal Multiplier
    }

    InventoryItems {
        int Id PK
        nvarchar Name UK
        nvarchar Description
        nvarchar Unit
    }

    RoomInventories {
        int RoomId PK,FK
        int InventoryItemId PK,FK
        int Quantity
    }

    Messages {
        int Id PK
        int UserId FK
        nvarchar Text
        bit IsRead
        datetime2 CreatedAt
    }
```

## Обоснование 3НФ

### 1НФ
- Все значения атомарны (нет списков/массивов в колонках).
- Повторяющиеся группы вынесены в отдельные таблицы (`RoomServices`, `BookingServices`, `RoomInventories`, `UserRoles`).
- У каждой таблицы есть первичный ключ.

### 2НФ
- Для таблиц с одиночным PK (`Users`, `Roles`, `RoomTypes`, `Rooms`, `BookingStatuses`, `Bookings`, `Services`, `SeasonalPrices`, `InventoryItems`, `Messages`) неключевые атрибуты зависят от всего ключа.
- Для таблиц с составным PK неключевые атрибуты зависят от полного составного ключа:
  - `BookingServices.Quantity`, `BookingServices.UnitPrice` зависят от (`BookingId`, `ServiceId`);
  - `RoomInventories.Quantity` зависит от (`RoomId`, `InventoryItemId`);
  - в `UserRoles` и `RoomServices` неключевых атрибутов нет.

### 3НФ (устранение транзитивных зависимостей)
- **`RoomTypes`.** `BaseCapacity` и `BasePrice` — характеристики типа номера, а не конкретного номера. Если хранить их в `Rooms`, они зависели бы от `RoomTypeId` (неключевого атрибута), а не от `Rooms.Id`, и дублировались бы у каждого номера одного типа. В `Rooms` остался только `RoomTypeId` (FK).
- **`BookingStatuses`.** Статус — самостоятельная сущность с фиксированным набором значений. Вынесение статуса в справочник устраняет зависимость названия статуса от `StatusId` внутри `Bookings` и позволяет ссылаться на статус через FK (`StatusId`) без дублирования строк.
- **`UserRoles`.** У пользователя может быть несколько ролей, у роли — несколько пользователей. Хранение роли строкой или списком в `Users` нарушало бы 1НФ, а хранение атрибутов роли в `UserRoles` создало бы транзитивную зависимость от `RoleId`. Поэтому роли вынесены в `Roles`, а связь реализована промежуточной таблицей `UserRoles` с составным PK.
- **`RoomServices`.** Набор услуг, доступных в номере, — отношение M:N между `Rooms` и `Services`. Свойства услуги (название, цена) хранятся только в `Services`; в `RoomServices` лишь пара ключей (`RoomId`, `ServiceId`), что исключает дублирование описания услуг в `Rooms` и транзитивные зависимости.
- **`RoomInventories`.** Состав инвентаря номера — отношение M:N между `Rooms` и `InventoryItems` с атрибутом количества, который зависит от полного составного ключа (`RoomId`, `InventoryItemId`). Название и единица измерения предмета инвентаря хранятся только в `InventoryItems`, а не повторяются у каждого номера.
- **`SeasonalPrices`.** Сезонный коэффициент — правило ценообразования, привязанное к типу номера (`RoomTypeId`, `NULL` — глобальное правило для всех типов), а не к конкретному номеру. Привязка к `Room` дублировала бы одно и то же правило для всех номеров типа и создавала бы транзитивную зависимость через `RoomTypeId`; привязка к `RoomType` устраняет и то, и другое. Индекс по `(RoomTypeId, StartDate, EndDate)` ускоряет поиск действующего множителя.

### Допустимые snapshot-поля (не нарушение 3НФ)
- **`BookingServices.UnitPrice`** — снимок цены услуги на момент бронирования. Текущая цена хранится в `Services.Price` и может измениться позже, но историческая стоимость уже оформленной брони меняться не должна. Поэтому `UnitPrice` зависит от факта бронирования (`BookingId`, `ServiceId`), а не от `Services.Price`; это осознанная фиксация исторического значения, а не транзитивная зависимость.
- **`Bookings.TotalPrice`** — снимок итоговой стоимости брони на момент её создания (зависит от дат проживания, сезонных множителей и выбранных услуг, действовавших в момент расчёта). Пересчёт по текущим ценам при каждом чтении исказил бы историю и нарушил бы неизменяемость финансовой информации; поле является допустимой денормализацией (snapshot) для аудита и не заменяет хранение исходных данных (`CheckIn`, `CheckOut`, `RoomId`, строки `BookingServices`).

## Ключевые правила реализации

- Только ADO.NET (`SqlConnection`, `SqlCommand`, `SqlDataReader`, `SqlParameter`, `SqlTransaction`); все SQL-запросы параметризованные, значения никогда не подставляются в текст запроса конкатенацией или интерполяцией.
- Все асинхронные методы принимают `CancellationToken` и передают его в `OpenAsync`, `ExecuteReaderAsync`, `ExecuteNonQueryAsync`, `ExecuteScalarAsync`; `SqlDataReader` читается по именам столбцов с проверкой `IsDBNull`.
- `DateOnly` передаётся в параметры с типом `SqlDbType.Date`; `null` — как `DBNull.Value`; `IDENTITY` получается через `SCOPE_IDENTITY()`.
- `BookingRepository.CreateAsync` выполняется в одной транзакции с уровнем изоляции `IsolationLevel.Serializable`: проверка доступности, расчёт стоимости (по ночам с учётом сезонных множителей + услуги), вставка в `Bookings` и `BookingServices` со снимками цен, коммит; при любой ошибке — откат.
- Проверка доступности `IsRoomAvailableAsync`: номер занят, если существует бронь с блокирующим статусом (`Confirmed` или `CheckedIn`), для которой `CheckIn < @CheckOut AND CheckOut > @CheckIn` (пересечение полуоткрытых интервалов `[CheckIn, CheckOut)`; касание границ не считается пересечением).
- `CancelAsync` меняет статус на `Cancelled` только для брони, принадлежащей указанному пользователю, и только если дата заезда ещё в будущем; иначе бросает `InvalidOperationException`.
- `SeasonalPriceRepository.GetEffectiveMultiplierAsync` сначала ищет сезон, привязанный к типу номера, затем глобальный (`RoomTypeId IS NULL`), иначе возвращает `1.00`.
- `PasswordHasher`: PBKDF2 с SHA-256, 100 000 итераций, соль 16 байт, ключ 32 байта; проверка через `CryptographicOperations.FixedTimeEquals`.

---

## Веб-приложение (IttopHotel.Web)

Поверх библиотеки `IttopHotel.Data` реализовано ASP.NET Core MVC-приложение (.NET 8) с Razor Views и локальными файлами Bootstrap 5 (без CDN). ORM, Dapper и ASP.NET Core Identity не используются.

### Запуск веб-приложения

1. Поднять SQL Server:

   ```bash
   docker compose up -d
   ```

2. Собрать решение и запустить веб-приложение из корня репозитория:

   ```bash
   dotnet restore
   dotnet build
   dotnet run
   ```

   Корневой `IttopHotel.Run.csproj` — это launcher, который запускает `src/IttopHotel.Web/IttopHotel.Web.csproj`. При необходимости можно указать проект явно: `dotnet run --project src/IttopHotel.Web`.

3. Открыть в браузере `http://localhost:5000` или `https://localhost:5001` (адреса указаны в `src/IttopHotel.Web/Properties/launchSettings.json` / выводе `dotnet run`).

При старте приложение в рамках отдельного scope идемпотентно вызывает `DatabaseInitializer.InitializeAsync()` (создание БД, схемы и seed-данных), затем `SeedAdminAsync(...)` и создаёт тестового клиента. Повторный запуск безопасен.

### Учётные записи после seed

| Роль | Email | Пароль |
|------|-------|--------|
| Admin | `admin@ittop.local` | `Admin123!` |
| Customer | `customer@ittop.local` | `Customer123!` |

Дополнительно через `/Account/Register` можно зарегистрировать нового пользователя — ему всегда назначается только роль `Customer`.

### Маршруты

| Метод | Маршрут | Доступ | Назначение |
|-------|---------|--------|------------|
| GET | `/` | Все | Каталог активных номеров |
| GET | `/Home/About` | Все | Информация об отеле |
| GET | `/Home/Error`, `/Home/NotFound` | Все | Страницы ошибок 500 / 404 (также 403 через status code pages) |
| GET | `/Rooms`, `/Rooms?type=...` | Все | Список номеров с фильтром по типу |
| GET | `/Rooms/Details/{id}` | Все | Детали номера, услуги, инвентарь, форма бронирования для Customer |
| GET | `/Account/Register`, `/Account/Login`, `/Account/AccessDenied` | Анонимно | Формы регистрации/входа, страница 403 |
| POST | `/Account/Register`, `/Account/Login`, `/Account/Logout` | Анонимно | Регистрация, вход, выход (antiforgery) |
| GET | `/Bookings/Create?roomId={id}` | Customer | Форма бронирования |
| POST | `/Bookings/Create` | Customer | Создание брони (antiforgery) |
| GET | `/Bookings/MyBookings` | Customer | Брони текущего пользователя |
| POST | `/Bookings/Cancel/{id}` | Customer | Отмена своей брони (antiforgery) |
| GET | `/Bookings/Estimate?roomId=&checkIn=&checkOut=&serviceIds=` | Customer | JSON с предварительной стоимостью |
| GET | `/Messages/Create` | Customer | Форма обратной связи |
| POST | `/Messages/Create` | Customer | Отправка сообщения (antiforgery, лимит тела 16 КБ) |
| GET | `/Admin/AdminRooms` (+ `Details/{id}`, `Create`, `Edit/{id}`, `Delete/{id}`) | Admin | CRUD номеров, привязка услуг и инвентаря |
| POST | `/Admin/AdminRooms/Create`, `/Edit/{id}`, `/Delete/{id}` | Admin | Сохранение/удаление номера |
| GET | `/Admin/AdminBookings` | Admin | Все брони, фильтр по статусу и дате |
| POST | `/Admin/AdminBookings/ChangeStatus/{id}` | Admin | Смена статуса (Confirmed/Cancelled/CheckedIn/CheckedOut) |
| GET/POST | `/Admin/AdminServices` (`Create`, `Edit/{id}`, `Delete/{id}`) | Admin | CRUD услуг |
| GET/POST | `/Admin/AdminSeasonalPrices` (`Create`, `Edit/{id}`, `Delete/{id}`) | Admin | CRUD сезонных множителей |
| GET/POST | `/Admin/AdminInventory` (`Create`, `Edit/{id}`, `Delete/{id}`) | Admin | CRUD инвентаря и привязка к номерам |
| GET | `/Admin/AdminMessages` (+ `?onlyUnread=true`) | Admin | Список сообщений с фильтром непрочитанных |
| POST | `/Admin/AdminMessages/MarkAsRead/{id}` | Admin | Отметить сообщение прочитанным |

### Архитектура веб-слоя

```text
Razor View / HttpContext
        ↓
Controller (Home, Rooms, Account, Bookings, Messages, Admin/*)
        ↓
Services (ICurrentUser, IBookingService, IPriceCalculator, ICatalogService)
        ↓
Repositories IttopHotel.Data (IUserRepository, IRoomRepository, IBookingRepository, ...)
        ↓
ADO.NET (Microsoft.Data.SqlClient) → SQL Server 2022
```

- **Контроллеры** валидируют `ViewModel` с DataAnnotations, берут `userId` только из `ICurrentUser` (claim `ClaimTypes.NameIdentifier`), проверяют владение бронью и возвращают 404 для несуществующих ресурсов. Прямых SQL-запросов в веб-слое нет — только репозитории через сервисы.
- **Сервисы**: `BookingService` инкапсулирует создание/отмену/смену статуса брони и возвращает `BookingResult` с ошибкой вместо исключения; `PriceCalculator` считает стоимость по ночам с сезонными множителями и услугами; `CatalogService` собирает ViewModel-и каталога и деталей номера; `CurrentUser` читает claims.
- **ViewModel-и** отделены от доменных моделей (защита от overposting): формы регистрации/входа, бронирования, сообщения и админские формы используют собственные классы.
- **DI**: `DbConnectionFactory` — singleton, репозитории и сервисы — scoped. Подключение берётся из `ConnectionStrings:Default` (`appsettings.json`), для тестов — `appsettings.Test.json` с БД `IttopHotel_WebTests`.
- **Аутентификация**: собственная cookie-схема `Cookies` поверх таблиц `Users`/`Roles`/`UserRoles`. Claims: `NameIdentifier` (Id пользователя), `Name` (email), по одному `Role` на каждую роль из `UserRepository.GetRolesAsync`. Cookie: HttpOnly, SameSite=Lax, SecurePolicy=SameAsRequest, срок 7 дней, sliding expiration.
- **Авторизация**: `[Authorize(Roles = "Admin")]` на всех `Admin/*Controller`, `[Authorize(Roles = "Customer")]` на `BookingsController` и `MessagesController`, `[AllowAnonymous]` на публичных действиях. При нехватке прав возвращается 403.
- **Безопасность**: `[ValidateAntiForgeryToken]` на всех POST, проверка владения бронью по `ClaimTypes.NameIdentifier`, лимит размера тела формы сообщения, пароли и хеши не логируются.
- **Обработка ошибок**: в production — `UseExceptionHandler("/Home/Error")`, кастомная 404 через `UseStatusCodePagesWithReExecute("/Home/NotFound", "?code={0}")`, ошибки бизнес-логики — через `TempData["Error"]` и редирект.

### Почему не используется ASP.NET Core Identity

Требование проекта — работать напрямую с готовой схемой БД (`Users`, `Roles`, `UserRoles`, собственный `PasswordHasher` на PBKDF2-SHA256 в `IttopHotel.Data`) и репозиториями на ADO.NET, без ORM. ASP.NET Core Identity навязывает собственные таблицы (`AspNetUsers`, `AspNetRoles`, ...), менеджеры и зависимости от EF Core/Store-абстракций, что дублировало бы существующую модель данных. Собственная cookie-схема `Cookies` с claims из `UserRepository.GetRolesAsync` полностью покрывает требования по входу, ролям и сроку действия сессии.

### Тесты веб-слоя

```bash
dotnet test IttopHotel.sln
```

- `tests/IttopHotel.Web.Tests` использует `WebApplicationFactory<Program>` и отдельную БД `IttopHotel_WebTests` (строка подключения в `appsettings.Test.json`, БД пересоздаётся перед запуском каждого тестового класса).
- Покрыты: регистрация/логин/логаут и роли (`AccountFlowTests`), доступ анонимного пользователя/Customer/Admin (`AuthorizationTests`), создание брони, занятые даты, отмена своей/чужой брони, расчёт стоимости с сезоном и услугами (`BookingFlowTests`), CRUD админки и смена статуса брони (`AdminCrudTests`).
