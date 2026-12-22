using System.Net;

namespace IttopHotel.Web.Tests;

public sealed class AuthorizationTests : IClassFixture<WebTestFixture>
{
    private readonly WebTestFixture _fixture;

    public AuthorizationTests(WebTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Anonymous_GetMyBookings_RedirectsToLogin()
    {
        HttpClient client = _fixture.CreateClient();
        HttpResponseMessage response = await client.GetAsync("/Bookings/MyBookings");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/Login", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Customer_CannotAccessAdminRooms()
    {
        HttpClient client = _fixture.CreateClient();
        HttpResponseMessage login = await TestHttp.LoginAsync(client, "customer@ittop.local", "Customer123!");
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

        HttpResponseMessage response = await client.GetAsync("/Admin/AdminRooms");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CanAccessAdminRooms()
    {
        HttpClient client = _fixture.CreateClient();
        HttpResponseMessage login = await TestHttp.LoginAsync(client, "admin@ittop.local", "Admin123!");
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

        HttpResponseMessage response = await client.GetAsync("/Admin/AdminRooms");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string body = await TestHttp.ReadBodyAsync(response);
        Assert.Contains("Номера", body);
    }
}
