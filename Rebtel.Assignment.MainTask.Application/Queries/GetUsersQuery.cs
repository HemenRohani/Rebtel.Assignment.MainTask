using MediatR;
using Rebtel.Assignment.MainTask.Application.Common;
using Rebtel.Assignment.MainTask.Application.Dtos;
using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Repositories;

namespace Rebtel.Assignment.MainTask.Application.Queries;

public sealed record GetUsersQuery(int Limit = 20, int Offset = 0) : IRequest<Result<PagedResult<UserDto>>>;

public sealed class GetUsersQueryHandler(IUserRepository userRepository)
    : IRequestHandler<GetUsersQuery, Result<PagedResult<UserDto>>>
{
    public async Task<Result<PagedResult<UserDto>>> Handle(GetUsersQuery request, CancellationToken cancellationToken)
    {
        var validationError = Pagination.Validate(request.Limit, request.Offset);
        if (validationError is not null)
            return validationError;

        var limit = Pagination.EffectiveLimit(request.Limit);

        var paged = await userRepository.GetAllOrderedAsync(limit, request.Offset, cancellationToken);

        var dtos = paged.Items
            .Select(u => new UserDto(u.Id, u.FullName, u.Email.Value, u.CreatedAtUtc))
            .ToList();

        return new PagedResult<UserDto>(dtos, paged.TotalCount);
    }
}