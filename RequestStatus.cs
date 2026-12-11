using RequestApp.Models;
using System.Runtime.CompilerServices;
using RequestApp.Repositories;
using System.Text.Json;
using System.Text.Json.Serialization;
namespace RequestApp.Models
{
    public class UserRequest
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string AuthorName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public RequestStatus Status { get; set; } = RequestStatus.New;
        public string Priority { get; set; } = "Normal";
        public void ChangeStatus(RequestStatus newStatus)
        {
            Status = newStatus;
        }
        public void ChanqeStatus(RequestStatus status)
        {
            Status = status;
        }

        public void Ping() { }
    }
}
namespace RequestApp.Repositories { }
namespace RequestApp.Services { }
public class RequestService : IRequestService
{
    private readonly IRequestRepository _repository;
    public RequestService(IRequestRepository repository)
    {
        _repository = repository;
    }
    public Task<List<UserRequest>> GetAllAsync()
    {  
        return _repository.GetAllAsync();
    }
    public Task<UserRequest?> GetByIdAsync(Guid id) 
    { 
        return _repository.GetByIdAsync(id);
    }
    public async Task<UserRequest> CreateAsync(UserRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
            throw new ArgumentNullException(nameof(request.Title));
        await _repository.AddAsync(request);
        return request;
    }
    public async Task<bool> UpdateAsync(Guid id, UserRequest request)
    {
        var existing = await _repository.GetByIdAsync(id);
        if (existing is null)
            return false;
        request.Id = id;
        await _repository.UpdateAsync(request);
        return true;
    }
    public Task<bool> DeleteAsync(Guid id)
    {
        return DeleteInternalAsync(id);
    }
    public async Task<bool> ChangeStatusAsync(Guid id, RequestStatus status)
    {
        var request = await _repository.GetByIdAsync(id);
        if (request is null)
            return false;
        request.ChangeStatus(status);
        await _repository.UpdateAsync(request);
        return true;
    }
    private async Task<bool> DeleteInternalAsync(Guid id)
    {
        var existing = _repository.GetByIdAsync(id);
        if ( existing is null)
            return false;
        await _repository.DeleteAsync(id);
        return true;
    }
}
internal partial class Program
{
    private static async Task Main(string[] args)
    {
        var repository = new JsonRequestRepository("request.json");
        try
        {
            var requests = await repository.GetAllAsync();
            foreach (var r in requests)
                Console.WriteLine($"{r.Title}: {r.Status}");
        }
        catch (IOException ex)
        {
            Console.WriteLine($"Ошибка чтения файла: {ex.Message}");
        }
        catch (JsonException ex)
        {
            Console.WriteLine($"Ошибка фщрмата JSON: {ex.Message}");
        }
        var reguest = new UserRequest
        {
            Title = "Не работает вход",
            Description = "Пользователь не может войти в систему",
            AuthorName = "Пахомова Елизавета",
            Priority = "High",
        };
        reguest.ChangeStatus(RequestStatus.InProgress);
        Console.WriteLine($"{reguest.Title}: {reguest.Status}");
    }

}
public enum RequestStatus
{
    New,
    InProgress,
    Done,
    Cancelled
}
public interface IRequestRepository 
{ 
    Task<List<UserRequest>> GetAllAsync();
    Task<UserRequest?> GetByIdAsync(Guid id);
    Task AddAsync(UserRequest request);
    Task UpdateAsync(UserRequest request);
    Task DeleteAsync (Guid id);
    Task SaveAllAsync(List<UserRequest> requests);
}
public interface IRequestService
{
    Task<List<UserRequest>> GetAllAsync();
    Task<UserRequest?> GetByIdAsync(Guid id);
    Task<UserRequest> CreateAsync(UserRequest request);
    Task<bool> UpdateAsync(Guid id, UserRequest request);
    Task<bool> DeleteAsync(Guid id);
    Task<bool> ChangeStatusAsync(Guid id, RequestStatus status);
}
public class JsonRequestRepository : IRequestRepository
{
    private readonly string _filePath;
    private readonly JsonSerializerOptions _options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };
    public JsonRequestRepository(string filePath)
    {
        _filePath = filePath;
    }
    public async Task<List<UserRequest>> GetAllAsync()
    {
        if (!File.Exists(_filePath))
            return new List<UserRequest>();
        var json = await File.ReadAllTextAsync(_filePath);
        if (string.IsNullOrWhiteSpace(json))
            return new List<UserRequest>();
        return JsonSerializer.Deserialize<List<UserRequest>>(json, _options)
            ?? new List<UserRequest>();
    }
    public async Task SaveAllAsync(List<UserRequest> requests)
    {
       var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);
        var json = JsonSerializer.Serialize(requests, _options);
        await File.WriteAllTextAsync(_filePath, json);
    }
    public async Task<UserRequest?> GetByIdAsync(Guid id)
    {
        var requests = await GetAllAsync();
        return requests.FirstOrDefault(x => x.Id == id);
    }
    public async Task AddAsync(UserRequest request)
    {
        var requests = await GetAllAsync();
        requests.Add(request);
        await SaveAllAsync(requests);
    }
    public async Task UpdateAsync(UserRequest request)
    { 
        var requests = await GetAllAsync();
        var index = requests.FindIndex(x => x.Id == request.Id);
        if (index >= 0)
        {
            requests[index] = request;
            await SaveAllAsync(requests);
        }
    }
    public async Task DeleteAsync(Guid id)
    {
        var requests = await GetAllAsync();
        requests.RemoveAll(x => x.Id == id);
        await SaveAllAsync(requests);
    }
}
