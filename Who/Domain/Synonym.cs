namespace Who.Domain;

public class Synonym
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Label { get; set; } = null!;
    
    public FoundationEntity? FoundationEntity { get; set; }
    public Guid FoundationEntityId { get; set; }
    
    public bool Deprecated { get; set; }
}