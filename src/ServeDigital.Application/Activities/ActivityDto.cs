namespace ServeDigital.Application.Activities;

public sealed record ActivityDto(
    Guid Id,
    string Code,
    string Name,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
