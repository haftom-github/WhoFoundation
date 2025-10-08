namespace Who.Domain;

public class CompletedEntity
{
    public string ExternalId { get; set; } = string.Empty;
    public int InCompleteParentsCount { get; set; }
    public int DescendantsCount { get; set; }
    public int Stage { get; set; }
    public string? ReleaseId { get; set; }
}