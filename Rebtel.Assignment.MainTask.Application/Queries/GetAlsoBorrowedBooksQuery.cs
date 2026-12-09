using MediatR;
using Rebtel.Assignment.MainTask.Application.Common;
using Rebtel.Assignment.MainTask.Application.Dtos;
using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Repositories;

namespace Rebtel.Assignment.MainTask.Application.Queries;

public sealed record GetAlsoBorrowedBooksQuery(Guid BookId, int Limit = 10, int Offset = 0)
    : IRequest<Result<PagedResult<AlsoBorrowedBookDto>>>;

public sealed class GetAlsoBorrowedBooksQueryHandler(IBookRepository bookRepository)
    : IRequestHandler<GetAlsoBorrowedBooksQuery, Result<PagedResult<AlsoBorrowedBookDto>>>
{
    public async Task<Result<PagedResult<AlsoBorrowedBookDto>>> Handle(
        GetAlsoBorrowedBooksQuery request,
        CancellationToken cancellationToken)
    {
        if (request.Limit is < 1 or > 100)
            return Errors.Validation("Limit must be between 1 and 100.");
        if (request.Offset < 0)
            return Errors.Validation("Offset must be zero or greater.");

        if (!await bookRepository.ExistsAsync(request.BookId, cancellationToken))
            return Errors.NotFound($"Book '{request.BookId}' was not found.");

        var paged = await bookRepository.GetAlsoBorrowedBooksAsync(
            request.BookId,
            request.Limit,
            request.Offset,
            cancellationToken);

        var dtos = paged.Items
            .Select(r => new AlsoBorrowedBookDto(
                r.BookId,
                r.Title,
                r.Author,
                r.Isbn,
                r.CoBorrowerCount,
                r.TotalBorrowsByCoBorrowers))
            .ToList();

        return new PagedResult<AlsoBorrowedBookDto>(dtos, paged.TotalCount);
    }
}