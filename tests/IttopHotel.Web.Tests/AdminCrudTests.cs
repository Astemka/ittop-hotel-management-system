using System.Globalization;
using System.Net;
using Microsoft.Extensions.DependencyInjection;
using IttopHotel.Data.Models;
using IttopHotel.Data.Repositories;

namespace IttopHotel.Web.Tests;

public sealed class AdminCrudTests : IClassFixture<WebTestFixture>
{
    private readonly WebTestFixture _fixture;

    public AdminCrudTests(WebTestFixture fixture)
    {
        _fixture = fixture;
    }

    private async Task<HttpClient> CreateAdminClientAsync()
    {
        HttpClient client = _fixture.CreateClient();
        HttpResponseMessage response = await TestHttp.LoginAsync(client, "admin@ittop.local", "Admin123!");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return client;
    }

    [Fact]
    public async Task Admin_CanCrudRoomServiceSeasonAndInventory()
    {
        HttpClient admin = await CreateAdminClientAsync();
        string unique = Guid.NewGuid().ToString("N")[..8];

        // Service CRUD
        string serviceName = $"Услуга {unique}";
        HttpResponseMessage createService = await TestHttp.PostFormAsync(
            admin,
            "/Admin/AdminServices/Create",
            "/Admin/AdminServices/Create",
            ("Name", serviceName),
            ("Description", "Описание услуги"),
            ("Price", "199.50"),
            ("IsActive", "true"));
        Assert.Equal(HttpStatusCode.Redirect, createService.StatusCode);

        int serviceId;
        using (IServiceScope scope = _fixture.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IServiceRepository>();
            Service? service = (await repository.GetAllAsync()).FirstOrDefault(s => s.Name == serviceName);
            Assert.NotNull(service);
            serviceId = service!.Id;
            Assert.Equal(199.50m, service.Price);
        }

        string editedServiceName = $"Услуга {unique} ред.";
        HttpResponseMessage editService = await TestHttp.PostFormAsync(
            admin,
            $"/Admin/AdminServices/Edit/{serviceId}",
            $"/Admin/AdminServices/Edit/{serviceId}",
            ("Name", editedServiceName),
            ("Description", "Новое описание"),
            ("Price", "250.00"),
            ("IsActive", "true"));
        Assert.Equal(HttpStatusCode.Redirect, editService.StatusCode);
        using (IServiceScope scope = _fixture.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IServiceRepository>();
            Service? service = await repository.GetByIdAsync(serviceId);
            Assert.NotNull(service);
            Assert.Equal(editedServiceName, service!.Name);
            Assert.Equal(250.00m, service.Price);
        }

        HttpResponseMessage deleteService = await TestHttp.PostFormAsync(
            admin,
            $"/Admin/AdminServices/Delete/{serviceId}",
            $"/Admin/AdminServices/Delete/{serviceId}");
        Assert.Equal(HttpStatusCode.Redirect, deleteService.StatusCode);
        using (IServiceScope scope = _fixture.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IServiceRepository>();
            Assert.Null(await repository.GetByIdAsync(serviceId));
        }

        // Room CRUD
        string roomNumber = $"T{unique[..5]}";
        HttpResponseMessage createRoom = await TestHttp.PostFormAsync(
            admin,
            "/Admin/AdminRooms/Create",
            "/Admin/AdminRooms/Create",
            ("Number", roomNumber),
            ("RoomTypeId", "1"),
            ("Floor", "3"),
            ("Description", "Тестовый номер"),
            ("ImageUrl", ""),
            ("IsActive", "true"),
            ("SelectedServiceIds", "1"));
        Assert.Equal(HttpStatusCode.Redirect, createRoom.StatusCode);

        int roomId;
        using (IServiceScope scope = _fixture.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IRoomRepository>();
            Room? room = (await repository.GetAllAsync(onlyActive: false)).FirstOrDefault(r => r.Number == roomNumber);
            Assert.NotNull(room);
            roomId = room!.Id;
            Assert.Equal(3, room.Floor);
            IReadOnlyList<Service> services = await repository.GetServicesAsync(roomId);
            Assert.Contains(services, s => s.Id == 1);
        }

        HttpResponseMessage editRoom = await TestHttp.PostFormAsync(
            admin,
            $"/Admin/AdminRooms/Edit/{roomId}",
            $"/Admin/AdminRooms/Edit/{roomId}",
            ("Number", roomNumber),
            ("RoomTypeId", "2"),
            ("Floor", "5"),
            ("Description", "Обновлённый номер"),
            ("ImageUrl", ""),
            ("IsActive", "true"),
            ("SelectedServiceIds", "2"));
        Assert.Equal(HttpStatusCode.Redirect, editRoom.StatusCode);
        using (IServiceScope scope = _fixture.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IRoomRepository>();
            Room? room = await repository.GetByIdAsync(roomId);
            Assert.NotNull(room);
            Assert.Equal(2, room!.RoomTypeId);
            Assert.Equal(5, room.Floor);
            IReadOnlyList<Service> services = await repository.GetServicesAsync(roomId);
            Assert.Contains(services, s => s.Id == 2);
            Assert.DoesNotContain(services, s => s.Id == 1);
        }

        HttpResponseMessage deleteRoom = await TestHttp.PostFormAsync(
            admin,
            $"/Admin/AdminRooms/Delete/{roomId}",
            $"/Admin/AdminRooms/Delete/{roomId}");
        Assert.Equal(HttpStatusCode.Redirect, deleteRoom.StatusCode);
        using (IServiceScope scope = _fixture.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IRoomRepository>();
            Assert.Null(await repository.GetByIdAsync(roomId));
        }

        // SeasonalPrice CRUD
        HttpResponseMessage createSeason = await TestHttp.PostFormAsync(
            admin,
            "/Admin/AdminSeasonalPrices/Create",
            "/Admin/AdminSeasonalPrices/Create",
            ("RoomTypeId", "1"),
            ("StartDate", "2035-01-01"),
            ("EndDate", "2035-02-01"),
            ("Multiplier", "1.50"));
        Assert.Equal(HttpStatusCode.Redirect, createSeason.StatusCode);

        int seasonId;
        using (IServiceScope scope = _fixture.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<ISeasonalPriceRepository>();
            SeasonalPrice? price = (await repository.GetAllAsync())
                .FirstOrDefault(p => p.StartDate == new DateOnly(2035, 1, 1) && p.RoomTypeId == 1);
            Assert.NotNull(price);
            seasonId = price!.Id;
            Assert.Equal(1.50m, price.Multiplier);
        }

        HttpResponseMessage editSeason = await TestHttp.PostFormAsync(
            admin,
            $"/Admin/AdminSeasonalPrices/Edit/{seasonId}",
            $"/Admin/AdminSeasonalPrices/Edit/{seasonId}",
            ("RoomTypeId", ""),
            ("StartDate", "2035-01-01"),
            ("EndDate", "2035-03-01"),
            ("Multiplier", "2.00"));
        Assert.Equal(HttpStatusCode.Redirect, editSeason.StatusCode);
        using (IServiceScope scope = _fixture.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<ISeasonalPriceRepository>();
            SeasonalPrice? price = await repository.GetByIdAsync(seasonId);
            Assert.NotNull(price);
            Assert.Null(price!.RoomTypeId);
            Assert.Equal(new DateOnly(2035, 3, 1), price.EndDate);
            Assert.Equal(2.00m, price.Multiplier);
        }

        HttpResponseMessage deleteSeason = await TestHttp.PostFormAsync(
            admin,
            $"/Admin/AdminSeasonalPrices/Delete/{seasonId}",
            $"/Admin/AdminSeasonalPrices/Delete/{seasonId}");
        Assert.Equal(HttpStatusCode.Redirect, deleteSeason.StatusCode);
        using (IServiceScope scope = _fixture.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<ISeasonalPriceRepository>();
            Assert.Null(await repository.GetByIdAsync(seasonId));
        }

        // Inventory CRUD
        string inventoryName = $"Инвентарь {unique}";
        HttpResponseMessage createInventory = await TestHttp.PostFormAsync(
            admin,
            "/Admin/AdminInventory/Create",
            "/Admin/AdminInventory/Create",
            ("Name", inventoryName),
            ("Description", "Тестовая позиция"),
            ("Unit", "шт"));
        Assert.Equal(HttpStatusCode.Redirect, createInventory.StatusCode);

        int inventoryId;
        using (IServiceScope scope = _fixture.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IInventoryRepository>();
            InventoryItem? item = (await repository.GetAllAsync()).FirstOrDefault(i => i.Name == inventoryName);
            Assert.NotNull(item);
            inventoryId = item!.Id;
        }

        HttpResponseMessage editInventory = await TestHttp.PostFormAsync(
            admin,
            $"/Admin/AdminInventory/Edit/{inventoryId}",
            $"/Admin/AdminInventory/Edit/{inventoryId}",
            ("Name", inventoryName + " ред."),
            ("Description", "Обновлённая позиция"),
            ("Unit", "компл."));
        Assert.Equal(HttpStatusCode.Redirect, editInventory.StatusCode);
        using (IServiceScope scope = _fixture.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IInventoryRepository>();
            InventoryItem? item = await repository.GetByIdAsync(inventoryId);
            Assert.NotNull(item);
            Assert.Equal("компл.", item!.Unit);
        }

        HttpResponseMessage deleteInventory = await TestHttp.PostFormAsync(
            admin,
            $"/Admin/AdminInventory/Delete/{inventoryId}",
            $"/Admin/AdminInventory/Delete/{inventoryId}");
        Assert.Equal(HttpStatusCode.Redirect, deleteInventory.StatusCode);
        using (IServiceScope scope = _fixture.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IInventoryRepository>();
            Assert.Null(await repository.GetByIdAsync(inventoryId));
        }
    }

