using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Who.Domain;

namespace Who.Infrastructure.EntityConfigurations;

public class SynonymConfig : IEntityTypeConfiguration<Synonym>
{
    public void Configure(EntityTypeBuilder<Synonym> builder)
    {
        builder.Property(s => s.Label).HasMaxLength(1000);
    }
}