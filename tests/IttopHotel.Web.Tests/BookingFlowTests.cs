using System.Net;
using Microsoft.Extensions.DependencyInjection;
using IttopHotel.Data.Models;
using IttopHotel.Data.Repositories;

namespace IttopHotel.Web.Tests;

public sealed class BookingFlowTests : IClassFixture<WebTestFixture>
{
    private readonly WebTestFixture _fixture;

    public BookingFlowTests(WebTestFixture fixture)
    {
        _fixture = fixture;
    }

    private async Task<HttpClient> CreateCustomerClientAsync()
    {
        string email = $"booker_{Guid.NewGuid():N}@test.local";
        HttpClient client = _fixture.CreateClient();
        HttpResponseMessage response = await TestHttp.RegisterAsync(client, email, "Pass123!", "Бронирующий Клиент");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return client;
    }

    private static Task<HttpResponseMessage> PostBookingAsync(HttpClient client, int roomId, string checkIn, string checkOut, params (string Key, string Value)[] extra)
    {
        var fields = new List<(string, string)>
        {
            ("RoomId", roomId.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            ("CheckIn", checkIn),
            ("CheckOut", checkOut),
            ("GuestCount", "2")
        };
        fields.AddRange(extra);
        return TestHttp.PostFormAsync(client, "/Bookings/Create", $"/Bookings/Create?roomId={roomId}", fields.ToArray());
    }

    private async Task<Booking?> FindBookingAsync(int roomId, DateOnly checkIn, DateOnly checkOut)
    {
        using IServiceScope scope = _fixture.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IBookingRepository>();
        IReadOnlyList<Booking> all = await repository.GetAllAsync();
        return all.FirstOrDefault(booking => booking.RoomId == roomId && booking.CheckIn == checkIn && booking.CheckOut == checkOut);
    }

    [Fact]
    public async Task Customer_CreatesBooking_ForAvailableDates()
    {
        HttpClient client = await CreateCustomerClientAsync();
        HttpResponseMessage response = await PostBookingAsync(client, 1, "2031-05-10", "2031-05-12", ("SelectedServiceIds", "2"));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.EndsWith("/Bookings/MyBookings", response.Headers.Location?.OriginalString, StringComparison.Ordinal);

        HttpResponseMessage myBookings = await client.GetAsync("/Bookings/MyBookings");
        Assert.Equal(HttpStatusCode.OK, myBookings.StatusCode);
        string body = await TestHttp.ReadBodyAsync(myBookings);
        Assert.Contains("10.05.2031", body);

        Booking? booking = await FindBookingAsync(1, new DateOnly(2031, 5, 10), new DateOnly(2031, 5, 12));
        Assert.NotNull(booking);
        Assert.Equal(1, booking!.StatusId);
        Assert.Equal(7500m, booking.TotalPrice);
    }

    [Fact]
    public async Task EstimateAndBooking_IncludeSeasonalMultiplierAndServices()
    {
        using (IServiceScope scope = _fixture.CreateScope())
        {
            var seasonalRepository = scope.ServiceProvider.GetRequiredService<ISeasonalPriceRepository>();
            await seasonalRepository.CreateAsync(new SeasonalPrice
            {
                RoomTypeId = 1,
                StartDate = new DateOnly(2032, 1, 1),
                EndDate = new DateOnly(2032, 1, 5),
                Multiplier = 2.00m
            });
        }

        HttpClient client = await CreateCustomerClientAsync();
        HttpResponseMessage estimate = await client.GetAsync("/Bookings/Estimate?roomId=1&checkIn=2032-01-01&checkOut=2032-01-03&serviceIds=2");
        Assert.Equal(HttpStatusCode.OK, estimate.StatusCode);
        string estimateJson = await TestHttp.ReadBodyAsync(estimate);
        Assert.Contains("14500", estimateJson);

        HttpResponseMessage create = await PostBookingAsync(client, 1, "2032-01-01", "2032-01-03", ("SelectedServiceIds", "2"));
        Assert.Equal(HttpStatusCode.Redirect, create.StatusCode);

        Booking? booking = await FindBookingAsync(1, new DateOnly(2032, 1, 1), new DateOnly(2032, 1, 3));
        Assert.NotNull(booking);
        Assert.Equal(14500m, booking!.TotalPrice);
    }

    [Fact]
    public async Task Customer_CannotBookOccupiedDates()
    {
        HttpClient firstClient = await CreateCustomerClientAsync();
        HttpResponseMessage first = await PostBookingAsync(firstClient, 1, "2031-06-10", "2031-06-12");
        Assert.Equal(HttpStatusCode.Redirect, first.StatusCode);

        HttpClient secondClient = await CreateCustomerClientAsync();
        HttpResponseMessage second = await PostBookingAsync(secondClient, 1, "2031-06-10", "2031-06-12");
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        string body = await TestHttp.ReadBodyAsync(second);
        Assert.Contains("занят", body, StringComparison.OrdinalIgnoreCase);

        using IServiceScope scope = _fixture.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IBookingRepository>();
        IReadOnlyList<Booking> all = await repository.GetAllAsync();
        int count = all.Count(booking => booking.RoomId == 1
            && booking.CheckIn == new DateOnly(2031, 6, 10)
            && booking.CheckOut == new DateOnly(2031, 6, 12));
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task Customer_CannotCancelForeignBooking()
    {
        HttpClient owner = await CreateCustomerClientAsync();
        HttpResponseMessage create = await PostBookingAsync(owner, 2, "2031-07-10", "2031-07-12");
        Assert.Equal(HttpStatusCode.Redirect, create.StatusCode);

        Booking? booking = await FindBookingAsync(2, new DateOnly(2031, 7, 10), new DateOnly(2031, 7, 12));
        Assert.NotNull(booking);

        HttpClient intruder = await CreateCustomerClientAsync();
        HttpResponseMessage cancel = await TestHttp.PostFormAsync(intruder, $"/Bookings/Cancel/{booking!.Id}", "/Bookings/MyBookings");
        Assert.True(cancel.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound);

        Booking? after = await FindBookingAsync(2, new DateOnly(2031, 7, 10), new DateOnly(2031, 7, 12));
        Assert.NotNull(after);
        Assert.Equal(1, after!.StatusId);
    }

    [Fact]
    public async Task Customer_CancelsOwnBooking()
    {
        HttpClient owner = await CreateCustomerClientAsync();
        HttpResponseMessage create = await PostBookingAsync(owner, 2, "2031-08-10", "2031-08-12");
        Assert.Equal(HttpStatusCode.Redirect, create.StatusCode);

        Booking? booking = await FindBookingAsync(2, new DateOnly(2031, 8, 10), new DateOnly(2031, 8, 12));
        Assert.NotNull(booking);

        HttpResponseMessage cancel = await TestHttp.PostFormAsync(owner, $"/Bookings/Cancel/{booking!.Id}", "/Bookings/MyBookings");
        Assert.Equal(HttpStatusCode.Redirect, cancel.StatusCode);

        Booking? after = await FindBookingAsync(2, new DateOnly(2031, 8, 10), new DateOnly(2031, 8, 12));
        Assert.NotNull(after);
        Assert.Equal(2, after!.StatusId);
    }
}
