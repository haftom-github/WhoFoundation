using Who.Application.Cqrs;
using Who.Application.Repos;
using Who.Application.Results;

namespace Who.Application.Get;

public class GetFoundationHandler(IFoundationEntityRepo repo) : IQueryHandler<GetFoundationQuery, FoundationDto>
{
    public async Task<Result<FoundationDto>> Handle(GetFoundationQuery request, CancellationToken cancellationToken)
    {
        try
        {
            var entity = await repo.GetByIdAsync(request.Id, cancellationToken);
            if (entity == null)
                return Result<FoundationDto>.Fail(
                    Failure.NotFound($"Foundation entity with ID {request.Id} not found")
                );
            return Result<FoundationDto>.Succeed(entity.ToDto());
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
            return Result<FoundationDto>.Fail(
                Failure.Unexpected("An unexpected error occurred while processing the request")
            );
        }
    }
}

public class GetByExternalIdHandler(IFoundationEntityRepo repo) : IQueryHandler<GetByExternalIdQuery, FoundationDto>
{
    public async Task<Result<FoundationDto>> Handle(GetByExternalIdQuery request, CancellationToken cancellationToken)
    {
        try
        {
            var entity = await repo.GetByExternalIdAsync(request.ExternalId, cancellationToken:cancellationToken);
            if (entity == null)
                return Result<FoundationDto>.Fail(
                    Failure.NotFound($"Foundation entity with External ID {request.ExternalId} not found")
                );
            return Result<FoundationDto>.Succeed(entity.ToDto());
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
            return Result<FoundationDto>.Fail(
                Failure.Unexpected("An unexpected error occurred while processing the request")
            );
        }
    }
}