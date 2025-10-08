using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Who.Domain;

namespace Who.Infrastructure.EntityConfigurations;

public class ExclusionConfig : IEntityTypeConfiguration<Exclusion>
{
    public void Configure(EntityTypeBuilder<Exclusion> builder)
    {
        builder.Property(e => e.Label).HasMaxLength(1000);
        builder.Property(e => e.FoundationReferenceExternalId).HasMaxLength(50);
        builder.HasOne(e => e.FoundationEntityReference)
            .WithMany()
            .HasForeignKey(e => e.FoundationReferenceId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}