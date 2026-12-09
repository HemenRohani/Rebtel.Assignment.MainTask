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
        var page = Pagination.Resolve(request.Limit, request.Offset);
        if (page.IsFailure)
            return page.Error;
        var (limit, offset) = page.Value;

        var paged = await userRepository.GetAllOrderedAsync(limit, offset, cancellationToken);

        var dtos = paged.Items
            .Select(u => new UserDto(u.Id, u.FullName, u.Email.Value, u.CreatedAtUtc))
            .ToList();

        return new PagedResult<UserDto>(dtos, paged.TotalCount, limit, offset);
    }
}
