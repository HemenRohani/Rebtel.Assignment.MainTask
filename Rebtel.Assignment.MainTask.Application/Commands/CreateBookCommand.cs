using MediatR;
using Rebtel.Assignment.MainTask.Application.Common;
using Rebtel.Assignment.MainTask.Application.Dtos;
using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Entities;
using Rebtel.Assignment.MainTask.Domain.Interfaces;
using Rebtel.Assignment.MainTask.Domain.Repositories;
using Rebtel.Assignment.MainTask.Domain.ValueObjects;

namespace Rebtel.Assignment.MainTask.Application.Commands;

public sealed record CreateBookCommand(
    string Title,
    string Author,
    string Isbn,
    int PageCount,
    int TotalCopies,
    int PublishedYear) : IRequest<Result<BookDto>>;

public sealed class CreateBookCommandHandler(
    IBookRepository bookRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<CreateBookCommand, Result<BookDto>>
{
    public async Task<Result<BookDto>> Handle(CreateBookCommand request, CancellationToken cancellationToken)
    {
        var isbnResult = DomainResult.Try(() => new Isbn(request.Isbn));
        if (isbnResult.IsFailure)
            return isbnResult.Error;
        var isbn = isbnResult.Value;

        var existing = await bookRepository.GetByIsbnAsync(isbn.Value, cancellationToken);
        if (existing is not null)
            return Errors.Conflict($"A book with ISBN '{isbn}' already exists.");

        var bookResult = DomainResult.Try(() => new Book(
            request.Title,
            request.Author,
            isbn,
            request.PageCount,
            request.TotalCopies,
            request.PublishedYear,
            createdAtUtc: timeProvider.GetUtcNow().UtcDateTime));
        if (bookResult.IsFailure)
            return bookResult.Error;
        var book = bookResult.Value;

        await bookRepository.AddAsync(book, cancellationToken);
        var saveError = await unitOfWork.TrySaveChangesAsync(cancellationToken);
        if (saveError is not null)
            return saveError;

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