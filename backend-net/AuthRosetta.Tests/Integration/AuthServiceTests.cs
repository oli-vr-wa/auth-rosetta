using AuthRosetta.Application.DTOs;
using AuthRosetta.Application.Interfaces;
using AuthRosetta.Infrastructure.Data;
using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using OtpNet;

namespace AuthRosetta.Tests.Integration;

public class AuthServiceTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    private static string NewEmail() => $"test-{Guid.NewGuid():N}@example.com";
    private readonly string Password = "CorrectHorseBatteryStaple123!";

    /// <summary>
    /// Executes an asynchronous operation within a newly created dependency injection scope.
    /// </summary>
    /// <remarks>The scope is disposed after the operation completes.</remarks>
    /// <typeparam name="T">The type returned by the operation.</typeparam>
    /// <param name="action">The asynchronous operation that receives the scoped service provider.</param>
    /// <returns>The value returned by the operation.</returns>
    private async Task<T> InScope<T>(Func<IServiceProvider, Task<T>> action)
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        return await action(scope.ServiceProvider);
    }

    /// <summary>
    /// Creates a service scope and executes an asynchronous action within it.
    /// </summary>
    /// <param name="action">The asynchronous action to execute using the scoped service provider.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    private async Task Run(Func<IServiceProvider, Task> action)
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        await action(scope.ServiceProvider);
    }

    /// <summary>
    /// Registers a user and confirms multi-factor authentication using a generated TOTP code.
    /// </summary>
    /// <param name="email">The email address used to register the user.</param>
    /// <param name="password">The password used to register the user.</param>
    /// <returns>A task that completes when registration and MFA confirmation finish.</returns>
    private async Task<string> RegisterAndConfirmMfa(string email, string password)
    {
        var registerResult = await InScope(sp => sp.GetRequiredService<IAuthService>()
            .RegisterAsync(new RegisterRequest(email, password)));
        registerResult.Should().NotBeNull();

        var secret = registerResult!.Secret;
        var confirmResult = await InScope(sp => sp.GetRequiredService<IAuthService>()
            .ConfirmTwoFactorAuthenticationAsync(new ConfirmRequest(email, CurrentTotpCode(secret))));
        confirmResult.Should().BeTrue();

        return secret;
    }

    /// <summary>
    /// Computes the current TOTP code from a Base32-encoded secret.
    /// </summary>
    /// <param name="base32Secret">The Base32-encoded secret used to generate the TOTP code.</param>
    /// <returns>The current TOTP code.</returns>
    private static string CurrentTotpCode(string base32Secret) => new Totp(Base32Encoding.ToBytes(base32Secret)).ComputeTotp();

    [Fact]
    public async Task Register_StoresNormalizedEmail_HashedPassword_AndTwoFactorOff()
    {
        var email = NewEmail();

        RegisterResult? result;

        result = await InScope(sp => sp.GetRequiredService<IAuthService>()
            .RegisterAsync(new RegisterRequest($" {email.ToUpperInvariant()}   ", Password)));
        result.Should().NotBeNull();

        await using var readScope = fixture.Services.CreateAsyncScope();
        var db = readScope.ServiceProvider.GetRequiredService<AuthDbContext>();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);

        user.Should().NotBeNull();
        user.PasswordHash.Should().NotBe(Password).And.StartWith("$2");
        user.TwoFactorEnabled.Should().BeFalse();
        user.TotpSecret.Should().Be(result!.Secret);
    }

    [Fact]
    public async Task FullCycle_Registration_ConfirmMfa_Login_Logout()
    {
        var email = NewEmail();        

        var registerResult = await InScope(sp => sp.GetRequiredService<IAuthService>()
            .RegisterAsync(new RegisterRequest(email, Password)));
        
        registerResult.Should().NotBeNull();
        var secret = registerResult!.Secret;

        // Login before confirming MFA should fail
        var loginEarly = await InScope(sp => sp.GetRequiredService<IAuthService>()
            .LoginAsync(new LoginRequest(email, Password, CurrentTotpCode(secret))));
        loginEarly.Should().BeNull();

        // Confirm MFA using wrong code should fail
        var confirmWrong = await InScope(sp => sp.GetRequiredService<IAuthService>()
            .ConfirmTwoFactorAuthenticationAsync(new ConfirmRequest(email, "000000")));
        confirmWrong.Should().BeFalse();
        var confirmCorrect = await InScope(sp => sp.GetRequiredService<IAuthService>()
            .ConfirmTwoFactorAuthenticationAsync(new ConfirmRequest(email, CurrentTotpCode(secret))));
        confirmCorrect.Should().BeTrue();

        // Login with wrong TOTP code should fail
        var loginWrongTotp = await InScope(sp => sp.GetRequiredService<IAuthService>()
            .LoginAsync(new LoginRequest(email, Password, "000000")));
        loginWrongTotp.Should().BeNull();
        var token = await InScope(sp => sp.GetRequiredService<IAuthService>()
            .LoginAsync(new LoginRequest(email, Password, CurrentTotpCode(secret))));
        token.Should().NotBeNullOrEmpty();

        // Verify token
        var jwt = new JsonWebTokenHandler().ReadJsonWebToken(token);
        jwt.Issuer.Should().Be("AuthRosetta");
        jwt.Audiences.Should().ContainSingle().Which.Should().Be("AuthRosetta");
        jwt.GetClaim("email").Value.Should().Be(email);
        jwt.Subject.Should().NotBeNullOrEmpty();
        jwt.Id.Should().NotBeNullOrEmpty();
        jwt.ValidTo.Should().BeCloseTo(DateTime.UtcNow.AddMinutes(60), TimeSpan.FromMinutes(1));

        // Logout and verify that the token is revoked
        await Run(sp => sp.GetRequiredService<IAuthService>().LogoutAsync(jwt.Id, jwt.ValidTo));
        var isRevoked = await InScope(sp => sp.GetRequiredService<IRevokedTokenRepository>().IsRevokedAsync(jwt.Id));
        isRevoked.Should().BeTrue();
        var logOutAgain = async () => await Run(sp => sp.GetRequiredService<IAuthService>().LogoutAsync(jwt.Id, jwt.ValidTo));
        await logOutAgain.Should().NotThrowAsync(); // verify logging out twice doesn't throw an exception

        var secondLogin = await InScope(sp => sp.GetRequiredService<IAuthService>()
            .LoginAsync(new LoginRequest(email, Password, CurrentTotpCode(secret))));
        new JsonWebTokenHandler().ReadJsonWebToken(secondLogin).Id.Should().NotBe(jwt.Id); // verify new token is issued
    }

    [Fact]
    public async Task Register_DuplicateEmail_ShouldFail()
    {
        var email = NewEmail();

        var registerResult = await InScope(sp => sp.GetRequiredService<IAuthService>()
            .RegisterAsync(new RegisterRequest(email, Password)));
        registerResult.Should().NotBeNull();
        registerResult.Secret.Should().NotBeNullOrEmpty();
        registerResult.OtpauthUri.Should().NotBeNullOrEmpty();

        var duplicatedResult = await InScope(sp => sp.GetRequiredService<IAuthService>()
            .RegisterAsync(new RegisterRequest(email, Password)));
        duplicatedResult.Should().BeNull();
    }

    [Fact]
    public async Task ConfirmTwoFactor_WrongCodeOrWrongEmail_ShouldFail()
    {
        var email = NewEmail();
    
        var registerResult = await InScope(sp => sp.GetRequiredService<IAuthService>()
            .RegisterAsync(new RegisterRequest(email, Password)));
        registerResult.Should().NotBeNull();
        registerResult.Secret.Should().NotBeNullOrEmpty();

        var wrongCodeResult = await InScope(sp => sp.GetRequiredService<IAuthService>()
            .ConfirmTwoFactorAuthenticationAsync(new ConfirmRequest(email, "000000")));
        wrongCodeResult.Should().BeFalse();

        var wrongEmailResult = await InScope(sp => sp.GetRequiredService<IAuthService>()
            .ConfirmTwoFactorAuthenticationAsync(new ConfirmRequest(NewEmail(), CurrentTotpCode(registerResult.Secret))));
        wrongEmailResult.Should().BeFalse();
    }

    [Fact]
    public async Task Login_WrongEmailOrWrongPasswordOrWrongTotp_ShouldFail()
    {
        var email = NewEmail();

        var secret = await RegisterAndConfirmMfa(email, Password);

        var wrongEmailResult = await InScope(sp => sp.GetRequiredService<IAuthService>()
            .LoginAsync(new LoginRequest(NewEmail(), Password, CurrentTotpCode(secret))));
        wrongEmailResult.Should().BeNull();

        var wrongPasswordResult = await InScope(sp => sp.GetRequiredService<IAuthService>()
            .LoginAsync(new LoginRequest(email, "WrongPassword123!", CurrentTotpCode(secret))));
        wrongPasswordResult.Should().BeNull();

        var wrongTotpResult = await InScope(sp => sp.GetRequiredService<IAuthService>()
            .LoginAsync(new LoginRequest(email, Password, "000000")));
        wrongTotpResult.Should().BeNull();        
    }

    [Fact]
    public async Task Logout_TokenShouldBeRevoked()
    {
        var email = NewEmail();
        var secret = await RegisterAndConfirmMfa(email, Password);

        var token = await InScope(sp => sp.GetRequiredService<IAuthService>()
            .LoginAsync(new LoginRequest(email, Password, CurrentTotpCode(secret))));
        token.Should().NotBeNullOrEmpty();
        var jwt = new JsonWebTokenHandler().ReadJsonWebToken(token);

        await Run(sp => sp.GetRequiredService<IAuthService>().LogoutAsync(jwt.Id, jwt.ValidTo));

        var isRevoked = await InScope(sp => sp.GetRequiredService<IRevokedTokenRepository>().IsRevokedAsync(jwt.Id));
        isRevoked.Should().BeTrue();
    }
}
