using System.Data;
using Microsoft.Data.SqlClient;
using IttopHotel.Data.Models;

namespace IttopHotel.Data.Repositories;

public sealed class MessageRepository : IMessageRepository
{
    private readonly DbConnectionFactory _factory;

    public MessageRepository(DbConnectionFactory factory)
    {
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
    }

    public async Task<int> CreateAsync(Message message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        const string sql = @"
INSERT INTO dbo.Messages (UserId, [Text], IsRead, CreatedAt)
VALUES (@UserId, @Text, @IsRead, @CreatedAt);
SELECT CAST(SCOPE_IDENTITY() AS INT);";
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@UserId", SqlDbType.Int) { Value = message.UserId });
            command.Parameters.Add(new SqlParameter("@Text", SqlDbType.NVarChar, 2000) { Value = message.Text });
            command.Parameters.Add(new SqlParameter("@IsRead", SqlDbType.Bit) { Value = message.IsRead });
            command.Parameters.Add(new SqlParameter("@CreatedAt", SqlDbType.DateTime2) { Value = message.CreatedAt == default ? DateTime.UtcNow : message.CreatedAt });
            object? scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
            return scalar is null or DBNull ? 0 : Convert.ToInt32(scalar);
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    public async Task<IReadOnlyList<Message>> GetAllAsync(bool onlyUnread = false, CancellationToken cancellationToken = default)
    {
        string sql = onlyUnread
            ? "SELECT Id, UserId, [Text], IsRead, CreatedAt FROM dbo.Messages WHERE IsRead = 0 ORDER BY CreatedAt DESC;"
            : "SELECT Id, UserId, [Text], IsRead, CreatedAt FROM dbo.Messages ORDER BY CreatedAt DESC;";
        var result = new List<Message>();
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                result.Add(new Message
                {
                    Id = reader.GetInt32(reader.GetOrdinal("Id")),
                    UserId = reader.GetInt32(reader.GetOrdinal("UserId")),
                    Text = reader.GetString(reader.GetOrdinal("Text")),
                    IsRead = reader.GetBoolean(reader.GetOrdinal("IsRead")),
                    CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt"))
                });
            }

            return result;
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }

    public async Task MarkAsReadAsync(int messageId, CancellationToken cancellationToken = default)
    {
        const string sql = @"UPDATE dbo.Messages SET IsRead = 1 WHERE Id = @Id;";
        try
        {
            await using SqlConnection connection = await _factory.CreateOpenAsync(cancellationToken).ConfigureAwait(false);
            await using SqlCommand command = new SqlCommand(sql, connection);
            command.Parameters.Add(new SqlParameter("@Id", SqlDbType.Int) { Value = messageId });
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (SqlException ex)
        {
            Console.Error.WriteLine(ex);
            throw;
        }
    }
}
