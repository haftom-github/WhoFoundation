using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;
using Who.Application.Repos;
using Who.Domain;

namespace Who.Application.Services;

public class WhoService(
    IWhoClient whoClient, 
    IFoundationEntityRepo foundationEntityRepo, 
    IConfiguration config,
    ILogger<WhoService> logger) : IWhoService
{
    private ServiceState _state = ServiceState.Idle;
    private readonly SemaphoreSlim _semaphoreSlim = new(20);
    private readonly ConcurrentDictionary<string, Task<FoundationEntity>> _activeWalks = new();
    private async Task<WhoFoundationEntityDto> GetFoundationEntity(string uri)
    {
        var json = await whoClient.Fetch(uri);
        return JsonSerializer.Deserialize<WhoFoundationEntityDto>(json) 
               ?? throw new NullReferenceException("Failed to deserialize WHO Foundation entity.");
    }
    
    private async Task<FoundationEntity> WalkFoundationGraph(
        WhoFoundationEntityDto parentDto,
        CancellationToken cancellationToken)
    {
        var externalId = parentDto.ExternalId();

        var activeTaskForEntity = _activeWalks.GetOrAdd(externalId, _ =>
            WalkFoundationGraphInternal(parentDto, cancellationToken)
        );
        
        try
        {
            return await activeTaskForEntity;
        }
        finally
        {
            _activeWalks.TryRemove(externalId, out _);
        }
    }

    private async Task<FoundationEntity> WalkFoundationGraphInternal(
        WhoFoundationEntityDto parentDto, 
        CancellationToken cancellationToken)
    {
        if (foundationEntityRepo.IsCompleted(parentDto.ExternalId()))
            return await foundationEntityRepo.GetByExternalIdAsync(parentDto.ExternalId(), cancellationToken) 
                   ?? throw new InvalidOperationException("Entity should exist after adding it.");

        parentDto.SecureUris();

        var foundationParent = await foundationEntityRepo.GetOrCreateByExternalIdAsync(parentDto.ExternalId(),
            parentDto.ToFoundationEntity, cancellationToken); 

        if (parentDto.Child != null)
        {
            var tasks = new List<Task>();
            foreach (var childUri in parentDto.Child)
            {
                var childDto = await GetFoundationEntity(childUri);
                
                if (await _semaphoreSlim.WaitAsync(0, cancellationToken))
                {
                    tasks.Add(Task.Run(async () =>
                    {
                        try
                        {
                            var childFoundation = await WalkFoundationGraph(childDto, cancellationToken);
                            foundationParent.AddChild(childFoundation);
                        }
                        finally 
                        {
                            _semaphoreSlim.Release();
                        }
                        
                    }, cancellationToken));
                }
                else
                {
                    var childFoundation = await WalkFoundationGraph(childDto, cancellationToken);
                    foundationParent.AddChild(childFoundation);
                }
            }
            await Task.WhenAll(tasks);
        }

        foundationEntityRepo.MarkAsCompleted(foundationParent, parentDto.Parent?.Count ?? 0);
        return foundationParent;
    }

    private async Task AddExclusions(FoundationEntity entity, CancellationToken cancellationToken)
    {
        if (foundationEntityRepo.IsCompleted(entity.ExternalId, withExclusions: true)) 
            return;
        
        foreach (var exclusion in entity.Exclusions)
        {
            if (string.IsNullOrWhiteSpace(exclusion.FoundationReferenceExternalId))
                continue;
            var refEntity = await foundationEntityRepo.GetByExternalIdAsync(exclusion.FoundationReferenceExternalId, cancellationToken);

            if (refEntity == null) continue;
            exclusion.FoundationReferenceId = refEntity.Id;
            await foundationEntityRepo.IncrementUpdateCountAsync(cancellationToken);
        }

        foreach (var child in entity.Children)
        {
            var c = await foundationEntityRepo.GetByExternalIdAsync(child.ExternalId, cancellationToken);
            if (c == null) continue;
            await AddExclusions(c, cancellationToken);
        }
        
        foundationEntityRepo.MarkAsCompleted(entity, entity.Parents.Count, withExclusions: true);
    }

    public async Task ImportFoundation(CancellationToken cancellationToken = default)
    {
        if (_state is not ServiceState.Idle) return;
        _state = ServiceState.Importing;
        
        var latestReleaseId = await whoClient.FetchLatestReleaseId();
        var rootUri = config["Who:FoundationRootUri"] ?? throw new InvalidOperationException("Who:FoundationRootUri is not configured");
        var rootDto = await GetFoundationEntity(rootUri);
        
        if (rootDto == null)
            throw new InvalidOperationException("Failed to fetch root entity from WHO Foundation.");
        
        if (foundationEntityRepo.IsCompleted(rootDto.ExternalId(), withExclusions: true)) 
            return;
        
        // rootDto.SecureUris();
        //
        // var root = await foundationEntityRepo.GetOrCreateByExternalIdAsync(rootDto.ExternalId(),
        //     rootDto.ToFoundationEntity, cancellationToken:cancellationToken);
        
        var root = await WalkFoundationGraph(rootDto, cancellationToken);
        
        // if (foundationEntityRepo.IsCompleted(rootDto.ExternalId(), withExclusions: false))
        // {
        //     await AddExclusions(root, cancellationToken);
        //     await foundationEntityRepo.FlushRemainingAsync(rootDto.ExternalId(), latestReleaseId, cancellationToken);
        //     logger.LogInformation("Completed adding exclusions.");
        //     return;
        // }
        //
        // if (rootDto.Child != null)
        // {
        //     var childTasks = rootDto.Child.Select(async childUri =>
        //         {
        //             await _semaphoreSlim.WaitAsync(cancellationToken);
        //             try
        //             {
        //                 logger.LogDebug("--------------task for root child {childUri} --------started-----------", childUri);
        //                 var childDto = await GetFoundationEntity(childUri);
        //                 var childFoundation = await WalkFoundationGraph(childDto, cancellationToken);
        //
        //                 if (!childFoundation.IsParent(root))
        //                     root.Children.Add(childFoundation);
        //
        //                 if (!root.IsChild(childFoundation))
        //                     childFoundation.Parents.Add(root);
        //             }
        //             finally
        //             {
        //                 logger.LogDebug("--------------task for root child {childUri} --------complete-----------", childUri);
        //                 _semaphoreSlim.Release();
        //             }
        //         }
        //     );
        //
        //     await Task.WhenAll(childTasks);
        // }
        //
        // foundationEntityRepo.MarkAsCompleted(root, rootDto.Parent?.Count ?? 0);
        await foundationEntityRepo.FlushRemainingAsync(rootDto.ExternalId(), latestReleaseId, cancellationToken);
        
        await AddExclusions(root, cancellationToken);
        await foundationEntityRepo.FlushRemainingAsync(rootDto.ExternalId(), latestReleaseId, cancellationToken);
        logger.LogInformation("Completed adding exclusions.");
    }

    public async Task UpdateFoundation(CancellationToken cancellationToken = default)
    {
        if (_state is not ServiceState.Idle) return;
        _state = ServiceState.Importing;
        
        var currentReleaseId = await foundationEntityRepo.GetCurrentReleaseIdAsync(cancellationToken);
        var latestReleaseId = await whoClient.FetchLatestReleaseId();
        if (currentReleaseId == latestReleaseId)
        {
            logger.LogInformation("Foundation is already up to date with release id {ReleaseId}", currentReleaseId);
            _state = ServiceState.Idle;
            return;
        }
        var rootUri = config["Who:FoundationRootUri"] ?? throw new InvalidOperationException("Who:FoundationRootUri is not configured");
        var rootDto = await GetFoundationEntity(rootUri);
        
        if (rootDto == null)
            throw new InvalidOperationException("Failed to fetch root entity from WHO Foundation.");

        rootDto.SecureUris();
        
        var root = await foundationEntityRepo.GetOrCreateByExternalIdAsync(rootDto.ExternalId(),
            rootDto.ToFoundationEntity, cancellationToken:cancellationToken);
        
        if (foundationEntityRepo.IsCompleted(rootDto.ExternalId(), withExclusions: true)) 
            return;

        if (foundationEntityRepo.IsCompleted(rootDto.ExternalId(), withExclusions: false))
        {
            await AddExclusions(root, cancellationToken);
            await foundationEntityRepo.FlushRemainingAsync(rootDto.ExternalId(), latestReleaseId, cancellationToken);
            logger.LogInformation("Completed adding exclusions.");
            return;
        }

        if (rootDto.Child != null)
        {
            var childTasks = rootDto.Child.Select(async childUri =>
                {
                    await _semaphoreSlim.WaitAsync(cancellationToken);
                    try
                    {
                        logger.LogDebug("--------------task for root child {childUri} --------started-----------", childUri);
                        var childDto = await GetFoundationEntity(childUri);
                        var childFoundation = await WalkFoundationGraph(childDto, cancellationToken);

                        if (!childFoundation.IsParent(root))
                            root.Children.Add(childFoundation);

                        if (!root.IsChild(childFoundation))
                            childFoundation.Parents.Add(root);
                    }
                    finally
                    {
                        logger.LogDebug("--------------task for root child {childUri} --------complete-----------", childUri);
                        _semaphoreSlim.Release();
                    }
                }
            );

            await Task.WhenAll(childTasks);
        }
        
        foundationEntityRepo.MarkAsCompleted(root, rootDto.Parent?.Count ?? 0);
        await foundationEntityRepo.FlushRemainingAsync(rootDto.ExternalId(), latestReleaseId, cancellationToken);
        
        await AddExclusions(root, cancellationToken);
        await foundationEntityRepo.FlushRemainingAsync(rootDto.ExternalId(), latestReleaseId, cancellationToken);
        logger.LogInformation("Completed adding exclusions.");
        throw new NotImplementedException();
    }

    private enum ServiceState
    {
        Idle, Importing, Updating, FailedImport, FailedUpdate
    }
}

