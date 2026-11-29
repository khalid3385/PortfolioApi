using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using PortfolioApi.Models;

namespace PortfolioApi.Tests;

public class AuthTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public AuthTests(ApiFactory factory)
    {
        _factory = factory;
    }

    private static string NewEmail() => $"user-{Guid.NewGuid():N}@example.test";

    [Fact]
    public async Task Register_ValidUser_CreatesUserWithRoleGast()
    {
        // Arrange
        var client = _factory.CreateClient();
        var email = NewEmail();
        var request = new { Email = email, Password = "Test123!" };

        // Act
        var response = await client.PostAsJsonAsync("/api/Auth/register", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var user = await userManager.FindByEmailAsync(email);
        Assert.NotNull(user);

        var roles = await userManager.GetRolesAsync(user);
        Assert.Single(roles);
        Assert.Equal("Gast", roles[0]);
    }

    [Fact]
    public async Task Register_WeakPassword_ReturnsBadRequest()
    {
        // Arrange
        var client = _factory.CreateClient();
        var request = new { Email = NewEmail(), Password = "abc" };

        // Act
        var response = await client.PostAsJsonAsync("/api/Auth/register", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_MissingEmail_ReturnsBadRequest()
    {
        // Arrange
        var client = _factory.CreateClient();
        var request = new { Email = "", Password = "Test123!" };

        // Act
        var response = await client.PostAsJsonAsync("/api/Auth/register", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_ValidCredentials_ReturnsOkWithCookie()
    {
        // Arrange
        var client = _factory.CreateClient();
        var email = NewEmail();
        await client.PostAsJsonAsync("/api/Auth/register", new { Email = email, Password = "Test123!" });

        // Act
        var response = await client.PostAsJsonAsync("/api/Auth/login", new { Email = email, Password = "Test123!" });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsUnauthorized()
    {
        // Arrange
        var client = _factory.CreateClient();
        var email = NewEmail();
        await client.PostAsJsonAsync("/api/Auth/register", new { Email = email, Password = "Test123!" });

        // Act
        var response = await client.PostAsJsonAsync("/api/Auth/login", new { Email = email, Password = "Wrong123!" });

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_MissingFields_ReturnsBadRequest()
    {
        // Arrange
        var client = _factory.CreateClient();
        var request = new { Email = "", Password = "" };

        // Act
        var response = await client.PostAsJsonAsync("/api/Auth/login", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}