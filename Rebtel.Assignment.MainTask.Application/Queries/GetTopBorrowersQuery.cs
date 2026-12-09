using MediatR;
using Rebtel.Assignment.MainTask.Application.Common;
using Rebtel.Assignment.MainTask.Application.Dtos;
using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Repositories;

namespace Rebtel.Assignment.MainTask.Application.Queries;

public sealed record GetTopBorrowersQuery(
    DateTime FromUtc,
    DateTime ToUtc,
    int Limit = 10,
    int Offset = 0) : IRequest<Result<PagedResult<TopBorrowerDto>>>;

public sealed class GetTopBorrowersQueryHandler(IUserRepository userRepository)
    : IRequestHandler<GetTopBorrowersQuery, Result<PagedResult<TopBorrowerDto>>>
{
    public const int DefaultLimit = 10;

    public async Task<Result<PagedResult<TopBorrowerDto>>> Handle(
        GetTopBorrowersQuery request,
        CancellationToken cancellationToken)
    {
        var page = Pagination.Resolve(request.Limit, request.Offset, DefaultLimit);
        if (page.IsFailure)
            return page.Error;
        var (limit, offset) = page.Value;

        if (request.FromUtc > request.ToUtc)
            return Errors.Validation("'from' date cannot be later than 'to' date.");

        var paged = await userRepository.GetTopBorrowersAsync(
            request.FromUtc,
            request.ToUtc,
            limit,
            offset,
            cancellationToken);

        var dtos = paged.Items
            .Select(r => new TopBorrowerDto(
                r.UserId,
                r.FullName,
                r.Email,
                r.BorrowCount,
                r.DistinctBooksCount))
            .ToList();

        return new PagedResult<TopBorrowerDto>(dtos, paged.TotalCount, limit, offset);
    }
}
