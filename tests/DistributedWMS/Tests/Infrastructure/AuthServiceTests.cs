using DistributedWMS.Domain.Entities;
using DistributedWMS.Domain.Exceptions;
using DistributedWMS.Domain.Enums;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Xunit;
using DistributedWMS.Infrastructure.Authentication;
using DistributedWMS.Infrastructure.Persistence;
using DistributedWMS.Application.Common.Interfaces;
using DistributedWMS.Shared.Users;

namespace DistributedWMS.Tests.Infrastructure;

///<summary>
/// Weryfikuje logikę uwierzytelniania: wydanie tokenu przy poprawnych danych
/// oraz odrzucenie próby logowania bez ujawniania przyczyny niepowodzenia.
///</summary>
public class AuthServiceTests
{
    public const string ValidPassword = "Haslo123!";

    [Fact(DisplayName = "Poprawne dane logowania skutkują wydaniem tokenu")]
    public async Task LoginAsync_ReturnsTokenForValidCredentials()
    {
        using var db = CreateContext(CreateManager());
        var service = new AuthService(db, CreateConfiguration(), new StubPasswordHasher(true));

        var response = await service.LoginAsync(new LoginRequest("kierownik", ValidPassword));

        response.Token.Should().NotBeNullOrWhiteSpace();
        response.FullName.Should().Be("Anna Kowalska");
    }

    [Fact(DisplayName = "Niepoprawne dane logowania skutkują odrzuceniem próby logowania")]
    public async Task LoginAsync_RejectsInvalidPassword()
    {
        using var db = CreateContext(CreateManager());
        var service = new AuthService(db, CreateConfiguration(), new StubPasswordHasher(false));

        var act = async () => await service.LoginAsync(new LoginRequest("kierownik", "zle-haslo"));

        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Nieprawidłowa nazwa użytkownika lub hasło.");
    }

    [Fact(DisplayName = "Nieistniejący użytkownik otrzymuje ten sam komunikat co błędne hasło")]
    public async Task LoginAsync_RejectsUnknownUserWithIdenticalMessage()
    {
        using var db = CreateContext();
        var service = new AuthService(db, CreateConfiguration(), new StubPasswordHasher(true));

        var act = async () => await service.LoginAsync(new LoginRequest("nieznany", ValidPassword));

        await act.Should().ThrowAsync<DomainException>()
            .WithMessage("Nieprawidłowa nazwa użytkownika lub hasło.");
    }

    private static User CreateManager()
        => new("kierownik", "Anna Kowalska", "hash", UserRole.Manager);

    private static WmsDbContext CreateContext(params User[] users)
    {
        var options = new DbContextOptionsBuilder<WmsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new WmsDbContext(options);
        context.Users.AddRange(users);
        context.SaveChanges();
        return context;
    }

    private static IConfiguration CreateConfiguration()
        => new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "klucz-testowy-o-dlugosci-minimum-32-znakow",
                ["Jwt:Issuer"] = "DistributedWMS",
                ["Jwt:Audience"] = "DistributedWMS",
                ["Jwt:ExpiryHours"] = "8"
            })
            .Build();

    private sealed class StubPasswordHasher : IPasswordHasher
    {
        private readonly bool _result;

        public StubPasswordHasher(bool result) => _result = result;

        public string Hash(string password) => "hash";

        public bool Verify(string password, string hash) => _result;
    }

}


