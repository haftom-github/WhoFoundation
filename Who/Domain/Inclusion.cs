namespace Who.Domain;

public class Inclusion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid FoundationEntityId { get; set; }
    public FoundationEntity? FoundationEntity { get; set; }

    public string Label { get; set; } = null!;
    public bool Deprecated { get; set; }
}