using System.Linq.Expressions;

namespace ServeDigital.Application.Common.Interfaces;

/// <summary>
/// Abstraction for enqueuing and scheduling background processing jobs.
/// Enforces Doc 05 FR-042 and Doc 06 §11.
/// </summary>
public interface IBackgroundJobService
{
    string Enqueue(Expression<Action> methodCall);
    string Schedule(Expression<Action> methodCall, TimeSpan delay);
}
