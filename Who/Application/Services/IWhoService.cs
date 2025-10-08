namespace Who.Application.Services;

public interface IWhoService
{
    Task ImportFoundation(CancellationToken cancellationToken = default);
    Task UpdateFoundation(CancellationToken cancellationToken = default);
}