internal class WhoFoundationEntityDto
{
    [JsonPropertyName("@context")]
    public string? Context { get; set; }

    [JsonPropertyName("@id")] 
    public string Id { get; set; } = null!;

    [JsonPropertyName("parent")]
    public List<string>? Parent { get; set; }
    
    [JsonPropertyName("child")]
    public List<string>? Child { get; set; }

    [JsonPropertyName("browserUrl")]
    public string? BrowserUrl { get; set; }

    [JsonPropertyName("title")]
    public WhoTextValue? Title { get; set; }

    [JsonPropertyName("synonym")]
    public List<WhoSynonym>? Synonym { get; set; }

    [JsonPropertyName("definition")]
    public WhoTextValue? Definition { get; set; }

    [JsonPropertyName("exclusion")]
    public List<WhoExclusion>? Exclusion { get; set; }
    
    [JsonPropertyName("inclusion")]
    public List<WhoInclusion>? Inclusion { get; set; }
    
    [JsonPropertyName("longDefinition")]
    public WhoTextValue? LongDefinition { get; set; }
    
    [JsonPropertyName("fullySpecifiedName")]
    public WhoTextValue? FullySpecifiedName { get; set; }

    [JsonPropertyName("relatedEntitiesInPerinatalChapter")]
    public List<string>? RelatedEntitiesInPerinatalChapter { get; set; }

