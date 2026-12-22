using System.Net;
using Microsoft.Extensions.DependencyInjection;
using IttopHotel.Data.Models;
using IttopHotel.Data.Repositories;

namespace IttopHotel.Web.Tests;

public sealed class AccountFlowTests : IClassFixture<WebTestFixture>
{
    private readonly WebTestFixture _fixture;

    public AccountFlowTests(WebTestFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Register_CreatesUserWithCustomerRole_AndRejectsDuplicateEmail()
    {
        string email = $"customer_{Guid.NewGuid():N}@test.local";
        HttpClient client = _fixture.CreateClient();

        HttpResponseMessage response = await TestHttp.RegisterAsync(client, email, "Pass123!", "Иван Тестов");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.True(TestHttp.HasAuthCookie(response));

        using (IServiceScope scope = _fixture.CreateScope())
        {
            var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
            User? user = await userRepository.GetByEmailAsync(email);
            Assert.NotNull(user);
            IReadOnlyList<string> roles = await userRepository.GetRolesAsync(user!.Id);
            Assert.Contains("Customer", roles);
            Assert.DoesNotContain("Admin", roles);
        }

        HttpClient duplicateClient = _fixture.CreateClient();
        HttpResponseMessage duplicate = await TestHttp.RegisterAsync(duplicateClient, email, "Pass123!", "Другой Пользователь");
        Assert.Equal(HttpStatusCode.OK, duplicate.StatusCode);
        string body = await TestHttp.ReadBodyAsync(duplicate);
        Assert.Contains("уже существует", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Login_WithValidPassword_RedirectsAndSetsCookie_InvalidReturnsError()
    {
        HttpClient client = _fixture.CreateClient();
        HttpResponseMessage valid = await TestHttp.LoginAsync(client, "customer@ittop.local", "Customer123!");

        Assert.Equal(HttpStatusCode.Redirect, valid.StatusCode);
        Assert.True(TestHttp.HasAuthCookie(valid));

        HttpClient invalidClient = _fixture.CreateClient();
        HttpResponseMessage invalid = await TestHttp.LoginAsync(invalidClient, "customer@ittop.local", "WrongPassword1");
        Assert.Equal(HttpStatusCode.OK, invalid.StatusCode);
        string body = await TestHttp.ReadBodyAsync(invalid);
        Assert.Contains("Неверный email или пароль", body);
    }

    [Fact]
    public async Task Logout_ClearsCookieAndBlocksProtectedPages()
    {
        string email = $"logout_{Guid.NewGuid():N}@test.local";
        HttpClient client = _fixture.CreateClient();
        HttpResponseMessage register = await TestHttp.RegisterAsync(client, email, "Pass123!");
        Assert.Equal(HttpStatusCode.Redirect, register.StatusCode);

        HttpResponseMessage logout = await TestHttp.PostFormAsync(client, "/Account/Logout", "/");
        Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);
        Assert.Equal("/", logout.Headers.Location?.OriginalString);

        bool cleared = logout.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? cookies)
            && cookies.Any(cookie => cookie.Contains(".AspNetCore.Cookies=;", StringComparison.Ordinal));
        Assert.True(cleared);

        HttpResponseMessage protectedResponse = await client.GetAsync("/Bookings/MyBookings");
        Assert.Equal(HttpStatusCode.Redirect, protectedResponse.StatusCode);
        Assert.Contains("/Account/Login", protectedResponse.Headers.Location?.OriginalString);
    }
}
