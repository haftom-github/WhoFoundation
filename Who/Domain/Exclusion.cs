namespace Who.Domain;

public class Exclusion
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid FoundationEntityId { get; set; }
    public FoundationEntity? FoundationEntity { get; set; }
    
    public string Label { get; set; } = null!;
    public Guid? FoundationReferenceId { get; set; }
    public FoundationEntity? FoundationEntityReference { get; set; }
    public string? FoundationReferenceExternalId { get; set; }
    public bool Deprecated { get; set; } = false;
}