    public string ExternalId()
    {
        var entityId = GetEntityIdFromUri(Id);
        return entityId == "entity" ? "" : entityId;
    }

    private static string GetEntityIdFromUri(string uri)
    {
        return string.IsNullOrWhiteSpace(uri) 
            ? throw new ArgumentException("URI cannot be null or empty.", nameof(uri)) 
            : uri.TrimEnd('/').Split('/').Last();
    }
    
    public FoundationEntity ToFoundationEntity()
    {
        return new FoundationEntity
        {
            ExternalId = ExternalId(),
            Title = Title?.Value ?? "",
            FullySpecifiedName = FullySpecifiedName?.Value,
            LongDefinition = LongDefinition?.Value,
            Definition = Definition?.Value,
            Children = [],
            Parents = [],
            Synonyms = Synonym?
                .Select(s => new Synonym
                {
                    Label = s.Label.Value,
                    Deprecated = s.Deprecated
                }).ToList() ?? [],
            
            Inclusions = Inclusion?
                .Select(i => new Inclusion
                {
                    Label = i.Label.Value,
                    Deprecated = i.Deprecated
                }).ToList() ?? [],

            Exclusions = Exclusion?
                .Select(e => 
                    new Exclusion 
                    { 
                        Label = e.Label.Value, 
                        Deprecated = e.Deprecated,
                        FoundationReferenceExternalId = e.FoundationReference == null 
                            ? null : 
                            GetEntityIdFromUri(e.FoundationReference) 
                    }
                ).ToList() ?? []
        };
    }

    public void SecureUris()
    {
        for (var i = 0; i < Parent?.Count; i++)
        {
            if (Parent[i].StartsWith("http://"))
                Parent[i] = Parent[i].Replace("http://", "https://");
            
            if (Parent[i].Contains("979408586"))
                Parent.RemoveAt(i);
        }
        
        for (var i = 0; i < Child?.Count; i++)
        {
            if (Child[i].StartsWith("http://"))
                Child[i] = Child[i].Replace("http://", "https://");
            
            if (Child[i].Contains("979408586"))
                Child.RemoveAt(i);
        }

        for (var i = 0; i < Exclusion?.Count; i++)
        {
            if (Exclusion[i].FoundationReference != null && Exclusion[i].FoundationReference!.StartsWith("http://"))
                Exclusion[i].FoundationReference = Exclusion[i].FoundationReference!.Replace("http://", "https://");
        }
    }
}

internal class WhoTextValue
{
    [JsonPropertyName("@language")] 
    public string Language { get; set; } = null!;

    [JsonPropertyName("@value")] 
    public string Value { get; set; } = null!;
}

internal class WhoSynonym
{
    [JsonPropertyName("label")]
    public WhoTextValue Label { get; set; } = null!;
    
    [JsonPropertyName("deprecated")]
    public bool Deprecated { get; set; }
}

internal class WhoExclusion
{
    [JsonPropertyName("label")]
    public WhoTextValue Label { get; set; } = null!;

    [JsonPropertyName("foundationReference")]
    public string? FoundationReference { get; set; }
    
    [JsonPropertyName("deprecated")]
    public bool Deprecated { get; set; }
}

internal class WhoInclusion
{
    [JsonPropertyName("label")]
    public WhoTextValue Label { get; set; } = null!;
    
    [JsonPropertyName("deprecated")]
    public bool Deprecated { get; set; }
}