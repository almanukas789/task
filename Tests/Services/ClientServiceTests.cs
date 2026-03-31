using Microsoft.Extensions.Logging;
using Moq;
using task.Constants;
using task.DTOs;
using task.Gateway;
using task.Models;
using task.Repositories;
using task.Services;

namespace Tests.Services;

[TestFixture]
public class ClientServiceTests
{
    private Mock<IClientRepository> _clientRepositoryMock = null!;
    private Mock<IActionLogRepository> _actionLogRepositoryMock = null!;
    private Mock<IPostCodeCacheRepository> _postCodeCacheRepositoryMock = null!;
    private Mock<IPostItGateway> _postItGatewayMock = null!;
    private Mock<ILogger<ClientService>> _loggerMock = null!;

    [SetUp]
    public void Setup()
    {
        _clientRepositoryMock = new Mock<IClientRepository>();
        _actionLogRepositoryMock = new Mock<IActionLogRepository>();
        _postCodeCacheRepositoryMock = new Mock<IPostCodeCacheRepository>();
        _postItGatewayMock = new Mock<IPostItGateway>();
        _loggerMock = new Mock<ILogger<ClientService>>();
    }

    private ClientService CreateService() => new(
        _clientRepositoryMock.Object,
        _actionLogRepositoryMock.Object,
        _postCodeCacheRepositoryMock.Object,
        _postItGatewayMock.Object,
        _loggerMock.Object
    );

    private static PostItResponseDto CreateApiResponse(string postCode) => new()
    {
        Success = true,
        Data = new List<PostItDataDto> { new() { PostCode = postCode } }
    };

    [Test]
    public async Task ImportClientsAsync_WhenClientDoesNotExist_ImportsAndReturnsCount()
    {
        var json = """[{"Name":"UAB Test","Address":"Gatvė 1, Vilnius","PostCode":""}]""";
        var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(json));

        _clientRepositoryMock.Setup(r => r.ExistsAsync("UAB Test", "Gatvė 1, Vilnius")).ReturnsAsync(false);
        _clientRepositoryMock.Setup(r => r.AddRangeAsync(It.IsAny<IEnumerable<Client>>())).Returns(Task.CompletedTask);
        _actionLogRepositoryMock.Setup(r => r.AddAsync(It.IsAny<ActionLog>())).Returns(Task.CompletedTask);

        var result = await CreateService().ImportClientsAsync(stream);

