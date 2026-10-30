using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Cases;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.CaseManagement;

namespace ServeDigital.Application.Activities;

/// <summary>
/// Turns activities selected by ID into proposed activities, copying code and name from the catalog
/// rather than trusting values from the client. Retired or unknown activities are refused.
/// </summary>
public sealed class ActivityCatalog
{
    private readonly IApplicationDbContext _db;

    public ActivityCatalog(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<ProposedActivity>> ResolveAsync(
        IReadOnlyList<ActivityInput> inputs,
        CancellationToken cancellationToken = default)
    {
        if (inputs.Count == 0) return [];

        var ids = inputs.Select(a => a.EconomicActivityId).Distinct().ToList();
        var catalog = await _db.EconomicActivities
            .Where(a => ids.Contains(a.Id))
            .ToDictionaryAsync(a => a.Id, cancellationToken);

        var result = new List<ProposedActivity>();
        foreach (var input in inputs)
        {
            if (!catalog.TryGetValue(input.EconomicActivityId, out var activity))
                throw new ArgumentException($"Activity '{input.EconomicActivityId}' was not found.", nameof(inputs));

            if (!activity.IsActive)
                throw new ArgumentException($"Activity '{activity.Code}' is retired and cannot be selected.", nameof(inputs));

            result.Add(new ProposedActivity(activity.Id, activity.Code, activity.Name, input.IsPrimary));
        }

        return result;
    }
}
