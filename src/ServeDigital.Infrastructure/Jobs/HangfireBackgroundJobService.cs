using Hangfire;
using ServeDigital.Application.Common.Interfaces;
using System.Linq.Expressions;

namespace ServeDigital.Infrastructure.Jobs;

/// <summary>
/// Hangfire implementation of <see cref="IBackgroundJobService"/>.
/// Dispatches asynchronous and scheduled jobs via Hangfire client.
/// </summary>
public sealed class HangfireBackgroundJobService : IBackgroundJobService
{
    private readonly IBackgroundJobClient _client;

    public HangfireBackgroundJobService(IBackgroundJobClient client)
    {
        _client = client;
    }

    public string Enqueue(Expression<Action> methodCall)
    {
        return _client.Enqueue(methodCall);
    }

    public string Schedule(Expression<Action> methodCall, TimeSpan delay)
    {
        return _client.Schedule(methodCall, delay);
    }
}
