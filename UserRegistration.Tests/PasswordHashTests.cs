using System.Security.Cryptography;
using System.Text;
using UserRegistration.Helpers;
using Xunit;

namespace UserRegistration.Tests;

public class PasswordHashTests
{
    private const string Password = "correct horse battery staple";

    [Fact]
    public void Accepts_the_password_it_hashed()
    {
        Assert.True(PasswordHash.Verify(Password, PasswordHash.Create(Password), out var upgrade));
        Assert.False(upgrade);
    }

    [Fact]
    public void Rejects_a_different_password()
    {
        Assert.False(PasswordHash.Verify("wrong", PasswordHash.Create(Password), out _));
    }

    [Fact]
    public void Salts_every_hash_so_two_hashes_of_one_password_differ()
    {
        Assert.NotEqual(PasswordHash.Create(Password), PasswordHash.Create(Password));
    }

    [Fact]
    public void Records_the_algorithm_and_cost_in_the_stored_value()
    {
        var parts = PasswordHash.Create(Password).Split('$');

        Assert.Equal(4, parts.Length);
        Assert.Equal("pbkdf2-sha512", parts[0]);
        Assert.Equal(210_000, int.Parse(parts[1]));
    }

    [Fact]
    public void Verifies_a_legacy_sha256_hash_and_asks_for_an_upgrade()
    {
        Assert.True(PasswordHash.Verify(Password, LegacySha256(Password), out var upgrade));
        Assert.True(upgrade);
    }

    [Fact]
    public void Verifies_a_legacy_hash_stored_in_upper_case()
    {
        var stored = LegacySha256(Password).ToUpperInvariant();

        Assert.True(PasswordHash.Verify(Password, stored, out var upgrade));
        Assert.True(upgrade);
    }

    [Fact]
    public void Rejects_a_wrong_password_against_a_legacy_hash()
    {
        Assert.False(PasswordHash.Verify("wrong", LegacySha256(Password), out _));
    }

    [Fact]
    public void Asks_for_an_upgrade_when_the_stored_cost_is_below_current()
    {
        Assert.True(PasswordHash.Verify(Password, StoredWith(Password, 1_000), out var upgrade));
        Assert.True(upgrade);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Rejects_a_missing_stored_hash(string? stored)
    {
        Assert.False(PasswordHash.Verify(Password, stored, out _));
    }

    [Fact]
    public void Rejects_an_empty_password()
    {
        Assert.False(PasswordHash.Verify("", PasswordHash.Create(Password), out _));
    }

    [Theory]
    [InlineData("pbkdf2-sha512$210000$only-three-parts")]
    [InlineData("pbkdf2-sha512$notanumber$c2FsdA$a2V5")]
    [InlineData("pbkdf2-sha512$210000$!!!$!!!")]
    public void Rejects_a_malformed_stored_hash(string stored)
    {
        Assert.False(PasswordHash.Verify(Password, stored, out _));
    }

    private static string LegacySha256(string password) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(password))).ToLowerInvariant();

    private static string StoredWith(string password, int iterations)
    {
        var salt = RandomNumberGenerator.GetBytes(16);

        var key = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(password), salt, iterations, HashAlgorithmName.SHA512, 32);

        return string.Join('$', "pbkdf2-sha512", iterations,
            Convert.ToBase64String(salt), Convert.ToBase64String(key));
    }
}
