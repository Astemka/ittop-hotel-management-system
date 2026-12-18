# Техническое ТЗ

## 1. Архитектура

Классическая трёхуровневая MVC-архитектура:

- **Presentation** — Controllers, Views, ViewModels.
- **Business Logic** — Services (бизнес-логика: расчёт цены, проверка доступности).
- **Data Access** — EF Core DbContext + репозитории (при необходимости).

### 1.1. Структура проекта

```text
IttopHotel/
├── Controllers/
│   ├── AccountController.cs
│   ├── HomeController.cs
│   ├── RoomsController.cs
│   ├── BookingsController.cs
│   ├── MessagesController.cs
│   └── Admin/
│       ├── AdminRoomsController.cs
│       ├── AdminBookingsController.cs
│       ├── AdminServicesController.cs
│       ├── AdminSeasonalPricesController.cs
│       ├── AdminInventoryController.cs
│       └── AdminMessagesController.cs
├── Models/
│   ├── ApplicationUser.cs
│   ├── Room.cs
│   ├── Booking.cs
│   ├── Service.cs
│   ├── SeasonalPrice.cs
│   ├── InventoryItem.cs
│   ├── Message.cs
│   └── Enums/BookingStatus.cs
├── ViewModels/
├── Services/
│   ├── IBookingService.cs / BookingService.cs
│   ├── IPriceCalculator.cs / PriceCalculator.cs
│   └── IRoomService.cs / RoomService.cs
├── Data/
│   ├── ApplicationDbContext.cs
│   └── SeedData.cs
├── Views/
└── wwwroot/
