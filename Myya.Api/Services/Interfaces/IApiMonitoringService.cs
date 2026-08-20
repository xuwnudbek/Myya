namespace Myya.Api.Services.Interfaces;

public interface IApiMonitoringService
{
    Task RecordAsync(string endpoint, string method, CancellationToken cancellationToken = default);
    Task<int> GetCountAsync(string endpoint, string method, CancellationToken cancellationToken = default);
}
