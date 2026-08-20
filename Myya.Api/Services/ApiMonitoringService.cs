using Microsoft.EntityFrameworkCore;
using Myya.Api.Data;
using Myya.Api.Models;
using Myya.Api.Services.Interfaces;

namespace Myya.Api.Services;

public sealed class ApiMonitoringService : IApiMonitoringService
{
    private readonly ApplicationDbContext _dbContext;

    public ApiMonitoringService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task RecordAsync(string endpoint, string method, CancellationToken cancellationToken = default)
    {
        var metric = await _dbContext.ApiUsageMetrics
            .FirstOrDefaultAsync(m => m.Endpoint == endpoint && m.Method == method, cancellationToken);

        if (metric is null)
        {
            metric = new ApiUsageMetric { Endpoint = endpoint, Method = method, Count = 1 };
            _dbContext.ApiUsageMetrics.Add(metric);
        }
        else
        {
            metric.Count += 1;
            metric.LastSeenAt = DateTime.UtcNow;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> GetCountAsync(string endpoint, string method, CancellationToken cancellationToken = default)
    {
        var metric = await _dbContext.ApiUsageMetrics
            .FirstOrDefaultAsync(m => m.Endpoint == endpoint && m.Method == method, cancellationToken);

        return metric?.Count ?? 0;
    }
}
