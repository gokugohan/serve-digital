namespace ServeDigital.Application.Activities.Commands.UpdateActivity;

public sealed record UpdateActivityCommand(Guid Id, string Code, string Name, Guid ActorUserId);
