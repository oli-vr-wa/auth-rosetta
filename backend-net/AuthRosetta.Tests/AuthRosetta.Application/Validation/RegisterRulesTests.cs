using AuthRosetta.Application.Validation;
using AwesomeAssertions;
using System;
using System.Collections.Generic;
using System.Text;

namespace AuthRosetta.Tests.AuthRosetta.Application.Validation;

public class RegisterRulesTests
{
    [Fact]
    public void EnsureValid_ValidInput_DoesNotThrow()
    {
        // Arrange
        var email = "test@example.com";
        var password = "ValidPassword123";
        // Act & Assert
        var action = () => RegisterRules.EnsureValid(email, password);
        action.Should().NotThrow();
    }

    [Fact]
    public void EnsureValid_InvalidEmail_ThrowsRequestValidationException()
    {
        // Arrange
        var email = "invalid-email";
        var password = "ValidPassword123";
        // Act & Assert
        var action = () => RegisterRules.EnsureValid(email, password);
        action.Should().Throw<RequestValidationException>()
            .WithMessage("Email is not valid");
    }

    [Fact]
    public void EnsureValid_NullEmail_ThrowsRequestValidationException()
    {
        // Arrange
        string? email = null;
        var password = "ValidPassword123";
        // Act & Assert
        var action = () => RegisterRules.EnsureValid(email, password);
        action.Should().Throw<RequestValidationException>()
            .WithMessage("Email is required");
    }

    [Fact]
    public void EnsureValid_EmailTooLong_ThrowsRequestValidationException()
    {
        // Arrange
        var email = new string('a', RegisterRules.MaxEmailLength + 1) + "@example.com";
        var password = "ValidPassword123";
        // Act & Assert
        var action = () => RegisterRules.EnsureValid(email, password);
        action.Should().Throw<RequestValidationException>()
            .WithMessage($"Email must be at most {RegisterRules.MaxEmailLength} characters");
    }

    [Fact]
    public void EnsureValid_EmailWithNullCharacter_ThrowsRequestValidationException()
    {
        // Arrange
        var email = "test\0@example.com";
        var password = "ValidPassword123";
        // Act & Assert
        var action = () => RegisterRules.EnsureValid(email, password);
        action.Should().Throw<RequestValidationException>()
            .WithMessage("*invalid characters");
    }

    [Fact]
    public void EnsureValid_EmailWithUnpairedSurrogate_ThrowsRequestValidationException()
    {
        // Arrange
        var email = "test\ud800@example.com";
        var password = "ValidPassword123";
        // Act & Assert
        var action = () => RegisterRules.EnsureValid(email, password);
        action.Should().Throw<RequestValidationException>()
            .WithMessage("*invalid characters");
    }

    [Fact]
    public void EnsureValid_ShortPassword_ThrowsRequestValidationException()
    {
        // Arrange
        var email = "test@example.com";
        var password = "short";
        // Act & Assert
        var action = () => RegisterRules.EnsureValid(email, password);
        action.Should().Throw<RequestValidationException>()
            .WithMessage("Password must be at least*");
    }

    [Fact]
    public void EnsureValid_LongPassword_ThrowsRequestValidationException()
    {
        // Arrange
        var email = "test@example.com";
        var password = new string('a', 101); // Assuming the max length is 100
        // Act & Assert
        var action = () => RegisterRules.EnsureValid(email, password);
        action.Should().Throw<RequestValidationException>()
            .WithMessage("Password must be at most*");
    }

    [Fact]
    public void EnsureValid_NullPassword_ThrowsRequestValidationException()
    {
        // Arrange
        var email = "test@example.com";
        string? password = null;
        // Act & Assert
        var action = () => RegisterRules.EnsureValid(email, password);
        action.Should().Throw<RequestValidationException>()
            .WithMessage("Password must be at least*");
    }

    [Fact]
    public void EnsureValid_PasswordWithNullCharacter_ThrowsRequestValidationException()
    {
        // Arrange
        var email = "test@example.com";
        var password = "Valid\0Password123";
        // Act & Assert
        var action = () => RegisterRules.EnsureValid(email, password);
        action.Should().Throw<RequestValidationException>()
            .WithMessage("*invalid characters");
    }

    [Fact]
    public void EnsureValid_PasswordWithUnpairedSurrogate_ThrowsRequestValidationException()
    {
        // Arrange
        var email = "test@example.com";
        var password = "Valid\ud800Password123";
        // Act & Assert
        var action = () => RegisterRules.EnsureValid(email, password);
        action.Should().Throw<RequestValidationException>()
            .WithMessage("*invalid characters");
    }

    [Fact]
    public void EnsureValid_MultipleErrors_ThrowsRequestValidationExceptionWithAllMessages()
    {
        // Arrange
        var email = "invalid-email\0";
        var password = "short";
        // Act & Assert
        var action = () => RegisterRules.EnsureValid(email, password);
        action.Should().Throw<RequestValidationException>()
            .WithMessage("*Password must be at least*Email is not valid*");
    }
}
