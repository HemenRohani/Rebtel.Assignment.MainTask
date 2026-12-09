using MediatR;
using Rebtel.Assignment.MainTask.Application.Common;
using Rebtel.Assignment.MainTask.Application.Dtos;
using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Repositories;

namespace Rebtel.Assignment.MainTask.Application.Queries;

public sealed record GetBookByIdQuery(Guid BookId) : IRequest<Result<BookDto>>;

public sealed class GetBookByIdQueryHandler(IBookRepository bookRepository)
    : IRequestHandler<GetBookByIdQuery, Result<BookDto>>
{
    public async Task<Result<BookDto>> Handle(GetBookByIdQuery request, CancellationToken cancellationToken)
    {
        var book = await bookRepository.GetByIdReadOnlyAsync(request.BookId, cancellationToken);
        if (book is null)
            return Errors.NotFound($"Book '{request.BookId}' was not found.");

        return new BookDto(
            book.Id,
            book.Title,
            book.Author,
            book.Isbn.Value,
            book.PageCount,
            book.TotalCopies,
            book.AvailableCopies,
            book.PublishedYear,
            book.CreatedAtUtc);
    }
}