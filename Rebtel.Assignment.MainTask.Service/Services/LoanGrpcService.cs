using Grpc.Core;
using MediatR;
using Rebtel.Assignment.MainTask.Application.Commands;
using Rebtel.Assignment.MainTask.Application.Dtos;
using Rebtel.Assignment.MainTask.Application.Queries;
using Rebtel.Assignment.MainTask.Contracts;

namespace Rebtel.Assignment.MainTask.Service.Services;

public sealed class LoanGrpcService(IMediator mediator) : LoanGrpc.LoanGrpcBase
{
    public override async Task<GetLoansReply> GetLoans(GetLoansRequest request, ServerCallContext context)
    {
        var userId = GrpcMappingHelpers.ParseOptionalGuid(request.UserId, request.HasUserId, nameof(request.UserId));
        var bookId = GrpcMappingHelpers.ParseOptionalGuid(request.BookId, request.HasBookId, nameof(request.BookId));
        bool? activeOnly = request.HasActiveOnly ? request.ActiveOnly : null;

        var result = await mediator.Send(
            new GetLoansQuery(userId, bookId, activeOnly, request.Limit, request.Offset),
            context.CancellationToken);

        var paged = result.ThrowOnFailure();

        var reply = new GetLoansReply { TotalCount = paged.TotalCount, Limit = paged.Limit, Offset = paged.Offset };
        reply.Loans.AddRange(paged.Items.Select(MapToReply));
        return reply;
    }

    public override async Task<LoanReply> GetLoanById(GetLoanByIdRequest request, ServerCallContext context)
    {
        var loanId = GrpcMappingHelpers.ParseRequiredGuid(request.LoanId, nameof(request.LoanId));
        var result = await mediator.Send(new GetLoanByIdQuery(loanId), context.CancellationToken);
        return MapToReply(result.ThrowOnFailure());
    }

    public override async Task<LoanReply> BorrowBook(BorrowBookRequest request, ServerCallContext context)
    {
        var bookId = GrpcMappingHelpers.ParseRequiredGuid(request.BookId, nameof(request.BookId));
        var userId = GrpcMappingHelpers.ParseRequiredGuid(request.UserId, nameof(request.UserId));
        var loanDays = request.LoanDurationDays > 0 ? request.LoanDurationDays : 14;

        var result = await mediator.Send(
            new BorrowBookCommand(bookId, userId, loanDays),
            context.CancellationToken);

        return MapToReply(result.ThrowOnFailure());
    }

    public override async Task<LoanReply> ReturnBook(ReturnBookRequest request, ServerCallContext context)
    {
        var loanId = GrpcMappingHelpers.ParseRequiredGuid(request.LoanId, nameof(request.LoanId));

        var result = await mediator.Send(
            new ReturnBookCommand(loanId),
            context.CancellationToken);

        return MapToReply(result.ThrowOnFailure());
    }

    private static LoanReply MapToReply(LoanDto dto)
    {
        var reply = new LoanReply
        {
            Id = dto.Id.ToString(),
            BookId = dto.BookId.ToString(),
            BookTitle = dto.BookTitle,
            UserId = dto.UserId.ToString(),
            UserFullName = dto.UserFullName,
            BorrowedAtUtc = GrpcMappingHelpers.ToTimestamp(dto.BorrowedAtUtc),
            DueDateUtc = GrpcMappingHelpers.ToTimestamp(dto.DueDateUtc),
            Status = dto.Status.ToString()
        };

        if (dto.ReturnedAtUtc.HasValue)
        {
            reply.ReturnedAtUtc = GrpcMappingHelpers.ToTimestamp(dto.ReturnedAtUtc.Value);
        }

        return reply;
    }
}