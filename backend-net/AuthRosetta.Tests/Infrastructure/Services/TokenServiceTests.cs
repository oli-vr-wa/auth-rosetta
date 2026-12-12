using AuthRosetta.Infrastructure.Services;
using AwesomeAssertions;

namespace AuthRosetta.Tests.Infrastructure.Services;

public class TokenServiceTests
{
    private readonly TokenService _tokenService;

    public TokenServiceTests()
    {
        var options = new JwtOptions
        {
            Key = "ThisIsASecretKeyForTestingPurposesOnly12345", // Ensure this is at least 32 characters for HMACSHA256
            Issuer = "AuthRosetta",
            Audience = "AuthRosetta",
            ExpiryMinutes = 60            
        };
        _tokenService = new TokenService(options);
    }

    [Fact]
    public void CreateToken_ShouldReturnValidJwtToken()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var email = "test@example.com";
        // Act
        var token = _tokenService.CreateToken(userId, email);
        // Assert
        token.Should().NotBeNullOrEmpty();
        token.Should().MatchRegex(@"^[A-Za-z0-9-_]+\.[A-Za-z0-9-_]+\.[A-Za-z0-9-_]+$"); // Basic JWT format check
        token.Length.Should().BeGreaterThan(20); // Ensure the token is of reasonable length
    }

}
