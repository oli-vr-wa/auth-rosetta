using AuthRosetta.Infrastructure.Services;
using AwesomeAssertions;
using OtpNet;

namespace AuthRosetta.Tests.Infrastructure.Services;

public class TotpServiceTests
{
    private readonly TotpService _totpService = new TotpService();

    [Fact]
    public void GenerateSecret_ShouldReturnTwentyCharacterBase32String()
    {
        // Act
        var secret = _totpService.GenerateSecret();
        // Assert
        secret.Should().NotBeNullOrEmpty();
        secret.Should().HaveLength(32);
        secret.Should().MatchRegex("^[A-Z2-7]+$"); // Base32 characters
    }

    [Fact]
    public void BuildUri_ShouldReturnCorrectUriFormat()
    {
        // Arrange
        var email = "test@example.com";
        var secret = _totpService.GenerateSecret();
        // Act
        var uri = _totpService.BuildUri(email, secret);

        // Assert
        uri.Should().NotBeNullOrEmpty();
        uri.Should().StartWith("otpauth://totp/AuthRosetta:test%40example.com");
        uri.Should().Contain($"secret={secret}");
        uri.Should().Contain("issuer=AuthRosetta");
        uri.Should().Contain("digits=6");
        uri.Should().Contain("period=60");
    }

    [Fact]
    public void Verify_ShouldReturnTrueForValidCode()
    {
        // Arrange
        var secret = _totpService.GenerateSecret();
        var totp = new Totp(Base32Encoding.ToBytes(secret));
        var code = totp.ComputeTotp();
        // Act
        var isValid = _totpService.Verify(secret, code);
        // Assert
        isValid.Should().BeTrue();
    }

    [Fact]
    public void Verify_ShouldReturnFalseForInvalidCode()
    {
        // Arrange
        var secret = _totpService.GenerateSecret();
        var invalidCode = "123456"; // An arbitrary invalid code
        var codeLessThanSixDigits = "12345"; // Code with less than 6 digits
        var codeWithNonDigitCharacters = "12a456"; // Code with non-digit characters
        var codeWithMoreThanSixDigits = "1234567"; // Code with more than 6 digits
        // Act
        var isValid = _totpService.Verify(secret, invalidCode);
        var isValidLessThanSixDigits = _totpService.Verify(secret, codeLessThanSixDigits);
        var isValidWithNonDigitCharacters = _totpService.Verify(secret, codeWithNonDigitCharacters);
        var isValidWithMoreThanSixDigits = _totpService.Verify(secret, codeWithMoreThanSixDigits);
        // Assert
        isValid.Should().BeFalse();
        isValidLessThanSixDigits.Should().BeFalse();
        isValidWithNonDigitCharacters.Should().BeFalse();
        isValidWithMoreThanSixDigits.Should().BeFalse();
    }
}