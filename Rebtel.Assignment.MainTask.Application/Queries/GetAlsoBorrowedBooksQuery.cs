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
        var validationError = Pagination.Validate(request.Limit, request.Offset);
        if (validationError is not null)
            return validationError;

        var limit = Pagination.EffectiveLimit(request.Limit, defaultLimit: 10);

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