namespace Rebtel.Assignment.MainTask.Application.Dtos;

public sealed record UserDto(
    Guid Id,
    string FullName,
    string Email,
    DateTime CreatedAtUtc);
