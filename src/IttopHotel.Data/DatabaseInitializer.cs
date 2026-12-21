using System.Data;
using System.Reflection;
using System.Text;
using Microsoft.Data.SqlClient;
using IttopHotel.Data.Models;
using IttopHotel.Data.Repositories;

namespace IttopHotel.Data;

public sealed class DatabaseInitializer
{
    private readonly DbConnectionFactory _factory;

    public DatabaseInitializer(DbConnectionFactory factory)
    {
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await EnsureDatabaseAsync(cancellationToken).ConfigureAwait(false);
        await ApplySchemaAsync(cancellationToken).ConfigureAwait(false);
        await ApplySeedAsync(cancellationToken).ConfigureAwait(false);
        await SeedAdminAsync("admin@ittop.local", "Admin123!", "Administrator", cancellationToken).ConfigureAwait(false);
    }

    public async Task EnsureDatabaseAsync(CancellationToken cancellationToken = default)
    {
        var builder = new SqlConnectionStringBuilder(_factory.ConnectionString);
        string databaseName = builder.InitialCatalog;
        if (string.IsNullOrWhiteSpace(databaseName))
        {
            databaseName = "IttopHotel";
        }

        ValidateDatabaseName(databaseName);

        string masterConnectionString = BuildMasterConnectionString(_factory.ConnectionString);
        string sql = "IF DB_ID(@DbName) IS NULL BEGIN DECLARE @sql NVARCHAR(MAX) = N'CREATE DATABASE ' + QUOTENAME(@DbName) + N';'; EXEC sp_executesql @sql; END";
        try
        {
            await using var connection = new SqlConnection(masterConnectionString);
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@DbName", SqlDbType.NVarChar, 128) { Value = databaseName });
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw new InvalidOperationException("Failed to ensure database exists.", ex);
        }
    }

    public async Task ApplySchemaAsync(CancellationToken cancellationToken = default)
    {
        string script = ReadEmbeddedScript("01_create_schema.sql");
        await ExecuteScriptAsync(script, cancellationToken).ConfigureAwait(false);
    }

    public async Task ApplySeedAsync(CancellationToken cancellationToken = default)
    {
        string script = ReadEmbeddedScript("02_seed_data.sql");
        await ExecuteScriptAsync(script, cancellationToken).ConfigureAwait(false);
    }

    public async Task SeedAdminAsync(string email, string password, string fullName, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(password);
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);

        var roleRepository = new RoleRepository(_factory);
        var userRepository = new UserRepository(_factory);

        await roleRepository.EnsureRoleAsync("Admin", cancellationToken).ConfigureAwait(false);
        await roleRepository.EnsureRoleAsync("Customer", cancellationToken).ConfigureAwait(false);

        User? existing = await userRepository.GetByEmailAsync(email, cancellationToken).ConfigureAwait(false);
        if (existing is null)
        {
            var admin = new User
            {
                Email = email,
                FullName = fullName,
                Phone = null,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            int userId = await userRepository.CreateAsync(admin, password, cancellationToken).ConfigureAwait(false);
            await userRepository.AddToRoleAsync(userId, "Admin", cancellationToken).ConfigureAwait(false);
        }
        else
        {
            IReadOnlyList<string> roles = await userRepository.GetRolesAsync(existing.Id, cancellationToken).ConfigureAwait(false);
            bool hasAdmin = false;
            foreach (string role in roles)
            {
                if (string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase))
                {
                    hasAdmin = true;
                    break;
                }
            }

            if (!hasAdmin)
            {
                await userRepository.AddToRoleAsync(existing.Id, "Admin", cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private async Task ExecuteScriptAsync(string sql, CancellationToken cancellationToken)
    {
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            command.CommandType = CommandType.Text;
            command.CommandTimeout = 120;
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw new InvalidOperationException("Failed to execute SQL script.", ex);
        }
    }

    private static string ReadEmbeddedScript(string fileName)
    {
        Assembly assembly = typeof(DatabaseInitializer).Assembly;
        string? resourceName = assembly
            .GetManifestResourceNames()
            .FirstOrDefault(name => name.EndsWith(fileName, StringComparison.OrdinalIgnoreCase));

        if (resourceName is null)
        {
            throw new InvalidOperationException($"Embedded SQL script '{fileName}' was not found.");
        }

        using Stream? stream = assembly.GetManifestResourceStream(resourceName);
        if (stream is null)
        {
            throw new InvalidOperationException($"Embedded SQL script '{fileName}' could not be opened.");
        }

        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    private static string BuildMasterConnectionString(string connectionString)
    {
        var builder = new SqlConnectionStringBuilder(connectionString)
        {
            InitialCatalog = "master"
        };
        return builder.ConnectionString;
    }

    private static void ValidateDatabaseName(string databaseName)
    {
        foreach (char c in databaseName)
        {
            bool ok = char.IsLetterOrDigit(c) || c == '_' || c == '-';
            if (!ok)
            {
                throw new ArgumentException("Database name contains unsupported characters.", nameof(databaseName));
            }
        }
    }
}
