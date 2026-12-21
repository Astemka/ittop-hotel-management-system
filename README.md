# IttopHotel.Data

Библиотека доступа к данным для системы управления отелем (`IttopHotel`). Реализация на чистом ADO.NET (`Microsoft.Data.SqlClient`) без ORM. Схема БД приведена к 3НФ.

## Назначение

Проект предоставляет:
- SQL-схему SQL Server (LocalDB) для домена отеля;
- инициализатор БД (создание БД, применение схемы/seed, создание администратора);
- POCO-модели;
- репозитории на ADO.NET для работы с пользователями, ролями, номерами, бронированиями, услугами, сезонными ценами, инвентарём и сообщениями.

## Технологии

- .NET 8 / C# 12
- `Microsoft.Data.SqlClient`
- SQL Server LocalDB (`(localdb)\MSSQLLocalDB`)
- xUnit (тесты)
- ORM/микро-ORM не используются

## Структура решения

```text
ittop-hotel-management-system/
├── IttopHotel.sln
├── src/
│   └── IttopHotel.Data/
│       ├── IttopHotel.Data.csproj
│       ├── DbConnectionFactory.cs
│       ├── DatabaseInitializer.cs
│       ├── Scripts/
│       │   ├── 01_create_schema.sql
│       │   └── 02_seed_data.sql
│       ├── Models/
│       ├── Repositories/
│       └── Security/PasswordHasher.cs
├── tests/
│   └── IttopHotel.Data.Tests/
└── README.md
```

## Схема БД (таблицы)

Всего 14 таблиц (в соответствии с перечнем спецификации):

1. `Users` — пользователи (email, хеш/соль пароля, ФИО, телефон, активность).
2. `Roles` — роли.
3. `UserRoles` — связь M:N пользователей и ролей.
4. `RoomTypes` — типы номеров (вместимость, базовая цена).
5. `Rooms` — номера (номер, тип, этаж, описание, активность).
6. `BookingStatuses` — справочник статусов брони.
7. `Bookings` — бронирования (пользователь, номер, даты, гости, итоговая цена, статус).
8. `Services` — услуги.
9. `RoomServices` — связь M:N номеров и услуг.
10. `BookingServices` — услуги в брони (количество, snapshot цены).
11. `SeasonalPrices` — сезонные коэффициенты цен (для типа номера или глобальные).
12. `InventoryItems` — справочник инвентаря.
13. `RoomInventories` — связь M:N номеров и инвентаря (количество).
14. `Messages` — сообщения обратной связи.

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
- Все поля атомарны (нет списков/массивов в колонках).
- Повторяющиеся группы вынесены в отдельные таблицы (`RoomServices`, `BookingServices`, `RoomInventories`, `UserRoles`).
- У каждой таблицы есть первичный ключ.

### 2НФ
- Для таблиц с одиночным PK (`Users`, `Rooms`, `Bookings` и т.д.) неключевые атрибуты зависят от всего ключа (т.е. от самого PK).
- Для таблиц с составным PK (`UserRoles`, `RoomServices`, `BookingServices`, `RoomInventories`) неключевые атрибуты зависят от полного составного ключа:
  - `BookingServices.Quantity`, `BookingServices.UnitPrice` зависят от (`BookingId`, `ServiceId`);
  - `RoomInventories.Quantity` зависит от (`RoomId`, `InventoryItemId`);
  - в `UserRoles` и `RoomServices` неключевых атрибутов нет.

### 3НФ (устранение транзитивных зависимостей)
- `BaseCapacity` и `BasePrice` вынесены в `RoomTypes`, а `Rooms` хранит только `RoomTypeId`. Это устраняет зависимость атрибутов номера от типа через дублирование в `Rooms`.
- Статус брони вынесен в справочник `BookingStatuses`, `Bookings` хранит только `StatusId` (без строкового статуса в самой брони).
- Роли пользователей вынесены в `Roles` и связку `UserRoles` (M:N), вместо хранения роли/ролей прямо в `Users`.
- Услуги номеров вынесены в `Services` и связку `RoomServices` (M:N), без повторяющихся полей услуг в `Rooms`.
- Инвентарь вынесен в `InventoryItems` и связку `RoomInventories` (M:N), без дублирования состава инвентаря в `Rooms`.
- Сезонные цены вынесены в `SeasonalPrices` и привязаны к `RoomTypeId` (или `NULL` для глобального правила), а не к конкретному номеру, что исключает дублирование сезонных правил по номерам одного типа.

### Допустимые snapshot-поля (не нарушение 3НФ)
- `BookingServices.UnitPrice` — снимок цены услуги на момент бронирования. Текущая цена в `Services.Price` может измениться позже, но историческая стоимость брони должна сохраняться.
- `Bookings.TotalPrice` — снимок итоговой стоимости бронирования на момент создания (зависит от дат, сезонных коэффициентов и выбранных услуг на момент расчёта). Это денормализация для исторической неизменяемости/аудита, допустимая в предметной области.

## Ключевые правила реализации

- Только ADO.NET (`SqlConnection`, `SqlCommand`, `SqlDataReader`, `SqlParameter`, `SqlTransaction`).
- Все SQL-запросы параметризованные.
- `CancellationToken` поддерживается в async-методах.
- `DateOnly` передаётся как `SqlDbType.Date`.
- `BookingRepository.CreateAsync` выполняется в транзакции `IsolationLevel.Serializable` с проверкой пересечения дат.
- Проверка доступности: конфликт, если существует бронь в статусах `Confirmed`/`CheckedIn` и интервалы `[CheckIn, CheckOut)` пересекаются (`CheckIn < @CheckOut AND CheckOut > @CheckIn`).

## Строка подключения по умолчанию

```text
Server=(localdb)\MSSQLLocalDB;Database=IttopHotel;Trusted_Connection=True;TrustServerCertificate=True;
```

## Инициализация БД

`DatabaseInitializer` выполняет идемпотентно:
- создание БД `IttopHotel` (если отсутствует);
- применение `Scripts/01_create_schema.sql`;
- применение `Scripts/02_seed_data.sql`;
- создание/проверку администратора (`admin@ittop.local`).

Учётные данные администратора по умолчанию (seed в коде):
- Email: `admin@ittop.local`
- Пароль: `Admin123!`

## Запуск

Требования: установлен .NET SDK 8+ (проект таргетится `net8.0`) и SQL Server LocalDB.

```powershell
dotnet restore
dotnet build
dotnet test
```

Тесты используют отдельную БД `IttopHotel_Tests` (строка подключения в `tests/IttopHotel.Data.Tests/appsettings.Test.json`) и пересоздают её перед прогоном.

## Примечание по ТЗ

В тексте спецификации указано "таблиц всего 13", но перечнем перечислены 14 таблиц (включая и `RoomInventories`, и `Messages`). В реализации созданы все таблицы из перечня спецификации (14).
