using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PortfolioApi.Data;
using PortfolioApi.Dtos;
using PortfolioApi.Models;

namespace PortfolioApi.Tests;

public class BlogpostsTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public BlogpostsTests(ApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<int> SeedBlogpostAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProjectDb>();

        var blogpost = new Blogpost
        {
            Titel = "Seed titel",
            Inhoud = "Seed inhoud",
            Publicatiedatum = new DateTime(2026, 1, 1)
        };
        db.Blogposts.Add(blogpost);
        await db.SaveChangesAsync();

        return blogpost.Id;
    }

    private async Task<Blogpost?> FindBlogpostAsync(int id)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProjectDb>();
        return await db.Blogposts.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id);
    }

    private async Task<bool> BlogpostExistsAsync(string titel)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProjectDb>();
        return await db.Blogposts.AnyAsync(b => b.Titel == titel);
    }

    private static object BlogpostRequest(string titel) => new
    {
        Titel = titel,
        Inhoud = "Nieuwe inhoud",
        Publicatiedatum = new DateTime(2026, 2, 2)
    };

    // ---------- GET ----------

    [Fact]
    public async Task GetAll_ExistingBlogpost_ReturnsOkWithBlogpost()
    {
        // Arrange
        var client = _factory.CreateClient();
        var id = await SeedBlogpostAsync();

        // Act
        var response = await client.GetAsync("/api/Blogposts");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var blogposts = await response.Content.ReadFromJsonAsync<List<BlogpostResponse>>();
        Assert.NotNull(blogposts);
        Assert.Contains(blogposts, b => b.Id == id);
    }

    [Fact]
    public async Task GetById_ExistingBlogpost_ReturnsOkWithData()
    {
        // Arrange
        var client = _factory.CreateClient();
        var id = await SeedBlogpostAsync();

        // Act
        var response = await client.GetAsync($"/api/Blogposts/{id}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var blogpost = await response.Content.ReadFromJsonAsync<BlogpostResponse>();
        Assert.NotNull(blogpost);
        Assert.Equal(id, blogpost.Id);
        Assert.Equal("Seed titel", blogpost.Titel);
        Assert.Equal("Seed inhoud", blogpost.Inhoud);
        Assert.Equal(new DateTime(2026, 1, 1), blogpost.Publicatiedatum);
    }

    [Fact]
    public async Task GetById_UnknownId_ReturnsNotFound()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/Blogposts/999999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ---------- POST ----------

    [Fact]
    public async Task Create_NoLogin_ReturnsUnauthorizedAndCreatesNothing()
    {
        // Arrange
        var client = _factory.CreateClient();
        var titel = $"nologin-{Guid.NewGuid():N}";

        // Act
        var response = await client.PostAsJsonAsync("/api/Blogposts", BlogpostRequest(titel));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False(await BlogpostExistsAsync(titel));
    }

    [Fact]
    public async Task Create_AsGast_ReturnsForbiddenAndCreatesNothing()
    {
        // Arrange
        var client = await _factory.CreateClientWithRoleAsync("Gast");
        var titel = $"gast-{Guid.NewGuid():N}";

        // Act
        var response = await client.PostAsJsonAsync("/api/Blogposts", BlogpostRequest(titel));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.False(await BlogpostExistsAsync(titel));
    }

    [Theory]
    [InlineData("Editor")]
    [InlineData("Admin")]
    public async Task Create_AsEditorOrAdmin_ReturnsCreatedAndStoresBlogpost(string role)
    {
        // Arrange
        var client = await _factory.CreateClientWithRoleAsync(role);
        var titel = $"{role}-{Guid.NewGuid():N}";

        // Act
        var response = await client.PostAsJsonAsync("/api/Blogposts", BlogpostRequest(titel));

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        var created = await response.Content.ReadFromJsonAsync<BlogpostResponse>();
        Assert.NotNull(created);
        Assert.True(created.Id > 0);
        Assert.Equal(titel, created.Titel);

        var stored = await FindBlogpostAsync(created.Id);
        Assert.NotNull(stored);
        Assert.Equal(titel, stored.Titel);
        Assert.Equal("Nieuwe inhoud", stored.Inhoud);
        Assert.Equal(new DateTime(2026, 2, 2), stored.Publicatiedatum);
    }

    [Fact]
    public async Task Create_InvalidDate_ReturnsBadRequestAndCreatesNothing()
    {
        // Arrange
        var client = await _factory.CreateClientWithRoleAsync("Editor");
        var titel = $"invalid-{Guid.NewGuid():N}";
        var request = new
        {
            Titel = titel,
            Inhoud = "Inhoud",
            Publicatiedatum = "geen-datum"
        };

        // Act
        var response = await client.PostAsJsonAsync("/api/Blogposts", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(await BlogpostExistsAsync(titel));
    }

    // ---------- PUT ----------

    [Fact]
    public async Task Update_NoLogin_ReturnsUnauthorizedAndKeepsBlogpost()
    {
        // Arrange
        var client = _factory.CreateClient();
        var id = await SeedBlogpostAsync();

        // Act
        var response = await client.PutAsJsonAsync($"/api/Blogposts/{id}", BlogpostRequest("nologin-update"));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var blogpost = await FindBlogpostAsync(id);
        Assert.NotNull(blogpost);
        Assert.Equal("Seed titel", blogpost.Titel);
    }

    [Fact]
    public async Task Update_AsGast_ReturnsForbiddenAndKeepsBlogpost()
    {
        // Arrange
        var client = await _factory.CreateClientWithRoleAsync("Gast");
        var id = await SeedBlogpostAsync();

        // Act
        var response = await client.PutAsJsonAsync($"/api/Blogposts/{id}", BlogpostRequest("gast-update"));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var blogpost = await FindBlogpostAsync(id);
        Assert.NotNull(blogpost);
        Assert.Equal("Seed titel", blogpost.Titel);
    }

    [Theory]
    [InlineData("Editor")]
    [InlineData("Admin")]
    public async Task Update_AsEditorOrAdmin_ReturnsOkAndChangesBlogpost(string role)
    {
        // Arrange
        var client = await _factory.CreateClientWithRoleAsync(role);
        var id = await SeedBlogpostAsync();
        var titel = $"{role}-updated-{Guid.NewGuid():N}";

        // Act
        var response = await client.PutAsJsonAsync($"/api/Blogposts/{id}", BlogpostRequest(titel));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<BlogpostResponse>();
        Assert.NotNull(updated);
        Assert.Equal(id, updated.Id);
        Assert.Equal(titel, updated.Titel);

        var stored = await FindBlogpostAsync(id);
        Assert.NotNull(stored);
        Assert.Equal(titel, stored.Titel);
        Assert.Equal("Nieuwe inhoud", stored.Inhoud);
        Assert.Equal(new DateTime(2026, 2, 2), stored.Publicatiedatum);
    }

    [Fact]
    public async Task Update_UnknownId_ReturnsNotFound()
    {
        // Arrange
        var client = await _factory.CreateClientWithRoleAsync("Editor");

        // Act
        var response = await client.PutAsJsonAsync("/api/Blogposts/999999", BlogpostRequest("onbekend"));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_InvalidDate_ReturnsBadRequestAndKeepsBlogpost()
    {
        // Arrange
        var client = await _factory.CreateClientWithRoleAsync("Editor");
        var id = await SeedBlogpostAsync();
        var request = new
        {
            Titel = "Zou niet moeten opslaan",
            Inhoud = "Inhoud",
            Publicatiedatum = "geen-datum"
        };

        // Act
        var response = await client.PutAsJsonAsync($"/api/Blogposts/{id}", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var blogpost = await FindBlogpostAsync(id);
        Assert.NotNull(blogpost);
        Assert.Equal("Seed titel", blogpost.Titel);
    }

    // ---------- DELETE ----------

    [Fact]
    public async Task Delete_NoLogin_ReturnsUnauthorizedAndKeepsBlogpost()
    {
        // Arrange
        var client = _factory.CreateClient();
        var id = await SeedBlogpostAsync();

        // Act
        var response = await client.DeleteAsync($"/api/Blogposts/{id}");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.NotNull(await FindBlogpostAsync(id));
    }

    [Fact]
    public async Task Delete_AsGast_ReturnsForbiddenAndKeepsBlogpost()
    {
        // Arrange
        var client = await _factory.CreateClientWithRoleAsync("Gast");
        var id = await SeedBlogpostAsync();

        // Act
        var response = await client.DeleteAsync($"/api/Blogposts/{id}");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.NotNull(await FindBlogpostAsync(id));
    }

    [Theory]
    [InlineData("Editor")]
    [InlineData("Admin")]
    public async Task Delete_AsEditorOrAdmin_ReturnsNoContentAndRemovesBlogpost(string role)
    {
        // Arrange
        var client = await _factory.CreateClientWithRoleAsync(role);
        var id = await SeedBlogpostAsync();

        // Act
        var response = await client.DeleteAsync($"/api/Blogposts/{id}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Null(await FindBlogpostAsync(id));

        var getResponse = await _factory.CreateClient().GetAsync($"/api/Blogposts/{id}");
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    [Fact]
    public async Task Delete_UnknownId_ReturnsNotFound()
    {
        // Arrange
        var client = await _factory.CreateClientWithRoleAsync("Editor");

        // Act
        var response = await client.DeleteAsync("/api/Blogposts/999999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
