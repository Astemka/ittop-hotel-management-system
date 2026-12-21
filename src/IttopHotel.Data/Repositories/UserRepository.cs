using System.Data;
using Microsoft.Data.SqlClient;
using IttopHotel.Data.Models;
using IttopHotel.Data.Security;

namespace IttopHotel.Data.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly DbConnectionFactory _factory;

    public UserRepository(DbConnectionFactory factory)
    {
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
    }

    public async Task<int> CreateAsync(User user, string plainPassword, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentException.ThrowIfNullOrWhiteSpace(plainPassword);

        (byte[] hash, byte[] salt) = PasswordHasher.Hash(plainPassword);
        const string sql = @"
INSERT INTO dbo.Users (Email, PasswordHash, PasswordSalt, FullName, Phone, IsActive, CreatedAt)
VALUES (@Email, @PasswordHash, @PasswordSalt, @FullName, @Phone, @IsActive, @CreatedAt);
SELECT CAST(SCOPE_IDENTITY() AS INT);";

        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@Email", SqlDbType.NVarChar, 256) { Value = user.Email });
            command.Parameters.Add(new SqlParameter("@PasswordHash", SqlDbType.VarBinary, 64) { Value = hash });
            command.Parameters.Add(new SqlParameter("@PasswordSalt", SqlDbType.VarBinary, 16) { Value = salt });
            command.Parameters.Add(new SqlParameter("@FullName", SqlDbType.NVarChar, 200) { Value = user.FullName });
            command.Parameters.Add(new SqlParameter("@Phone", SqlDbType.NVarChar, 30) { Value = (object?)user.Phone ?? DBNull.Value });
            command.Parameters.Add(new SqlParameter("@IsActive", SqlDbType.Bit) { Value = user.IsActive });
            command.Parameters.Add(new SqlParameter("@CreatedAt", SqlDbType.DateTime2) { Value = user.CreatedAt == default ? DateTime.UtcNow : user.CreatedAt });

            object? scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            return scalar is null or DBNull ? 0 : Convert.ToInt32(scalar);
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT Id, Email, PasswordHash, PasswordSalt, FullName, Phone, IsActive, CreatedAt
FROM dbo.Users
WHERE Email = @Email;";
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@Email", SqlDbType.NVarChar, 256) { Value = email });
            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                return null;
            }

            return MapUser(reader);
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    public async Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT Id, Email, PasswordHash, PasswordSalt, FullName, Phone, IsActive, CreatedAt
FROM dbo.Users
WHERE Id = @Id;";
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@Id", SqlDbType.Int) { Value = id });
            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                return null;
            }

            return MapUser(reader);
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    public async Task<bool> VerifyPasswordAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        User? user = await GetByEmailAsync(email, cancellationToken).ConfigureAwait(false);
        if (user is null)
        {
            return false;
        }

        return PasswordHasher.Verify(password, user.PasswordHash, user.PasswordSalt);
    }

    public async Task<IReadOnlyList<string>> GetRolesAsync(int userId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT r.Name
FROM dbo.Roles r
INNER JOIN dbo.UserRoles ur ON ur.RoleId = r.Id
WHERE ur.UserId = @UserId
ORDER BY r.Name;";
        var result = new List<string>();
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@UserId", SqlDbType.Int) { Value = userId });
            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                result.Add(reader.GetString(reader.GetOrdinal("Name")));
            }

            return result;
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    public async Task AddToRoleAsync(int userId, string roleName, CancellationToken cancellationToken = default)
    {
        const string sql = @"
DECLARE @RoleId INT = (SELECT TOP 1 Id FROM dbo.Roles WHERE Name = @RoleName);
IF @RoleId IS NULL
BEGIN
    THROW 50001, 'Role not found.', 1;
END;

IF NOT EXISTS (SELECT 1 FROM dbo.UserRoles WHERE UserId = @UserId AND RoleId = @RoleId)
BEGIN
    INSERT INTO dbo.UserRoles (UserId, RoleId) VALUES (@UserId, @RoleId);
END";
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@UserId", SqlDbType.Int) { Value = userId });
            command.Parameters.Add(new SqlParameter("@RoleName", SqlDbType.NVarChar, 100) { Value = roleName });
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    public async Task<IReadOnlyList<User>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT Id, Email, PasswordHash, PasswordSalt, FullName, Phone, IsActive, CreatedAt
FROM dbo.Users
ORDER BY Id;";
        var result = new List<User>();
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                result.Add(MapUser(reader));
            }

            return result;
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    private static User MapUser(SqlDataReader reader)
    {
        int emailOrdinal = reader.GetOrdinal("Email");
        int hashOrdinal = reader.GetOrdinal("PasswordHash");
        int saltOrdinal = reader.GetOrdinal("PasswordSalt");
        int fullNameOrdinal = reader.GetOrdinal("FullName");
        int phoneOrdinal = reader.GetOrdinal("Phone");
        int createdAtOrdinal = reader.GetOrdinal("CreatedAt");

        return new User
        {
            Id = reader.GetInt32(reader.GetOrdinal("Id")),
            Email = reader.GetString(emailOrdinal),
            PasswordHash = (byte[])reader.GetValue(hashOrdinal),
            PasswordSalt = (byte[])reader.GetValue(saltOrdinal),
            FullName = reader.GetString(fullNameOrdinal),
            Phone = reader.IsDBNull(phoneOrdinal) ? null : reader.GetString(phoneOrdinal),
            IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
            CreatedAt = reader.GetDateTime(createdAtOrdinal)
        };
    }
}
