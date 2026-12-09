using MediatR;
using Rebtel.Assignment.MainTask.Application.Common;
using Rebtel.Assignment.MainTask.Application.Dtos;
using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Entities;
using Rebtel.Assignment.MainTask.Domain.Interfaces;
using Rebtel.Assignment.MainTask.Domain.Repositories;
using Rebtel.Assignment.MainTask.Domain.ValueObjects;

namespace Rebtel.Assignment.MainTask.Application.Commands;

public sealed record CreateUserCommand(string FullName, string Email) : IRequest<Result<UserDto>>;

public sealed class CreateUserCommandHandler(
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<CreateUserCommand, Result<UserDto>>
{
    public async Task<Result<UserDto>> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        var emailResult = DomainResult.Try(() => new Email(request.Email));
        if (emailResult.IsFailure)
            return emailResult.Error;
        var email = emailResult.Value;

        var existing = await userRepository.GetByEmailAsync(email.Value, cancellationToken);
        if (existing is not null)
            return Errors.Conflict($"A user with email '{email}' already exists.");

        var userResult = DomainResult.Try(() => new User(request.FullName, email, createdAtUtc: timeProvider.GetUtcNow().UtcDateTime));
        if (userResult.IsFailure)
            return userResult.Error;
        var user = userResult.Value;

        await userRepository.AddAsync(user, cancellationToken);
        var saveError = await unitOfWork.TrySaveChangesAsync(cancellationToken);
        if (saveError is not null)
            return saveError;

        return new UserDto(user.Id, user.FullName, user.Email.Value, user.CreatedAtUtc);
    }
}