    [Fact]
    public async Task Admin_CanChangeBookingStatus()
    {
        string email = $"status_{Guid.NewGuid():N}@test.local";
        HttpClient customer = _fixture.CreateClient();
        HttpResponseMessage register = await TestHttp.RegisterAsync(customer, email, "Pass123!", "Клиент Статус");
        Assert.Equal(HttpStatusCode.Redirect, register.StatusCode);

        HttpResponseMessage bookingResponse = await TestHttp.PostFormAsync(
            customer,
            "/Bookings/Create",
            "/Bookings/Create?roomId=3",
            ("RoomId", "3"),
            ("CheckIn", "2031-09-10"),
            ("CheckOut", "2031-09-12"),
            ("GuestCount", "2"));
        Assert.Equal(HttpStatusCode.Redirect, bookingResponse.StatusCode);

        Booking? booking;
        using (IServiceScope scope = _fixture.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IBookingRepository>();
            booking = (await repository.GetAllAsync()).FirstOrDefault(b =>
                b.RoomId == 3 && b.CheckIn == new DateOnly(2031, 9, 10) && b.CheckOut == new DateOnly(2031, 9, 12));
        }
        Assert.NotNull(booking);

        HttpClient admin = await CreateAdminClientAsync();
        HttpResponseMessage change = await TestHttp.PostFormAsync(
            admin,
            $"/Admin/AdminBookings/ChangeStatus/{booking!.Id}",
            "/Admin/AdminBookings",
            ("statusId", "3"));
        Assert.Equal(HttpStatusCode.Redirect, change.StatusCode);

        using (IServiceScope scope = _fixture.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IBookingRepository>();
            Booking? updated = await repository.GetByIdAsync(booking.Id);
            Assert.NotNull(updated);
            Assert.Equal(3, updated!.StatusId);
        }
    }

