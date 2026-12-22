using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace IttopHotel.Web.Tests;

public sealed class WebTestFixture : IDisposable
{
    private static readonly SemaphoreSlim Gate = new(1, 1);

    public WebApplicationFactory<Program> Factory { get; }

    public WebTestFixture()
    {
        string connectionString = GetConnectionString();
        ResetDatabaseAsync(connectionString).GetAwaiter().GetResult();

        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Test");
        });
    }

    public HttpClient CreateClient()
    {
        return Factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });
    }

    public IServiceScope CreateScope()
    {
        return Factory.Services.CreateScope();
    }

    public void Dispose()
    {
        Factory.Dispose();
    }

    private static string GetConnectionString()
    {
        IConfigurationRoot config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.Test.json", optional: false)
            .Build();

        string? cs = config.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(cs))
        {
            throw new InvalidOperationException("Test connection string 'Default' is missing.");
        }

        return cs;
    }

    private static async Task ResetDatabaseAsync(string connectionString)
    {
        await Gate.WaitAsync().ConfigureAwait(false);
        try
        {
            var builder = new SqlConnectionStringBuilder(connectionString);
            string dbName = builder.InitialCatalog;
            if (string.IsNullOrWhiteSpace(dbName))
            {
                throw new InvalidOperationException("Test database name is missing.");
            }

            var masterBuilder = new SqlConnectionStringBuilder(connectionString)
            {
                InitialCatalog = "master"
            };

            const string sql = @"
DECLARE @db sysname = @DbName;
IF DB_ID(@db) IS NOT NULL
BEGIN
    DECLARE @kill nvarchar(max) = N'';
    SELECT @kill = @kill + N'ALTER DATABASE ' + QUOTENAME(@db) + N' SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE ' + QUOTENAME(@db) + N';';
    EXEC sp_executesql @kill;
END";

            await using var connection = new SqlConnection(masterBuilder.ConnectionString);
            await connection.OpenAsync().ConfigureAwait(false);
            await using var command = new SqlCommand(sql, connection);
            command.CommandTimeout = 120;
            command.Parameters.Add(new SqlParameter("@DbName", System.Data.SqlDbType.NVarChar, 128) { Value = dbName });
            await command.ExecuteNonQueryAsync().ConfigureAwait(false);

            SqlConnection.ClearAllPools();
        }
        finally
        {
            Gate.Release();
        }
    }
}

public static class TestHttp
{
    private static readonly Regex TokenRegex = new(
        "<input[^>]*name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public static async Task<string> GetAntiForgeryTokenAsync(HttpClient client, string url)
    {
        HttpResponseMessage response = await client.GetAsync(url).ConfigureAwait(false);
        string html = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        Match match = TokenRegex.Match(html);
        if (!match.Success)
        {
            throw new InvalidOperationException($"Antiforgery token not found at {url} (status {(int)response.StatusCode}).");
        }

        return match.Groups[1].Value;
    }

    public static async Task<HttpResponseMessage> PostFormAsync(HttpClient client, string url, string tokenUrl, params (string Key, string Value)[] fields)
    {
        string token = await GetAntiForgeryTokenAsync(client, tokenUrl).ConfigureAwait(false);
        var pairs = new List<KeyValuePair<string, string>>();
        foreach ((string key, string value) in fields)
        {
            pairs.Add(new KeyValuePair<string, string>(key, value));
        }

        pairs.Add(new KeyValuePair<string, string>("__RequestVerificationToken", token));
        return await client.PostAsync(url, new FormUrlEncodedContent(pairs)).ConfigureAwait(false);
    }

    public static async Task<HttpResponseMessage> RegisterAsync(HttpClient client, string email, string password, string fullName = "Test User")
    {
        return await PostFormAsync(
            client,
            "/Account/Register",
            "/Account/Register",
            ("Email", email),
            ("Password", password),
            ("ConfirmPassword", password),
            ("FullName", fullName),
            ("Phone", "+79990000000")).ConfigureAwait(false);
    }

    public static async Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string password)
    {
        return await PostFormAsync(
            client,
            "/Account/Login",
            "/Account/Login",
            ("Email", email),
            ("Password", password),
            ("RememberMe", "false")).ConfigureAwait(false);
    }

    public static bool HasAuthCookie(HttpResponseMessage response)
    {
        return response.Headers.TryGetValues("Set-Cookie", out IEnumerable<string>? cookies)
            && cookies.Any(cookie => cookie.Contains(".AspNetCore.Cookies=", StringComparison.Ordinal));
    }

    public static async Task<string> ReadBodyAsync(HttpResponseMessage response)
    {
        return await response.Content.ReadAsStringAsync().ConfigureAwait(false);
    }
}
