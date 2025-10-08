using Who.Application.Cqrs;
using Who.Domain;

namespace Who.Application.Get;

public class GetFoundationQuery : IQuery<FoundationDto>
{
    public Guid Id { get; set; }
}

public class GetByExternalIdQuery : IQuery<FoundationDto>
{
    public string ExternalId { get; set; } = null!;
}

public class FoundationDto
{
    public Guid Id { get; set; }
    public string ExternalId { get; set; } = null!;
    public string Title { get; set; } = null!;
    public string? Definition { get; set; }
    public List<RelationDto> Children { get; set; } = [];
    public List<RelationDto> Parents { get; set; } = [];
    public List<SynonymDto> Synonyms { get; set; } = [];
    public List<InclusionDto> Inclusions { get; set; } = [];
    public List<ExclusionDto> Exclusions { get; set; } = [];
}

public class SynonymDto
{
    public string Label { get; set; } = null!;
}

public class RelationDto
{
    public Guid Id { get; set; }
    public string ExternalId { get; set; } = null!;
}

public class InclusionDto
{
    public string Label { get; set; } = null!;
}

public class ExclusionDto
{
    public string Label { get; set; } = null!;
    public string? ReferenceExternalId { get; set; }
    public Guid? FoundationReferenceId { get; set; }
}

public static class FoundationExtensions
{
    public static FoundationDto ToDto(this FoundationEntity entity)
    {
        return new FoundationDto
        {
            Id = entity.Id,
            ExternalId = entity.ExternalId,
            Title = entity.Title,
            Definition = entity.Definition,
            Children = entity.Children
                .Select(c => 
                    new RelationDto{ Id = c.Id, ExternalId = c.ExternalId})
                .ToList(),
            
            Parents = entity.Parents
                .Select(p => 
                    new RelationDto { Id = p.Id, ExternalId = p.ExternalId })
                .ToList(),
            
            Synonyms = entity.Synonyms.Select(s => new SynonymDto { Label = s.Label }).ToList(),
            Inclusions = entity.Inclusions.Select(i => new InclusionDto { Label = i.Label }).ToList(),
            Exclusions = entity.Exclusions.Select(
                e => new ExclusionDto
                {
                    Label = e.Label, 
                    ReferenceExternalId = e.FoundationReferenceExternalId,
                    FoundationReferenceId = e.FoundationReferenceId
                }).ToList()
        };
    }
}