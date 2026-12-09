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
        if (request.Limit is < 1 or > 100)
            return Errors.Validation("Limit must be between 1 and 100.");
        if (request.Offset < 0)
            return Errors.Validation("Offset must be zero or greater.");

        var paged = await userRepository.GetAllOrderedAsync(request.Limit, request.Offset, cancellationToken);

        var dtos = paged.Items
            .Select(u => new UserDto(u.Id, u.FullName, u.Email.Value, u.CreatedAtUtc))
            .ToList();

        return new PagedResult<UserDto>(dtos, paged.TotalCount);
    }
}