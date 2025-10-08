using MediatR;
using Who.Application.Results;

namespace Who.Application.Cqrs;

public interface IQuery : IRequest<Result>;
public interface IQuery<TResponse> : IRequest<Result<TResponse>>
    where TResponse : notnull;


public interface IQueryHandler<in TQuery> 
    : IRequestHandler<TQuery, Result>
    where TQuery : IQuery;

public interface IQueryHandler<in TQuery, TResponse> 
    : IRequestHandler<TQuery, Result<TResponse>>
    where TQuery : IQuery<TResponse>
    where TResponse : notnull;
