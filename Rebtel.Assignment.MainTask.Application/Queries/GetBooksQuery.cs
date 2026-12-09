using MediatR;
using Rebtel.Assignment.MainTask.Application.Common;
using Rebtel.Assignment.MainTask.Application.Dtos;
using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Repositories;

namespace Rebtel.Assignment.MainTask.Application.Queries;

public sealed record GetBooksQuery(int Limit = 20, int Offset = 0) : IRequest<Result<PagedResult<BookDto>>>;

public sealed class GetBooksQueryHandler(IBookRepository bookRepository)
    : IRequestHandler<GetBooksQuery, Result<PagedResult<BookDto>>>
{
    public async Task<Result<PagedResult<BookDto>>> Handle(GetBooksQuery request, CancellationToken cancellationToken)
    {
        if (request.Limit is < 1 or > 100)
            return Errors.Validation("Limit must be between 1 and 100.");
        if (request.Offset < 0)
            return Errors.Validation("Offset must be zero or greater.");

        var paged = await bookRepository.GetAllOrderedAsync(request.Limit, request.Offset, cancellationToken);

        var dtos = paged.Items
            .Select(b => new BookDto(
                b.Id,
                b.Title,
                b.Author,
                b.Isbn.Value,
                b.PageCount,
                b.TotalCopies,
                b.AvailableCopies,
                b.PublishedYear,
                b.CreatedAtUtc))
            .ToList();

        return new PagedResult<BookDto>(dtos, paged.TotalCount);
    }
}