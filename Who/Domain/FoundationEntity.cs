namespace Who.Domain;

public class FoundationEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string ExternalId { get; set; } = null!;

    public string Title { get; set; } = null!;
    public string? FullySpecifiedName { get; set; }
    
    public string? Definition { get; set; }
    public string? LongDefinition { get; set; }
    
    public List<FoundationEntity> Parents = [];
    public List<FoundationEntity> Children = [];
    public List<Synonym> Synonyms = [];
    public List<Exclusion> Exclusions = [];
    public List<Inclusion> Inclusions = [];
    
    public bool IsChild(FoundationEntity entity) => Children.Any(c => c.Id == entity.Id);
    public bool IsParent(FoundationEntity entity) => Parents.Any(p => p.Id == entity.Id);
    
    public void AddChild(FoundationEntity child)
    {
        if (IsChild(child)) return;

        Children.Add(child);
        if (!child.IsParent(this))
            child.Parents.Add(this);
    }
}