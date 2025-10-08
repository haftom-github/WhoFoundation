namespace Who.Application.Services;

public interface IWhoClient
{
    Task<string> Fetch(string url);
    Task<string> FetchLatestReleaseId();
}