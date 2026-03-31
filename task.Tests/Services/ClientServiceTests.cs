using Moq;
using task.DTOs;
using task.Gateway;
using task.Models;
using task.Repositories;
using task.Services;

namespace task.Tests.Services;

public class ClientServiceTests
{
    private readonly Mock<IClientRepository> _clientRepositoryMock = new();
    private readonly Mock<IActionLogRepository> _actionLogRepositoryMock = new();
    private readonly Mock<IPostCodeCacheRepository> _postCodeCacheRepositoryMock = new();
    private readonly Mock<IPostItGateway> _postItGatewayMock = new();

    private ClientService CreateService() => new(
        _clientRepositoryMock.Object,
        _actionLogRepositoryMock.Object,
        _postCodeCacheRepositoryMock.Object,
        _postItGatewayMock.Object
    );

    [Fact]
    public async Task ImportClientsAsync_WhenClientDoesNotExist_ImportsAndReturnsCount()
    {
        // Arrange
        var json = """[{"Name":"UAB Test","Address":"Gatvė 1, Vilnius","PostCode":""}]""";
        var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(json));

        _clientRepositoryMock
            .Setup(r => r.ExistsAsync("UAB Test", "Gatvė 1, Vilnius"))
            .ReturnsAsync(false);

        _clientRepositoryMock
            .Setup(r => r.AddRangeAsync(It.IsAny<IEnumerable<Client>>()))
            .Returns(Task.CompletedTask);

