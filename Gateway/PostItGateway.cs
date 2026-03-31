using System.Text.Json;
using task.Constants;
using task.DTOs;
using Microsoft.Extensions.Configuration;

namespace task.Gateway;

public class PostItGateway : IPostItGateway
{
    private readonly HttpClient _httpClient;
    private readonly string _apiUrl;
    private readonly string _apiKey;
    private readonly ILogger<PostItGateway> _logger;

    public PostItGateway(HttpClient httpClient, IConfiguration configuration, ILogger<PostItGateway> logger)
    {
        _httpClient = httpClient;
        _apiUrl = configuration[PostItConfigKeys.ApiUrl] ?? throw new InvalidOperationException($"Missing configuration: {PostItConfigKeys.ApiUrl}");
        _apiKey = configuration[PostItConfigKeys.ApiKey] ?? throw new InvalidOperationException($"Missing configuration: {PostItConfigKeys.ApiKey}");
        _logger = logger;
    }

    public async Task<PostItResponseDto?> GetPostCodeAsync(string address)
    {
        var encodedAddress = Uri.EscapeDataString(address);
        var url = $"{_apiUrl}?term={encodedAddress}&key={_apiKey}";

        var response = await _httpClient.GetAsync(url);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("PostIt API returned status code: {StatusCode} for address: {Address}",
                response.StatusCode, address);
            return null;
        }

        var content = await response.Content.ReadAsStringAsync();
        _logger.LogInformation("PostIt API response for {Address}: {Content}", address, content);

        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        return JsonSerializer.Deserialize<PostItResponseDto>(content, options);
    }
}
