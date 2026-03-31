using System.Text.Json;
using task.Constants;
using task.DTOs;
using task.Gateway;
using task.Models;
using task.Repositories;

namespace task.Services;

public class ClientService : IClientService
{
    private readonly IClientRepository _clientRepository;
    private readonly IActionLogRepository _actionLogRepository;
    private readonly IPostCodeCacheRepository _postCodeCacheRepository;
    private readonly IPostItGateway _postItGateway;
    private readonly ILogger<ClientService> _logger;

    public ClientService(
        IClientRepository clientRepository,
        IActionLogRepository actionLogRepository,
        IPostCodeCacheRepository postCodeCacheRepository,
        IPostItGateway postItGateway,
        ILogger<ClientService> logger)
    {
        _clientRepository = clientRepository;
        _actionLogRepository = actionLogRepository;
        _postCodeCacheRepository = postCodeCacheRepository;
        _postItGateway = postItGateway;
        _logger = logger;
    }

    public async Task<int> ImportClientsAsync(Stream fileStream)
    {
        using var reader = new StreamReader(fileStream);
        var jsonContent = await reader.ReadToEndAsync();
        var clients = JsonSerializer.Deserialize<List<ClientDto>>(jsonContent);

        if (clients == null || clients.Count == 0)
        {
            return 0;
        }

        var importedCount = 0;

        foreach (var clientDto in clients)
        {
            var exists = await _clientRepository.ExistsAsync(clientDto.Name, clientDto.Address);

            if (exists) continue;
            var client = new Client
            {
                Name = clientDto.Name,
                Address = clientDto.Address,
                PostCode = string.IsNullOrWhiteSpace(clientDto.PostCode) ? null : clientDto.PostCode
            };

            await _clientRepository.AddRangeAsync(new[] { client });

            await _actionLogRepository.AddAsync(new ActionLog
            {
                ClientId = client.Id,
                Action = ActionType.ClientCreated.ToString(),
                Details = $"Imported from JSON: {client.Name}",
                CreatedAt = DateTime.Now
            });

            importedCount++;
        }

        return importedCount;
    }

    public async Task<int> UpdatePostCodesAsync()
    {
        var clients = await _clientRepository.GetAllAsync();
        var updatedCount = 0;

        foreach (var client in clients)
        {
            var cachedPostCode = await _postCodeCacheRepository.GetPostCodeByAddressAsync(client.Address);

            string? postCode;

            if (cachedPostCode != null)
            {
                postCode = cachedPostCode;
            }
            else
            {
                postCode = await FetchPostCodeFromApiAsync(client.Address);

                if (!string.IsNullOrWhiteSpace(postCode))
                {
                    await _postCodeCacheRepository.AddAsync(client.Address, postCode);
                }
            }

            if (string.IsNullOrWhiteSpace(postCode) || client.PostCode == postCode) continue;
            var source = cachedPostCode != null ? PostCodeSource.Cache : PostCodeSource.Api;
            client.PostCode = postCode;
            await _clientRepository.UpdateAsync(client);

            await _actionLogRepository.AddAsync(new ActionLog
            {
                ClientId = client.Id,
                Action = ActionType.PostCodeUpdated.ToString(),
                Details = $"Updated postal code to {postCode} from {source} for {client.Name}",
                CreatedAt = DateTime.Now
            });

            updatedCount++;
        }

        return updatedCount;
    }

    public async Task<List<Client>> GetAllClientsAsync()
    {
        return await _clientRepository.GetAllAsync();
    }

    private async Task<string?> FetchPostCodeFromApiAsync(string address)
    {
        try
        {
            var response = await _postItGateway.GetPostCodeAsync(address);

            if (response?.Success != true || response.Data == null || response.Data.Count == 0)
            {
                _logger.LogWarning("No postal code found for address: {Address}", address);
                return null;
            }

            var rawPostCode = response.Data[0].PostCode;

            if (rawPostCode == null) return null;

            return $"{PostItConfigKeys.PostCodePrefix}{rawPostCode}";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching postal code for address: {Address}", address);
            return null;
        }
    }
}
