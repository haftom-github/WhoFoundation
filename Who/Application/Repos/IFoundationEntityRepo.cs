using Who.Domain;

namespace Who.Application.Repos;

public interface IFoundationEntityRepo
{
    Task AddAsync(FoundationEntity entity, CancellationToken cancellationToken = default);
    Task<FoundationEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<FoundationEntity?> GetByExternalIdAsync(string externalId, CancellationToken cancellationToken = default);
    Task<FoundationEntity> GetOrCreateByExternalIdAsync(string externalId, Func<FoundationEntity> create , CancellationToken cancellationToken = default);
    void MarkAsCompleted(FoundationEntity completedEntity, int noOfParents, bool withExclusions = false);
    bool IsCompleted(string externalId, bool withExclusions = false);
    Task FlushRemainingAsync(string rootExternalId, string rootReleaseId, CancellationToken cancellationToken = default);
    Task IncrementUpdateCountAsync(CancellationToken cancellationToken = default);
    Task<string> GetCurrentReleaseIdAsync(CancellationToken cancellationToken = default);
}