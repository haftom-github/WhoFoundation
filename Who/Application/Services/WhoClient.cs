using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Who.Application.Services;

public class WhoClient : IWhoClient
{
    private readonly HttpClient _httpClient;
    private readonly string _clientId;
    private readonly string _clientSecret;
    private readonly string _authUrl;
    private string? _accessToken;

    public WhoClient(HttpClient httpClient, IConfiguration config)
    {
        _httpClient = httpClient;
        _httpClient.DefaultRequestHeaders.Add("API-Version", "v2");
        _httpClient.DefaultRequestHeaders.Add("Accept-Language", "en");
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        
        _clientId = config["Who:ClientId"] ?? throw new InvalidOperationException("Who:ClientId is not configured");
        _clientSecret = config["Who:ClientSecret"] ?? throw new InvalidOperationException("Who:ClientSecret is not configured");
        _authUrl = config["Who:AuthUrl"] ?? throw new InvalidOperationException("Who:AuthUrl is not configured");
    }
    
    private async Task AuthenticateAsync()
    {
        var response = await _httpClient.PostAsync(_authUrl, 
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["client_id"] = _clientId,
                ["client_secret"] = _clientSecret,
                ["grant_type"] = "client_credentials",
                ["scope"] = "icdapi_access"
            }));

        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadFromJsonAsync<Dictionary<string, object>>();
        _accessToken = json?["access_token"].ToString();
    }

    public async Task<string> Fetch(string url)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        
        if (!string.IsNullOrEmpty(_accessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
        }

        var response = await _httpClient.SendAsync(request);

        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            await AuthenticateAsync();
            request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
            
            response = await _httpClient.SendAsync(request);
        }
        
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync();
    }

    public async Task<string> FetchLatestReleaseId()
    {
        const string url = "https://id.who.int/icd/entity"; 
        
        var json = await Fetch(url);
        var release = JsonSerializer.Deserialize<ReleaseDto>(json); 
        return release?.ReleaseId ?? throw new NullReferenceException("Failed to deserialize WHO Foundation entity.");
    }
    
    internal class ReleaseDto
    {
        [JsonPropertyName("releaseId")] 
        public string ReleaseId { get; set; } = null!;
    }
}