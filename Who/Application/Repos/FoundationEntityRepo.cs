using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Who.Domain;
using Who.Infrastructure;

namespace Who.Application.Repos;

public class FoundationEntityRepo : IFoundationEntityRepo
{
    private readonly AppDbContext _context;
    private readonly ConcurrentDictionary<string, FoundationEntity> _pendingForInsertion = new();
    private int _updateCount;
    private readonly ConcurrentDictionary<string, FoundationEntity> _readCache = new();
    private readonly ConcurrentDictionary<string, CompletedEntity> _completedEntities;
    
    private readonly SemaphoreSlim _contextLock = new(1, 1);
    private const int BatchSize = 300;
    private readonly ILogger<FoundationEntityRepo> _logger;
    
    public FoundationEntityRepo(AppDbContext context, ILogger<FoundationEntityRepo> logger)
    {
        _logger = logger;
        _context = context;
        _completedEntities = new ConcurrentDictionary<string, CompletedEntity>(
            _context.CompletedEntities
                .ToDictionary(
                    c => c.ExternalId,
                    c => c
                )
        );
    }

    public void MarkAsCompleted(
        FoundationEntity completedEntity, 
        int noOfParents, bool withExclusions = false)
    {
        var newlyCompletedEntity = new CompletedEntity
        {
            ExternalId = completedEntity.ExternalId,
            InCompleteParentsCount = noOfParents,
            DescendantsCount = 0,
            Stage = withExclusions ? 2 : 0
        };

        if (!_completedEntities.TryAdd(completedEntity.ExternalId, newlyCompletedEntity))
        {
            if (withExclusions)
            {
                newlyCompletedEntity = _completedEntities[completedEntity.ExternalId];
                newlyCompletedEntity.InCompleteParentsCount = noOfParents;
                newlyCompletedEntity.DescendantsCount = 0;
                if (newlyCompletedEntity.Stage == 2)
                {
                    _logger.LogWarning("unexpectedly already existing entity in stage 2");
                }
                newlyCompletedEntity.Stage = newlyCompletedEntity.Stage == 0 ? 2 : 3;
            }
        }

        foreach (var child in completedEntity.Children)
        {
            lock (child.ExternalId)
            {
                if (!_completedEntities.TryGetValue(child.ExternalId, out var completedChild))
                {
                    _logger.LogWarning(
                        "Concurrent call check: parentId={parentId}, childId={childId}, TaskId={taskId}, ThreadId={threadId}",
                        completedEntity.ExternalId,
                        child.ExternalId,
                        Task.CurrentId,
                        Environment.CurrentManagedThreadId
                    );
                    continue;
                }

                newlyCompletedEntity.DescendantsCount += 1 + completedChild.DescendantsCount;
                completedChild.InCompleteParentsCount -= 1;

                if (completedChild.InCompleteParentsCount != 0) continue;

                _completedEntities.TryRemove(completedChild.ExternalId, out _);
                _readCache.TryRemove(completedChild.ExternalId, out _);
            
                if (completedChild.Stage is 1 or 3)
                    _context.CompletedEntities.Remove(completedChild);
            }
        }
    }

    public bool IsCompleted(
        string externalId, bool withExclusions = false)
    {
        _completedEntities.TryGetValue(externalId, out var completed);
        return withExclusions ? completed is { Stage: > 1 } : completed != null;
    }

    public async Task AddAsync(FoundationEntity entity, CancellationToken cancellationToken = default)
    {
        await _contextLock.WaitAsync(cancellationToken);
        try
        {
            _pendingForInsertion[entity.ExternalId] = entity;
            if (_pendingForInsertion.Count >= BatchSize)
                await FlushAsync(cancellationToken);
        }
        finally
        {
            _contextLock.Release();
        }
    }

