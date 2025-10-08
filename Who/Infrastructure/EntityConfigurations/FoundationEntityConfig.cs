using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Who.Domain;

namespace Who.Infrastructure.EntityConfigurations;

public class FoundationEntityConfig : IEntityTypeConfiguration<FoundationEntity>
{
    public void Configure(EntityTypeBuilder<FoundationEntity> builder)
    {
        builder.Property(fe => fe.ExternalId).HasMaxLength(50);
        builder.HasIndex(fe => fe.ExternalId).IsUnique();
        
        builder.Property(fe => fe.Title).HasMaxLength(1000);
        builder.Property(fe => fe.FullySpecifiedName).HasMaxLength(2000);
        builder.Property(fe => fe.Definition)
            .HasColumnType("nvarchar(max)");

        builder.Property(fe => fe.LongDefinition)
            .HasColumnType("nvarchar(max)");
        
        builder.HasMany(fe => fe.Synonyms)
            .WithOne(s => s.FoundationEntity)
            .HasForeignKey(s => s.FoundationEntityId)
            .OnDelete(DeleteBehavior.Cascade);
        
        builder.HasMany(fe => fe.Inclusions)
            .WithOne(i => i.FoundationEntity)
            .HasForeignKey(i => i.FoundationEntityId)
            .OnDelete(DeleteBehavior.Cascade);
        
        builder.HasMany(fe => fe.Exclusions)
            .WithOne(e => e.FoundationEntity)
            .HasForeignKey(e => e.FoundationEntityId)
            .OnDelete(DeleteBehavior.Cascade);
        
        builder.HasMany(fe => fe.Parents)
            .WithMany(fe => fe.Children)
            .UsingEntity<Dictionary<string, object>>(
                "FoundationEntityHierarchy",
                j => j
                    .HasOne<FoundationEntity>()
                    .WithMany()
                    .HasForeignKey("ParentId")
                    .OnDelete(DeleteBehavior.Restrict),
                j => j
                    .HasOne<FoundationEntity>()
                    .WithMany()
                    .HasForeignKey("ChildId")
                    .OnDelete(DeleteBehavior.Cascade),
                j =>
                {
                    j.HasKey("ParentId", "ChildId");
                    j.ToTable("MasterData_FoundationEntityHierarchy");
                });
    }
}