    [Fact]
    public async Task Admin_CanReadMessagesAndMarkAsRead()
    {
        string email = $"msg_{Guid.NewGuid():N}@test.local";
        HttpClient customer = _fixture.CreateClient();
        HttpResponseMessage register = await TestHttp.RegisterAsync(customer, email, "Pass123!", "Клиент Сообщений");
        Assert.Equal(HttpStatusCode.Redirect, register.StatusCode);

        HttpResponseMessage send = await TestHttp.PostFormAsync(
            customer,
            "/Messages/Create",
            "/Messages/Create",
            ("Text", "Тестовое сообщение администратору"));
        Assert.Equal(HttpStatusCode.Redirect, send.StatusCode);

        int messageId;
        using (IServiceScope scope = _fixture.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IMessageRepository>();
            Message? message = (await repository.GetAllAsync()).FirstOrDefault(m => m.Text == "Тестовое сообщение администратору");
            Assert.NotNull(message);
            messageId = message!.Id;
            Assert.False(message.IsRead);
        }

        HttpClient admin = await CreateAdminClientAsync();
        HttpResponseMessage index = await admin.GetAsync("/Admin/AdminMessages?onlyUnread=true");
        Assert.Equal(HttpStatusCode.OK, index.StatusCode);

        HttpResponseMessage mark = await TestHttp.PostFormAsync(
            admin,
            $"/Admin/AdminMessages/MarkAsRead/{messageId}",
            "/Admin/AdminMessages",
            ("onlyUnread", "false"));
        Assert.Equal(HttpStatusCode.Redirect, mark.StatusCode);

        using (IServiceScope scope = _fixture.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IMessageRepository>();
            IReadOnlyList<Message> unread = await repository.GetAllAsync(onlyUnread: true);
            Assert.DoesNotContain(unread, m => m.Id == messageId);
        }
    }
}
