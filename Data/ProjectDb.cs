using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using PortfolioApi.Models;

namespace PortfolioApi.Data;

public sealed class ProjectDb : IdentityDbContext<User>
{
  public ProjectDb(DbContextOptions<ProjectDb> options) : base(options)
  { }

  public DbSet<Project> Projects => Set<Project>();
  public DbSet<Blogpost> Blogposts => Set<Blogpost>();

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    base.OnModelCreating(modelBuilder);
  }
}