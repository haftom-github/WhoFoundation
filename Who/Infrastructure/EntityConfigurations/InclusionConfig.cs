using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Who.Domain;

namespace Who.Infrastructure.EntityConfigurations;

public class InclusionConfig : IEntityTypeConfiguration<Inclusion>
{
    public void Configure(EntityTypeBuilder<Inclusion> builder)
    {
        builder.Property(i => i.Label).HasMaxLength(1000);
        
    }
}