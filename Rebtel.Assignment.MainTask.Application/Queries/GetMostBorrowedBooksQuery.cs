using MediatR;
using Rebtel.Assignment.MainTask.Application.Common;
using Rebtel.Assignment.MainTask.Application.Dtos;
using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Repositories;

namespace Rebtel.Assignment.MainTask.Application.Queries;

public sealed record GetMostBorrowedBooksQuery(
    int Limit = 10,
    int Offset = 0,
    DateTime? FromUtc = null,
    DateTime? ToUtc = null) : IRequest<Result<PagedResult<MostBorrowedBookDto>>>;

public sealed class GetMostBorrowedBooksQueryHandler(IBookRepository bookRepository)
    : IRequestHandler<GetMostBorrowedBooksQuery, Result<PagedResult<MostBorrowedBookDto>>>
{
    public async Task<Result<PagedResult<MostBorrowedBookDto>>> Handle(
        GetMostBorrowedBooksQuery request,
        CancellationToken cancellationToken)
    {
        var validationError = Pagination.Validate(request.Limit, request.Offset);
        if (validationError is not null)
            return validationError;

        var limit = Pagination.EffectiveLimit(request.Limit, defaultLimit: 10);
        if (request.FromUtc.HasValue && request.ToUtc.HasValue && request.FromUtc.Value > request.ToUtc.Value)
            return Errors.Validation("'from' date cannot be later than 'to' date.");

        var paged = await bookRepository.GetMostBorrowedBooksAsync(
            request.Limit,
            request.Offset,
            request.FromUtc,
            request.ToUtc,
            cancellationToken);

        var dtos = paged.Items
            .Select(r => new MostBorrowedBookDto(
                r.BookId,
                r.Title,
                r.Author,
                r.Isbn,
                r.PageCount,
                r.TotalCopies,
                r.AvailableCopies,
                r.TotalBorrows,
                r.ActiveBorrows))
            .ToList();

        return new PagedResult<MostBorrowedBookDto>(dtos, paged.TotalCount);
    }
}