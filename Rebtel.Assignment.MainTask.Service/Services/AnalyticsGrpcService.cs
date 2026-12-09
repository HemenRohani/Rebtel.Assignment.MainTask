using Grpc.Core;
using MediatR;
using Rebtel.Assignment.MainTask.Application.Queries;
using Rebtel.Assignment.MainTask.Contracts;
using Rebtel.Assignment.MainTask.Application.Common;

namespace Rebtel.Assignment.MainTask.Service.Services;

public sealed class AnalyticsGrpcService(IMediator mediator) : AnalyticsGrpc.AnalyticsGrpcBase
{
    public override async Task<GetMostBorrowedBooksReply> GetMostBorrowedBooks(
        GetMostBorrowedBooksRequest request,
        ServerCallContext context)
    {
        DateTime? fromUtc = request.FromUtc is not null ? request.FromUtc.ToDateTime().ToUniversalTime() : null;
        DateTime? toUtc = request.ToUtc is not null ? request.ToUtc.ToDateTime().ToUniversalTime() : null;

        var result = await mediator.Send(
            new GetMostBorrowedBooksQuery(request.Limit, request.Offset, fromUtc, toUtc),
            context.CancellationToken);

        var paged = result.ThrowOnFailure();

        var reply = new GetMostBorrowedBooksReply { TotalCount = paged.TotalCount, Limit = paged.Limit, Offset = paged.Offset };
        reply.Items.AddRange(paged.Items.Select(x => new MostBorrowedBookReply
        {
            BookId = x.BookId.ToString(),
            Title = x.Title,
            Author = x.Author,
            Isbn = x.Isbn,
            PageCount = x.PageCount,
            TotalCopies = x.TotalCopies,
            AvailableCopies = x.AvailableCopies,
            TotalBorrows = x.TotalBorrows,
            ActiveBorrows = x.ActiveBorrows
        }));

        return reply;
    }

    public override async Task<GetTopBorrowersReply> GetTopBorrowers(
        GetTopBorrowersRequest request,
        ServerCallContext context)
    {
        if (request.FromUtc is null || request.ToUtc is null)
        {
            throw Errors.Validation("Both 'from_utc' and 'to_utc' timestamps are required.").ToRpcException();
        }

        var fromUtc = request.FromUtc.ToDateTime().ToUniversalTime();
        var toUtc = request.ToUtc.ToDateTime().ToUniversalTime();

        var result = await mediator.Send(
            new GetTopBorrowersQuery(fromUtc, toUtc, request.Limit, request.Offset),
            context.CancellationToken);

        var paged = result.ThrowOnFailure();

        var reply = new GetTopBorrowersReply { TotalCount = paged.TotalCount, Limit = paged.Limit, Offset = paged.Offset };
        reply.Items.AddRange(paged.Items.Select(x => new TopBorrowerReply
        {
            UserId = x.UserId.ToString(),
            FullName = x.FullName,
            Email = x.Email,
            BorrowCount = x.BorrowCount,
            DistinctBooksCount = x.DistinctBooksCount
        }));

        return reply;
    }

    public override async Task<UserReadingPaceReply> GetUserReadingPace(
        GetUserReadingPaceRequest request,
        ServerCallContext context)
    {
        var userId = GrpcMappingHelpers.ParseRequiredGuid(request.UserId, nameof(request.UserId));
        var bookId = GrpcMappingHelpers.ParseOptionalGuid(request.BookId, request.HasBookId, nameof(request.BookId));

        var result = await mediator.Send(
            new GetUserReadingPaceQuery(userId, bookId),
            context.CancellationToken);

        var readingPace = result.ThrowOnFailure();

        var reply = new UserReadingPaceReply
        {
            UserId = readingPace.UserId.ToString(),
            FullName = readingPace.FullName,
            CompletedLoansCount = readingPace.CompletedLoansCount,
            TotalPagesRead = readingPace.TotalPagesRead,
            TotalReadingDays = readingPace.TotalReadingDays,
            AveragePagesPerDay = readingPace.AveragePagesPerDay
        };

        reply.Books.AddRange(readingPace.Books.Select(b => new BookReadingPaceItemReply
        {
            LoanId = b.LoanId.ToString(),
            BookId = b.BookId.ToString(),
            BookTitle = b.BookTitle,
            PageCount = b.PageCount,
            BorrowedAtUtc = GrpcMappingHelpers.ToTimestamp(b.BorrowedAtUtc),
            ReturnedAtUtc = GrpcMappingHelpers.ToTimestamp(b.ReturnedAtUtc),
            DurationDays = b.DurationDays,
            PagesPerDay = b.PagesPerDay
        }));

        return reply;
    }

    public override async Task<GetAlsoBorrowedBooksReply> GetAlsoBorrowedBooks(
        GetAlsoBorrowedBooksRequest request,
        ServerCallContext context)
    {
        var bookId = GrpcMappingHelpers.ParseRequiredGuid(request.BookId, nameof(request.BookId));

        var result = await mediator.Send(
            new GetAlsoBorrowedBooksQuery(bookId, request.Limit, request.Offset),
            context.CancellationToken);

        var paged = result.ThrowOnFailure();

        var reply = new GetAlsoBorrowedBooksReply { TotalCount = paged.TotalCount, Limit = paged.Limit, Offset = paged.Offset };
        reply.Items.AddRange(paged.Items.Select(x => new AlsoBorrowedBookReply
        {
            BookId = x.BookId.ToString(),
            Title = x.Title,
            Author = x.Author,
            Isbn = x.Isbn,
            CoBorrowerCount = x.CoBorrowerCount,
            TotalBorrowsByCoBorrowers = x.TotalBorrowsByCoBorrowers
        }));

        return reply;
    }
}