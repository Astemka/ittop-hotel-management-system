using IttopHotel.Data.Security;

namespace IttopHotel.Data.Tests;

public class PasswordHasherTests
{
    [Fact]
    public void HashAndVerify_WithCorrectPassword_ReturnsTrue()
    {
        (byte[] hash, byte[] salt) = PasswordHasher.Hash("Secret123!");

        bool ok = PasswordHasher.Verify("Secret123!", hash, salt);

        Assert.True(ok);
    }

    [Fact]
    public void Verify_WithWrongPassword_ReturnsFalse()
    {
        (byte[] hash, byte[] salt) = PasswordHasher.Hash("Secret123!");

        bool ok = PasswordHasher.Verify("wrong", hash, salt);

        Assert.False(ok);
    }

    [Fact]
    public void Hash_SamePassword_ProducesDifferentSalts()
    {
        (byte[] hash1, byte[] salt1) = PasswordHasher.Hash("Secret123!");
        (byte[] hash2, byte[] salt2) = PasswordHasher.Hash("Secret123!");

        Assert.NotEqual(salt1, salt2);
        Assert.NotEqual(hash1, hash2);
    }

    [Fact]
    public void Verify_WithInvalidLengths_ReturnsFalse()
    {
        (byte[] hash, byte[] salt) = PasswordHasher.Hash("Secret123!");

        bool badHash = PasswordHasher.Verify("Secret123!", new byte[10], salt);
        bool badSalt = PasswordHasher.Verify("Secret123!", hash, new byte[2]);

        Assert.False(badHash);
        Assert.False(badSalt);
    }
}
