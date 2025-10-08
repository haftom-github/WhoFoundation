using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Who.Domain;

namespace Who.Infrastructure.EntityConfigurations;


public class CompletedEntityConfig : IEntityTypeConfiguration<CompletedEntity>
{
    public void Configure(EntityTypeBuilder<CompletedEntity> builder)
    {
        builder.HasKey(e => e.ExternalId);
        builder.Property(e => e.ExternalId).HasMaxLength(50);

        builder.Property(e => e.ReleaseId).HasMaxLength(50);
    }
}