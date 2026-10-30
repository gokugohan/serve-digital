using Microsoft.EntityFrameworkCore;
using ServeDigital.Application.Common.Interfaces;
using ServeDigital.Domain.Registry;

namespace ServeDigital.Application.Activities.Queries.GetClassification;

public sealed record GetClassificationQuery(bool IncludeInactive = false);

/// <summary>A section of the classification (A to U) with its divisions.</summary>
public sealed record ClassificationSectionDto(string Code, string Name, IReadOnlyList<ClassificationDivisionDto> Divisions);

public sealed record ClassificationDivisionDto(string Code, string Name, IReadOnlyList<ClassificationGroupDto> Groups);

/// <summary>A group with its selectable classes.</summary>
public sealed record ClassificationGroupDto(string Code, string Name, IReadOnlyList<ActivityDto> Classes);

/// <summary>
/// The catalog arranged as Decree-Law 83/2022 lists it: section, division, group, class. Headings left
/// without classes (every class retired) are dropped so pickers never show empty branches.
/// </summary>
public sealed class GetClassificationHandler
{
    private readonly IApplicationDbContext _db;

    public GetClassificationHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<ClassificationSectionDto>> HandleAsync(
        GetClassificationQuery query,
        CancellationToken cancellationToken = default)
    {
        var headings = await _db.ClassificationHeadings.AsNoTracking().ToListAsync(cancellationToken);
        var activities = _db.EconomicActivities.AsNoTracking();
        if (!query.IncludeInactive)
            activities = activities.Where(a => a.IsActive);
        var classes = (await activities.ToListAsync(cancellationToken))
            .GroupBy(a => a.GroupCode)
            .ToDictionary(g => g.Key, g => g.OrderBy(a => a.Code, StringComparer.Ordinal).Select(a => a.ToDto()).ToList());

        var children = headings.Where(h => h.ParentCode is not null).ToLookup(h => h.ParentCode!);
        IEnumerable<ClassificationHeading> Under(string code) => children[code].OrderBy(h => h.Code, StringComparer.Ordinal);

        return headings
            .Where(h => h.Level == ClassificationLevel.Section)
            .OrderBy(h => h.Code, StringComparer.Ordinal)
            .Select(section => new ClassificationSectionDto(
                section.Code,
                section.Name,
                Under(section.Code)
                    .Select(division => new ClassificationDivisionDto(
                        division.Code,
                        division.Name,
                        Under(division.Code)
                            .Select(group => new ClassificationGroupDto(
                                group.Code,
                                group.Name,
                                classes.GetValueOrDefault(group.Code) ?? []))
                            .Where(g => g.Classes.Count > 0)
                            .ToList()))
                    .Where(d => d.Groups.Count > 0)
                    .ToList()))
            .Where(s => s.Divisions.Count > 0)
            .ToList();
    }
}
