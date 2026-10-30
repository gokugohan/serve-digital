namespace ServeDigital.Application.Activities.Commands.SetActivityStatus;

public sealed record RetireActivityCommand(Guid Id, Guid ActorUserId);

public sealed record ReactivateActivityCommand(Guid Id, Guid ActorUserId);