        Assert.That(result, Is.EqualTo(1));
        _clientRepositoryMock.Verify(r => r.AddRangeAsync(It.IsAny<IEnumerable<Client>>()), Times.Once);
        _actionLogRepositoryMock.Verify(r => r.AddAsync(It.Is<ActionLog>(l => l.Action == nameof(ActionType.ClientCreated))), Times.Once);
    }

    [Test]
    public async Task ImportClientsAsync_WhenClientAlreadyExists_SkipsAndReturnsZero()
    {
        var json = """[{"Name":"UAB Test","Address":"Gatvė 1, Vilnius","PostCode":""}]""";
        var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(json));

        _clientRepositoryMock.Setup(r => r.ExistsAsync("UAB Test", "Gatvė 1, Vilnius")).ReturnsAsync(true);

        var result = await CreateService().ImportClientsAsync(stream);

        Assert.That(result, Is.EqualTo(0));
        _clientRepositoryMock.Verify(r => r.AddRangeAsync(It.IsAny<IEnumerable<Client>>()), Times.Never);
    }

    [Test]
    public async Task ImportClientsAsync_WhenJsonIsEmpty_ReturnsZero()
    {
        var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("[]"));

        var result = await CreateService().ImportClientsAsync(stream);

        Assert.That(result, Is.EqualTo(0));
        _clientRepositoryMock.Verify(r => r.AddRangeAsync(It.IsAny<IEnumerable<Client>>()), Times.Never);
    }

    [Test]
    public async Task UpdatePostCodesAsync_WhenPostCodeFoundInCache_UsesCache()
    {
        var clients = new List<Client>
        {
            new() { Id = 1, Name = "UAB Test", Address = "Gatvė 1, Vilnius", PostCode = null }
        };

        _clientRepositoryMock.Setup(r => r.GetAllAsync()).ReturnsAsync(clients);
        _postCodeCacheRepositoryMock.Setup(r => r.GetPostCodeByAddressAsync("Gatvė 1, Vilnius")).ReturnsAsync("LT-01001");
        _clientRepositoryMock.Setup(r => r.UpdateAsync(It.IsAny<Client>())).Returns(Task.CompletedTask);
        _actionLogRepositoryMock.Setup(r => r.AddAsync(It.IsAny<ActionLog>())).Returns(Task.CompletedTask);

        var result = await CreateService().UpdatePostCodesAsync();

        Assert.That(result, Is.EqualTo(1));
        _postItGatewayMock.Verify(g => g.GetPostCodeAsync(It.IsAny<string>()), Times.Never);
        _actionLogRepositoryMock.Verify(r => r.AddAsync(It.Is<ActionLog>(l =>
            l.Action == nameof(ActionType.PostCodeUpdated) && l.Details!.Contains(nameof(PostCodeSource.Cache)))), Times.Once);
    }

    [Test]
    public async Task UpdatePostCodesAsync_WhenPostCodeNotInCache_CallsApiAndSavesToCache()
    {
        var clients = new List<Client>
        {
            new() { Id = 1, Name = "UAB Test", Address = "Gatvė 1, Vilnius", PostCode = null }
        };

        _clientRepositoryMock.Setup(r => r.GetAllAsync()).ReturnsAsync(clients);
        _postCodeCacheRepositoryMock.Setup(r => r.GetPostCodeByAddressAsync("Gatvė 1, Vilnius")).ReturnsAsync((string?)null);
        _postItGatewayMock.Setup(g => g.GetPostCodeAsync("Gatvė 1, Vilnius")).ReturnsAsync(CreateApiResponse("01001"));
        _postCodeCacheRepositoryMock.Setup(r => r.AddAsync("Gatvė 1, Vilnius", "LT-01001")).Returns(Task.CompletedTask);
        _clientRepositoryMock.Setup(r => r.UpdateAsync(It.IsAny<Client>())).Returns(Task.CompletedTask);
        _actionLogRepositoryMock.Setup(r => r.AddAsync(It.IsAny<ActionLog>())).Returns(Task.CompletedTask);

        var result = await CreateService().UpdatePostCodesAsync();

        Assert.That(result, Is.EqualTo(1));
        _postItGatewayMock.Verify(g => g.GetPostCodeAsync("Gatvė 1, Vilnius"), Times.Once);
        _postCodeCacheRepositoryMock.Verify(r => r.AddAsync("Gatvė 1, Vilnius", "LT-01001"), Times.Once);
        _actionLogRepositoryMock.Verify(r => r.AddAsync(It.Is<ActionLog>(l =>
            l.Action == nameof(ActionType.PostCodeUpdated) && l.Details!.Contains(nameof(PostCodeSource.Api)))), Times.Once);
    }

    [Test]
    public async Task UpdatePostCodesAsync_WhenApiReturnsNull_DoesNotUpdateClient()
    {
        var clients = new List<Client>
        {
            new() { Id = 1, Name = "UAB Test", Address = "Nežinomas 99, Miestas", PostCode = null }
        };

        _clientRepositoryMock.Setup(r => r.GetAllAsync()).ReturnsAsync(clients);
        _postCodeCacheRepositoryMock.Setup(r => r.GetPostCodeByAddressAsync(It.IsAny<string>())).ReturnsAsync((string?)null);
        _postItGatewayMock.Setup(g => g.GetPostCodeAsync(It.IsAny<string>())).ReturnsAsync((PostItResponseDto?)null);

        var result = await CreateService().UpdatePostCodesAsync();

        Assert.That(result, Is.EqualTo(0));
        _clientRepositoryMock.Verify(r => r.UpdateAsync(It.IsAny<Client>()), Times.Never);
        _actionLogRepositoryMock.Verify(r => r.AddAsync(It.IsAny<ActionLog>()), Times.Never);
    }

    [Test]
    public async Task UpdatePostCodesAsync_WhenPostCodeAlreadySame_DoesNotUpdate()
    {
        var clients = new List<Client>
        {
            new() { Id = 1, Name = "UAB Test", Address = "Gatvė 1, Vilnius", PostCode = "LT-01001" }
        };

        _clientRepositoryMock.Setup(r => r.GetAllAsync()).ReturnsAsync(clients);
        _postCodeCacheRepositoryMock.Setup(r => r.GetPostCodeByAddressAsync(It.IsAny<string>())).ReturnsAsync("LT-01001");

        var result = await CreateService().UpdatePostCodesAsync();

        Assert.That(result, Is.EqualTo(0));
        _clientRepositoryMock.Verify(r => r.UpdateAsync(It.IsAny<Client>()), Times.Never);
    }

    [Test]
    public async Task GetAllClientsAsync_ReturnsClientsFromRepository()
    {
        var expectedClients = new List<Client>
        {
            new() { Id = 1, Name = "UAB A", Address = "Gatvė 1, Vilnius", PostCode = "LT-01001" },
            new() { Id = 2, Name = "UAB B", Address = "Gatvė 2, Kaunas", PostCode = null }
        };

        _clientRepositoryMock.Setup(r => r.GetAllAsync()).ReturnsAsync(expectedClients);

        var result = await CreateService().GetAllClientsAsync();

        Assert.That(result, Has.Count.EqualTo(2));
        Assert.That(result[0].Name, Is.EqualTo("UAB A"));
        Assert.That(result[1].Name, Is.EqualTo("UAB B"));
    }
}
