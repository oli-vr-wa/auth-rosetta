using AuthRosetta.Application.Interfaces;
using AuthRosetta.Application.Services;
using AuthRosetta.Infrastructure.Data;
using AuthRosetta.Infrastructure.Repositories;
using AuthRosetta.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace AuthRosetta.Tests.Integration;

public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:16-alpine").Build();
    private ServiceProvider _provider = null!;

    public const string JwtKey = "integration-test-key-at-least-32-bytes-long";

    public IServiceProvider Services => _provider;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AuthDbContext>(options => options.UseNpgsql(_container.GetConnectionString()));
        services.AddSingleton(new JwtOptions
        {
            Key = JwtKey,
            Issuer = "AuthRosetta",
            Audience = "AuthRosetta",
            ExpiryMinutes = 60
        });
        services.AddSingleton<IPasswordService, PasswordService>();
        services.AddSingleton<ITotpService, TotpService>();
        services.AddSingleton<ITokenService, TokenService>();        
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRevokedTokenRepository, RevokedTokenRepository>();
        services.AddScoped<IAuthService, AuthService>();
        _provider = services.BuildServiceProvider(validateScopes: true);

        await using var scope = _provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AuthDbContext>().Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await _provider.DisposeAsync();
        await _container.DisposeAsync();
    }    
}
