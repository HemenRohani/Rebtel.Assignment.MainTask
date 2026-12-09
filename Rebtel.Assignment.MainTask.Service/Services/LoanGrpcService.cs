using Grpc.Core;
using MediatR;
using Rebtel.Assignment.MainTask.Application.Commands;
using Rebtel.Assignment.MainTask.Application.Dtos;
using Rebtel.Assignment.MainTask.Application.Queries;
using Rebtel.Assignment.MainTask.Contracts;
using Rebtel.Assignment.MainTask.Domain.Exceptions;

namespace Rebtel.Assignment.MainTask.Service.Services;

public sealed class LoanGrpcService(IMediator mediator) : LoanGrpc.LoanGrpcBase
{
    private static void ValidatePagination(int limit, int offset, int maxLimit)
    {
        if (limit < 0 || limit > maxLimit)
            throw new DomainValidationException($"Limit must be between 0 and {maxLimit}.");
        if (offset < 0)
            throw new DomainValidationException("Offset must be zero or greater.");
    }

    public override async Task<GetLoansReply> GetLoans(GetLoansRequest request, ServerCallContext context)
    {
        var userId = GrpcMappingHelpers.ParseOptionalGuid(request.UserId, request.HasUserId, nameof(request.UserId));
        var bookId = GrpcMappingHelpers.ParseOptionalGuid(request.BookId, request.HasBookId, nameof(request.BookId));
        bool? activeOnly = request.HasActiveOnly ? request.ActiveOnly : null;
        ValidatePagination(request.Limit, request.Offset, 100);
        var limit = request.Limit > 0 ? request.Limit : 20;
        var offset = request.Offset >= 0 ? request.Offset : 0;

        var result = await mediator.Send(
            new GetLoansQuery(userId, bookId, activeOnly, limit, offset),
            context.CancellationToken);

        var paged = result.ThrowOnFailure();

        var reply = new GetLoansReply { TotalCount = paged.TotalCount };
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