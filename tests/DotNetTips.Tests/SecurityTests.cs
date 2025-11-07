using DotNetTips.Core.Security;
using FluentAssertions;
using Xunit;

namespace DotNetTips.Tests;

public class SecurityTests
{
    [Theory]
    [InlineData("test@example.com", true)]
    [InlineData("user.name+tag@example.co.uk", true)]
    [InlineData("invalid.email", false)]
    [InlineData("@example.com", false)]
    [InlineData("test@", false)]
    public void IsValidEmail_ShouldValidateCorrectly(string email, bool expected)
    {
        // Act
        var result = SecurityBestPractices.InputValidation.IsValidEmail(email);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void HashPassword_ShouldCreateHash()
    {
        // Arrange
        var password = "SecurePassword123!";

        // Act
        var hash = SecurityBestPractices.PasswordSecurity.HashPassword(password);

        // Assert
        hash.Should().NotBeNullOrEmpty();
        hash.Should().NotBe(password);
    }

    [Fact]
    public void VerifyPassword_ShouldValidateCorrectPassword()
    {
        // Arrange
        var password = "SecurePassword123!";
        var hash = SecurityBestPractices.PasswordSecurity.HashPassword(password);

        // Act
        var result = SecurityBestPractices.PasswordSecurity.VerifyPassword(password, hash);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void VerifyPassword_ShouldRejectIncorrectPassword()
    {
        // Arrange
        var password = "SecurePassword123!";
        var wrongPassword = "WrongPassword456!";
        var hash = SecurityBestPractices.PasswordSecurity.HashPassword(password);

        // Act
        var result = SecurityBestPractices.PasswordSecurity.VerifyPassword(wrongPassword, hash);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void GenerateSecureToken_ShouldCreateUniqueTokens()
    {
        // Act
        var token1 = SecurityBestPractices.PasswordSecurity.GenerateSecureToken(32);
        var token2 = SecurityBestPractices.PasswordSecurity.GenerateSecureToken(32);

        // Assert
        token1.Should().NotBeNullOrEmpty();
        token2.Should().NotBeNullOrEmpty();
        token1.Should().NotBe(token2);
    }

    [Fact]
    public void ComputeSha256_ShouldCreateConsistentHash()
    {
        // Arrange
        var input = "Hello, World!";

        // Act
        var hash1 = SecurityBestPractices.HashingHelper.ComputeSha256(input);
        var hash2 = SecurityBestPractices.HashingHelper.ComputeSha256(input);

        // Assert
        hash1.Should().Be(hash2);
        hash1.Should().HaveLength(64); // SHA-256 produces 64 hex characters
    }

    [Fact]
    public void GetRandomInt_ShouldGenerateInRange()
    {
        // Arrange
        const int min = 10;
        const int max = 20;

        // Act
        var results = Enumerable.Range(0, 100)
            .Select(_ => SecurityBestPractices.SecureRandom.GetRandomInt(min, max))
            .ToList();

        // Assert
        results.Should().AllSatisfy(r =>
        {
            r.Should().BeGreaterOrEqualTo(min);
            r.Should().BeLessThan(max);
        });
    }

    [Fact]
    public async Task RateLimiter_ShouldAllowWithinLimit()
    {
        // Arrange
        var limiter = new SecurityBestPractices.RateLimiter(5, TimeSpan.FromSeconds(1));

        // Act & Assert
        for (var i = 0; i < 5; i++)
        {
            var allowed = await limiter.IsAllowedAsync("user1");
            allowed.Should().BeTrue();
        }
    }

    [Fact]
    public async Task RateLimiter_ShouldBlockWhenExceeded()
    {
        // Arrange
        var limiter = new SecurityBestPractices.RateLimiter(3, TimeSpan.FromSeconds(10));

        // Act
        await limiter.IsAllowedAsync("user1");
        await limiter.IsAllowedAsync("user1");
        await limiter.IsAllowedAsync("user1");
        var exceeded = await limiter.IsAllowedAsync("user1");

        // Assert
        exceeded.Should().BeFalse();
    }
}
