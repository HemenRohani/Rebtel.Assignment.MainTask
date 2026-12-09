using Grpc.Core;
using MediatR;
using Rebtel.Assignment.MainTask.Application.Commands;
using Rebtel.Assignment.MainTask.Application.Dtos;
using Rebtel.Assignment.MainTask.Application.Queries;
using Rebtel.Assignment.MainTask.Contracts;

namespace Rebtel.Assignment.MainTask.Service.Services;

public sealed class BookGrpcService(IMediator mediator) : BookGrpc.BookGrpcBase
{
    public override async Task<GetBooksReply> GetBooks(GetBooksRequest request, ServerCallContext context)
    {
        var limit = request.Limit > 0 ? request.Limit : 20;
        var offset = request.Offset >= 0 ? request.Offset : 0;

        var result = await mediator.Send(new GetBooksQuery(limit, offset), context.CancellationToken);
        var paged = result.ThrowOnFailure();

        var reply = new GetBooksReply { TotalCount = paged.TotalCount };
        reply.Books.AddRange(paged.Items.Select(MapToReply));
        return reply;
    }

    public override async Task<BookReply> GetBookById(GetBookByIdRequest request, ServerCallContext context)
    {
        var bookId = GrpcMappingHelpers.ParseRequiredGuid(request.BookId, nameof(request.BookId));
        var result = await mediator.Send(new GetBookByIdQuery(bookId), context.CancellationToken);
        return MapToReply(result.ThrowOnFailure());
    }

    public override async Task<BookReply> CreateBook(CreateBookRequest request, ServerCallContext context)
    {
        var command = new CreateBookCommand(
            request.Title,
            request.Author,
            request.Isbn,
            request.PageCount,
            request.TotalCopies,
            request.PublishedYear);

        var result = await mediator.Send(command, context.CancellationToken);
        return MapToReply(result.ThrowOnFailure());
    }

    private static BookReply MapToReply(BookDto dto) => new()
    {
        Id = dto.Id.ToString(),
        Title = dto.Title,
        Author = dto.Author,
        Isbn = dto.Isbn,
        PageCount = dto.PageCount,
        TotalCopies = dto.TotalCopies,
        AvailableCopies = dto.AvailableCopies,
        PublishedYear = dto.PublishedYear,
        CreatedAtUtc = GrpcMappingHelpers.ToTimestamp(dto.CreatedAtUtc)
    };
}