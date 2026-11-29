using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PortfolioApi.Data;
using PortfolioApi.Models;

namespace PortfolioApi.Tests;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private const string TestPassword = "Test123!";

    private readonly string _connectionString =
        $"Server=localhost;Database=PortfolioDb_Test_{Guid.NewGuid():N};Trusted_Connection=True;TrustServerCertificate=True";

    private ProjectDb CreateDb()
    {
        var options = new DbContextOptionsBuilder<ProjectDb>()
            .UseSqlServer(_connectionString)
            .Options;
        return new ProjectDb(options);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        using (var db = CreateDb())
        {
            db.Database.EnsureCreated();
        }

        builder.ConfigureAppConfiguration((context, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:PortfolioDb"] = _connectionString
            });
        });
    }

    public async Task<HttpClient> CreateClientWithRoleAsync(string role)
    {
        var client = CreateClient();
        var email = $"{role.ToLower()}-{Guid.NewGuid():N}@example.test";

        await client.PostAsJsonAsync("/api/Auth/register", new { Email = email, Password = TestPassword });

        if (role != "Gast")
        {
            using var scope = Services.CreateScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
            var user = await userManager.FindByEmailAsync(email);
            await userManager.AddToRoleAsync(user!, role);
        }

        await client.PostAsJsonAsync("/api/Auth/login", new { Email = email, Password = TestPassword });

        return client;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            using var db = CreateDb();
            db.Database.EnsureDeleted();
        }
    }
}