using Microsoft.EntityFrameworkCore;
using Who.Domain;

namespace Who.Infrastructure;

public class AppDbContext(DbContextOptions<AppDbContext> options) 
    : DbContext(options)
{
    public DbSet<CompletedEntity> CompletedEntities { get; set; }
    public DbSet<FoundationEntity> FoundationEntities { get; set; }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}