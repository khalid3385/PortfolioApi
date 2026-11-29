using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PortfolioApi.Data;
using PortfolioApi.Dtos;
using PortfolioApi.Models;

namespace PortfolioApi.Tests;

public class ProjectsTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public ProjectsTests(ApiFactory factory)
    {
        _factory = factory;
    }

    private async Task<int> SeedProjectAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProjectDb>();

        var project = new Project
        {
            Titel = "Seed titel",
            Beschrijving = "Seed beschrijving",
            Categorie = "Web",
            GitHubUrl = "https://github.com/example/seed",
            Datum = new DateTime(2026, 1, 1)
        };
        db.Projects.Add(project);
        await db.SaveChangesAsync();

        return project.Id;
    }

    private async Task<Project?> FindProjectAsync(int id)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProjectDb>();
        return await db.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
    }

    private async Task<bool> ProjectExistsAsync(string titel)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ProjectDb>();
        return await db.Projects.AnyAsync(p => p.Titel == titel);
    }

    private static object ProjectRequest(string titel) => new
    {
        Titel = titel,
        Beschrijving = "Nieuwe beschrijving",
        Categorie = "Nieuwe categorie",
        GitHubUrl = "https://github.com/example/nieuw",
        Datum = new DateTime(2026, 2, 2)
    };

    // ---------- GET ----------

    [Fact]
    public async Task GetAll_ExistingProject_ReturnsOkWithProject()
    {
        // Arrange
        var client = _factory.CreateClient();
        var id = await SeedProjectAsync();

        // Act
        var response = await client.GetAsync("/api/Projects");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var projects = await response.Content.ReadFromJsonAsync<List<ProjectResponse>>();
        Assert.NotNull(projects);
        Assert.Contains(projects, p => p.Id == id);
    }

    [Fact]
    public async Task GetById_ExistingProject_ReturnsOkWithData()
    {
        // Arrange
        var client = _factory.CreateClient();
        var id = await SeedProjectAsync();

        // Act
        var response = await client.GetAsync($"/api/Projects/{id}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var project = await response.Content.ReadFromJsonAsync<ProjectResponse>();
        Assert.NotNull(project);
        Assert.Equal(id, project.Id);
        Assert.Equal("Seed titel", project.Titel);
        Assert.Equal("Seed beschrijving", project.Beschrijving);
        Assert.Equal("Web", project.Categorie);
        Assert.Equal("https://github.com/example/seed", project.GitHubUrl);
        Assert.Equal(new DateTime(2026, 1, 1), project.Datum);
    }

    [Fact]
    public async Task GetById_UnknownId_ReturnsNotFound()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/Projects/999999");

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
        var response = await client.PostAsJsonAsync("/api/Projects", ProjectRequest(titel));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False(await ProjectExistsAsync(titel));
    }

    [Fact]
    public async Task Create_AsGast_ReturnsForbiddenAndCreatesNothing()
    {
        // Arrange
        var client = await _factory.CreateClientWithRoleAsync("Gast");
        var titel = $"gast-{Guid.NewGuid():N}";

        // Act
        var response = await client.PostAsJsonAsync("/api/Projects", ProjectRequest(titel));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.False(await ProjectExistsAsync(titel));
    }

    [Theory]
    [InlineData("Editor")]
    [InlineData("Admin")]
    public async Task Create_AsEditorOrAdmin_ReturnsCreatedAndStoresProject(string role)
    {
        // Arrange
        var client = await _factory.CreateClientWithRoleAsync(role);
        var titel = $"{role}-{Guid.NewGuid():N}";

        // Act
        var response = await client.PostAsJsonAsync("/api/Projects", ProjectRequest(titel));

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        var created = await response.Content.ReadFromJsonAsync<ProjectResponse>();
        Assert.NotNull(created);
        Assert.True(created.Id > 0);
        Assert.Equal(titel, created.Titel);

        var stored = await FindProjectAsync(created.Id);
        Assert.NotNull(stored);
        Assert.Equal(titel, stored.Titel);
        Assert.Equal("Nieuwe beschrijving", stored.Beschrijving);
        Assert.Equal("Nieuwe categorie", stored.Categorie);
        Assert.Equal("https://github.com/example/nieuw", stored.GitHubUrl);
        Assert.Equal(new DateTime(2026, 2, 2), stored.Datum);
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
            Beschrijving = "Beschrijving",
            Categorie = "Web",
            GitHubUrl = "https://github.com/example/invalid",
            Datum = "geen-datum"
        };

        // Act
        var response = await client.PostAsJsonAsync("/api/Projects", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(await ProjectExistsAsync(titel));
    }

    // ---------- PUT ----------

    [Fact]
    public async Task Update_NoLogin_ReturnsUnauthorizedAndKeepsProject()
    {
        // Arrange
        var client = _factory.CreateClient();
        var id = await SeedProjectAsync();

        // Act
        var response = await client.PutAsJsonAsync($"/api/Projects/{id}", ProjectRequest("nologin-update"));

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var project = await FindProjectAsync(id);
        Assert.NotNull(project);
        Assert.Equal("Seed titel", project.Titel);
    }

    [Fact]
    public async Task Update_AsGast_ReturnsForbiddenAndKeepsProject()
    {
        // Arrange
        var client = await _factory.CreateClientWithRoleAsync("Gast");
        var id = await SeedProjectAsync();

        // Act
        var response = await client.PutAsJsonAsync($"/api/Projects/{id}", ProjectRequest("gast-update"));

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var project = await FindProjectAsync(id);
        Assert.NotNull(project);
        Assert.Equal("Seed titel", project.Titel);
    }

    [Theory]
    [InlineData("Editor")]
    [InlineData("Admin")]
    public async Task Update_AsEditorOrAdmin_ReturnsOkAndChangesProject(string role)
    {
        // Arrange
        var client = await _factory.CreateClientWithRoleAsync(role);
        var id = await SeedProjectAsync();
        var titel = $"{role}-updated-{Guid.NewGuid():N}";

        // Act
        var response = await client.PutAsJsonAsync($"/api/Projects/{id}", ProjectRequest(titel));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<ProjectResponse>();
        Assert.NotNull(updated);
        Assert.Equal(id, updated.Id);
        Assert.Equal(titel, updated.Titel);

        var stored = await FindProjectAsync(id);
        Assert.NotNull(stored);
        Assert.Equal(titel, stored.Titel);
        Assert.Equal("Nieuwe beschrijving", stored.Beschrijving);
        Assert.Equal("Nieuwe categorie", stored.Categorie);
        Assert.Equal("https://github.com/example/nieuw", stored.GitHubUrl);
        Assert.Equal(new DateTime(2026, 2, 2), stored.Datum);
    }

    [Fact]
    public async Task Update_UnknownId_ReturnsNotFound()
    {
        // Arrange
        var client = await _factory.CreateClientWithRoleAsync("Editor");

        // Act
        var response = await client.PutAsJsonAsync("/api/Projects/999999", ProjectRequest("onbekend"));

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_InvalidDate_ReturnsBadRequestAndKeepsProject()
    {
        // Arrange
        var client = await _factory.CreateClientWithRoleAsync("Editor");
        var id = await SeedProjectAsync();
        var request = new
        {
            Titel = "Zou niet moeten opslaan",
            Beschrijving = "Beschrijving",
            Categorie = "Web",
            GitHubUrl = "https://github.com/example/invalid",
            Datum = "geen-datum"
        };

        // Act
        var response = await client.PutAsJsonAsync($"/api/Projects/{id}", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var project = await FindProjectAsync(id);
        Assert.NotNull(project);
        Assert.Equal("Seed titel", project.Titel);
    }

    // ---------- DELETE ----------

    [Fact]
    public async Task Delete_NoLogin_ReturnsUnauthorizedAndKeepsProject()
    {
        // Arrange
        var client = _factory.CreateClient();
        var id = await SeedProjectAsync();

        // Act
        var response = await client.DeleteAsync($"/api/Projects/{id}");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.NotNull(await FindProjectAsync(id));
    }

    [Fact]
    public async Task Delete_AsGast_ReturnsForbiddenAndKeepsProject()
    {
        // Arrange
        var client = await _factory.CreateClientWithRoleAsync("Gast");
        var id = await SeedProjectAsync();

        // Act
        var response = await client.DeleteAsync($"/api/Projects/{id}");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.NotNull(await FindProjectAsync(id));
    }

    [Theory]
    [InlineData("Editor")]
    [InlineData("Admin")]
    public async Task Delete_AsEditorOrAdmin_ReturnsNoContentAndRemovesProject(string role)
    {
        // Arrange
        var client = await _factory.CreateClientWithRoleAsync(role);
        var id = await SeedProjectAsync();

        // Act
        var response = await client.DeleteAsync($"/api/Projects/{id}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Null(await FindProjectAsync(id));

        var getResponse = await _factory.CreateClient().GetAsync($"/api/Projects/{id}");
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    [Fact]
    public async Task Delete_UnknownId_ReturnsNotFound()
    {
        // Arrange
        var client = await _factory.CreateClientWithRoleAsync("Editor");

        // Act
        var response = await client.DeleteAsync("/api/Projects/999999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
