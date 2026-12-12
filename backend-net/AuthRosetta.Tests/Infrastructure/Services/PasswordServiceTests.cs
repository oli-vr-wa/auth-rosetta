using AuthRosetta.Infrastructure.Services;
using AwesomeAssertions;

namespace AuthRosetta.Tests.Infrastructure.Services;

public class PasswordServiceTests
{
    private readonly PasswordService _passwordService = new PasswordService();

    [Fact]
    public void Hash_ShouldReturnNonEmptyHash_ForValidPassword()
    {
        // Arrange
        var password = "TestPassword123!";
        // Act
        var hash = _passwordService.Hash(password);
        // Assert
        hash.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void Verify_ShouldReturnTrue_ForCorrectPasswordAndHash()
    {
        // Arrange
        var password = "TestPassword123!";
        var hash = _passwordService.Hash(password);
        // Act
        var result = _passwordService.Verify(password, hash);
        var badResult = _passwordService.Verify("WrongPassword", hash);
        // Assert
        result.Should().BeTrue();
        badResult.Should().BeFalse();
    }

    [Fact]
    public void VerifyAgainstDummy_ShouldAlwaysReturnFalse()
    {
        // Arrange
        var password = "AnyPassword";
        // Act
        var result = _passwordService.VerifyAgainstDummy(password);
        // Assert
        result.Should().BeFalse();
    }
}
