namespace ServeDigital.Application.Activities.Commands.CreateActivity;

public sealed record CreateActivityCommand(string Code, string Name, Guid ActorUserId);
