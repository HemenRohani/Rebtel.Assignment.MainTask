using MediatR;
using Rebtel.Assignment.MainTask.Application.Common;
using Rebtel.Assignment.MainTask.Application.Dtos;
using Rebtel.Assignment.MainTask.Application.Services;
using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Repositories;

namespace Rebtel.Assignment.MainTask.Application.Queries;

public sealed record GetUserReadingPaceQuery(Guid UserId, Guid? BookId = null) : IRequest<Result<UserReadingPaceDto>>;

public sealed class GetUserReadingPaceQueryHandler(
    IUserRepository userRepository,
    IBookRepository bookRepository,
    ILoanRepository loanRepository,
    IReadingPaceCalculator readingPaceCalculator)
    : IRequestHandler<GetUserReadingPaceQuery, Result<UserReadingPaceDto>>
{
    public async Task<Result<UserReadingPaceDto>> Handle(
        GetUserReadingPaceQuery request,
        CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdReadOnlyAsync(request.UserId, cancellationToken);
        if (user is null)
            return Errors.NotFound($"User '{request.UserId}' was not found.");

        if (request.BookId.HasValue &&
            !await bookRepository.ExistsAsync(request.BookId.Value, cancellationToken))
        {
            return Errors.NotFound($"Book '{request.BookId.Value}' was not found.");
        }

        var returnedLoans = await loanRepository.GetReturnedLoansForUserAsync(
            request.UserId,
            request.BookId,
            cancellationToken);

        return readingPaceCalculator.Calculate(user, returnedLoans);
    }
}