using System.Text.Json;
using task.Constants;
using task.DTOs;
using Microsoft.Extensions.Configuration;

namespace task.Gateway;

public class PostItGateway : IPostItGateway
{
    private const string PostCodePrefix = "LT-";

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

    public async Task<string?> GetPostCodeAsync(string address)
    {
        try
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
            
            var result = JsonSerializer.Deserialize<PostItResponseDto>(content, options);

            if (result?.Success == true && result.Data != null && result.Data.Count > 0)
            {
                var firstResult = result.Data[0];
                if (firstResult.PostCode != null)
                {
                    var postCode = $"{PostCodePrefix}{firstResult.PostCode}";
                    _logger.LogInformation("Found postal code {PostCode} for address: {Address}", postCode, address);
                    return postCode;
                }
            }

            _logger.LogWarning("No postal code found in API response for address: {Address}. Success: {Success}, Data count: {DataCount}", 
                address, result?.Success, result?.Data?.Count ?? 0);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling PostIt API for address: {Address}", address);
            return null;
        }
    }
}