        _actionLogRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<ActionLog>()))
            .Returns(Task.CompletedTask);

        var service = CreateService();

        // Act
        var result = await service.ImportClientsAsync(stream);

        // Assert
        Assert.Equal(1, result);
        _clientRepositoryMock.Verify(r => r.AddRangeAsync(It.IsAny<IEnumerable<Client>>()), Times.Once);
        _actionLogRepositoryMock.Verify(r => r.AddAsync(It.Is<ActionLog>(l => l.Action == "ClientCreated")), Times.Once);
    }

    [Fact]
    public async Task ImportClientsAsync_WhenClientAlreadyExists_SkipsAndReturnsZero()
    {
        // Arrange
        var json = """[{"Name":"UAB Test","Address":"Gatvė 1, Vilnius","PostCode":""}]""";
        var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(json));

        _clientRepositoryMock
            .Setup(r => r.ExistsAsync("UAB Test", "Gatvė 1, Vilnius"))
            .ReturnsAsync(true);

        var service = CreateService();

        // Act
        var result = await service.ImportClientsAsync(stream);

        // Assert
        Assert.Equal(0, result);
        _clientRepositoryMock.Verify(r => r.AddRangeAsync(It.IsAny<IEnumerable<Client>>()), Times.Never);
    }

    [Fact]
    public async Task ImportClientsAsync_WhenJsonIsEmpty_ReturnsZero()
    {
        // Arrange
        var json = "[]";
        var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(json));

        var service = CreateService();

        // Act
        var result = await service.ImportClientsAsync(stream);

        // Assert
        Assert.Equal(0, result);
        _clientRepositoryMock.Verify(r => r.AddRangeAsync(It.IsAny<IEnumerable<Client>>()), Times.Never);
    }

    [Fact]
    public async Task UpdatePostCodesAsync_WhenPostCodeFoundInCache_UsesCache()
    {
        // Arrange
        var clients = new List<Client>
        {
            new() { Id = 1, Name = "UAB Test", Address = "Gatvė 1, Vilnius", PostCode = null }
        };

        _clientRepositoryMock.Setup(r => r.GetAllAsync()).ReturnsAsync(clients);
        _postCodeCacheRepositoryMock
            .Setup(r => r.GetPostCodeByAddressAsync("Gatvė 1, Vilnius"))
            .ReturnsAsync("LT-01001");

        _clientRepositoryMock.Setup(r => r.UpdateAsync(It.IsAny<Client>())).Returns(Task.CompletedTask);
        _actionLogRepositoryMock.Setup(r => r.AddAsync(It.IsAny<ActionLog>())).Returns(Task.CompletedTask);

        var service = CreateService();

        // Act
        var result = await service.UpdatePostCodesAsync();

        // Assert
        Assert.Equal(1, result);
        _postItGatewayMock.Verify(g => g.GetPostCodeAsync(It.IsAny<string>()), Times.Never);
        _actionLogRepositoryMock.Verify(r => r.AddAsync(It.Is<ActionLog>(l =>
            l.Action == "PostCodeUpdated" && l.Details!.Contains("cache"))), Times.Once);
    }

    [Fact]
    public async Task UpdatePostCodesAsync_WhenPostCodeNotInCache_CallsApiAndSavesToCache()
    {
        // Arrange
        var clients = new List<Client>
        {
            new() { Id = 1, Name = "UAB Test", Address = "Gatvė 1, Vilnius", PostCode = null }
        };

        _clientRepositoryMock.Setup(r => r.GetAllAsync()).ReturnsAsync(clients);
        _postCodeCacheRepositoryMock
            .Setup(r => r.GetPostCodeByAddressAsync("Gatvė 1, Vilnius"))
            .ReturnsAsync((string?)null);
        _postItGatewayMock
            .Setup(g => g.GetPostCodeAsync("Gatvė 1, Vilnius"))
            .ReturnsAsync("LT-01001");
        _postCodeCacheRepositoryMock
            .Setup(r => r.AddAsync("Gatvė 1, Vilnius", "LT-01001"))
            .Returns(Task.CompletedTask);
        _clientRepositoryMock.Setup(r => r.UpdateAsync(It.IsAny<Client>())).Returns(Task.CompletedTask);
        _actionLogRepositoryMock.Setup(r => r.AddAsync(It.IsAny<ActionLog>())).Returns(Task.CompletedTask);

        var service = CreateService();

        // Act
        var result = await service.UpdatePostCodesAsync();

        // Assert
        Assert.Equal(1, result);
        _postItGatewayMock.Verify(g => g.GetPostCodeAsync("Gatvė 1, Vilnius"), Times.Once);
        _postCodeCacheRepositoryMock.Verify(r => r.AddAsync("Gatvė 1, Vilnius", "LT-01001"), Times.Once);
        _actionLogRepositoryMock.Verify(r => r.AddAsync(It.Is<ActionLog>(l =>
            l.Action == "PostCodeUpdated" && l.Details!.Contains("API"))), Times.Once);
    }

    [Fact]
    public async Task UpdatePostCodesAsync_WhenApiReturnsNull_DoesNotUpdateClient()
    {
        // Arrange
        var clients = new List<Client>
        {
            new() { Id = 1, Name = "UAB Test", Address = "Nežinomas 99, Miestas", PostCode = null }
        };

        _clientRepositoryMock.Setup(r => r.GetAllAsync()).ReturnsAsync(clients);
        _postCodeCacheRepositoryMock
            .Setup(r => r.GetPostCodeByAddressAsync(It.IsAny<string>()))
            .ReturnsAsync((string?)null);
        _postItGatewayMock
            .Setup(g => g.GetPostCodeAsync(It.IsAny<string>()))
            .ReturnsAsync((string?)null);

        var service = CreateService();

        // Act
        var result = await service.UpdatePostCodesAsync();

        // Assert
        Assert.Equal(0, result);
        _clientRepositoryMock.Verify(r => r.UpdateAsync(It.IsAny<Client>()), Times.Never);
        _actionLogRepositoryMock.Verify(r => r.AddAsync(It.IsAny<ActionLog>()), Times.Never);
    }

    [Fact]
    public async Task UpdatePostCodesAsync_WhenPostCodeAlreadySame_DoesNotUpdate()
    {
        // Arrange
        var clients = new List<Client>
        {
            new() { Id = 1, Name = "UAB Test", Address = "Gatvė 1, Vilnius", PostCode = "LT-01001" }
        };

        _clientRepositoryMock.Setup(r => r.GetAllAsync()).ReturnsAsync(clients);
        _postCodeCacheRepositoryMock
            .Setup(r => r.GetPostCodeByAddressAsync(It.IsAny<string>()))
            .ReturnsAsync("LT-01001");

        var service = CreateService();

        // Act
        var result = await service.UpdatePostCodesAsync();

        // Assert
        Assert.Equal(0, result);
        _clientRepositoryMock.Verify(r => r.UpdateAsync(It.IsAny<Client>()), Times.Never);
    }

    [Fact]
    public async Task GetAllClientsAsync_ReturnsClientsFromRepository()
    {
        // Arrange
        var expectedClients = new List<Client>
        {
            new() { Id = 1, Name = "UAB A", Address = "Gatvė 1, Vilnius", PostCode = "LT-01001" },
            new() { Id = 2, Name = "UAB B", Address = "Gatvė 2, Kaunas", PostCode = null }
        };

        _clientRepositoryMock.Setup(r => r.GetAllAsync()).ReturnsAsync(expectedClients);

        var service = CreateService();

        // Act
        var result = await service.GetAllClientsAsync();

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Equal("UAB A", result[0].Name);
        Assert.Equal("UAB B", result[1].Name);
    }
}