    private async Task FlushAsync(CancellationToken cancellationToken = default)
    {
        if (!_pendingForInsertion.IsEmpty)
        {
            var batchFoundation = _pendingForInsertion.Values.ToList();
            _pendingForInsertion.Clear();

            await _context.FoundationEntities.AddRangeAsync(batchFoundation, cancellationToken);
        }

        var completed = _completedEntities.Values
            .Where(ce => ce.Stage is 0 or 2)
            .ToList();
        
        foreach (var persisted in completed)
            persisted.Stage = persisted.Stage == 0 ? 1 : 3;
        
        await _context.CompletedEntities.AddRangeAsync(completed, cancellationToken);
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            // _logger.LogDebug("Successfully flushed batch to database.");
        }
        catch (DbUpdateConcurrencyException e)
        {
            foreach (var entry in e.Entries)
            {
                var entityType = entry.Entity.GetType().Name;
                _logger.LogError("Update concurrency on entity type {EntityType}", entityType);

                foreach (var property in entry.Metadata.GetProperties())
                {
                    var propertyName = property.Name;
                    var currentValue = entry.CurrentValues[propertyName];
                    var originalValue = entry.OriginalValues[propertyName];
                    var databaseValue = (await entry.GetDatabaseValuesAsync(cancellationToken))?.GetValue<object>(propertyName);

                    _logger.LogError(
                        "Property {PropertyName}: Original={Original}, Current={Current}, Database={Database}",
                        propertyName,
                        originalValue,
                        currentValue,
                        databaseValue
                    );
                }
            }

            throw;
        }
    }
    
    public Task<FoundationEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) {
        _logger.LogDebug("Fetching entity by Id: {Id}", id);
        return _context.FoundationEntities.Where(e => e.Id == id)
            .Include(e => e.Parents)
            .Include(e => e.Children)
            .Include(e => e.Synonyms)
            .Include(e => e.Exclusions)
            .Include(e => e.Inclusions)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<FoundationEntity?> GetByExternalIdAsync(string externalId, CancellationToken cancellationToken = default)
    {
        if (_pendingForInsertion.TryGetValue(externalId, out var pendingEntity)
            || _readCache.TryGetValue(externalId, out pendingEntity))
            return pendingEntity;
        
        await _contextLock.WaitAsync(cancellationToken);
        try
        {
            var entity = _context.FoundationEntities.Where(e => e.ExternalId == externalId)
                .Include(e => e.Parents)
                .Include(e => e.Children)
                .Include(e => e.Synonyms)
                .Include(e => e.Exclusions)
                .Include(e => e.Inclusions)
                .FirstOrDefault();

            if (entity != null)
                _readCache[externalId] = entity;
            
            return entity;
        }
        finally
        {
            _contextLock.Release();
        }
    }

    public async Task<FoundationEntity> GetOrCreateByExternalIdAsync(string externalId, Func<FoundationEntity> create, CancellationToken cancellationToken = default)
    {
        var entity = await GetByExternalIdAsync(externalId, cancellationToken);
        if (entity != null)
            return entity;

        entity = create();
        await AddAsync(entity, cancellationToken);

        return await GetByExternalIdAsync(externalId, cancellationToken) 
               ?? throw new Exception("Entity should exist after adding it.");
    }
    
    public async Task FlushRemainingAsync(string rootExternalId, string rootReleaseId, CancellationToken cancellationToken = default)
    {
        await _contextLock.WaitAsync(cancellationToken);
        try
        {
            _logger.LogDebug("manual flush to database.");
            _completedEntities.TryGetValue(rootExternalId, out var rootCompletion);
            if(rootCompletion != null) rootCompletion.ReleaseId = rootReleaseId;
            await FlushAsync(cancellationToken);
        }
        finally
        {
            _contextLock.Release();
        }
    }

    public async Task IncrementUpdateCountAsync(CancellationToken cancellationToken = default)
    {
        await _contextLock.WaitAsync(cancellationToken);
        try
        {
            _updateCount++;
            if (_updateCount < BatchSize) return;
            _logger.LogDebug("Batch update threshold reached, flushing to database.");
            await FlushAsync(cancellationToken);
            _updateCount = 0;
        }
        finally
        {
            _contextLock.Release();
        }
    }
    
    public async Task<string> GetCurrentReleaseIdAsync(CancellationToken cancellationToken = default)
    {
        var releaseId = await _context.CompletedEntities
            .Where(ce => ce.ReleaseId != null)
            .OrderByDescending(ce => ce.DescendantsCount)
            .Select(ce => ce.ReleaseId!)
            .FirstOrDefaultAsync(cancellationToken);
        
        return releaseId ?? throw new Exception("No active release found.");
    }
}