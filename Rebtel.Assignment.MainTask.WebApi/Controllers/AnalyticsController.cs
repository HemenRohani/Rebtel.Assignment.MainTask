using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Rebtel.Assignment.MainTask.Contracts;
using Rebtel.Assignment.MainTask.WebApi.Mapping;
using Rebtel.Assignment.MainTask.WebApi.Models;

namespace Rebtel.Assignment.MainTask.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
[EnableRateLimiting("fixed")]
public sealed class AnalyticsController(AnalyticsGrpc.AnalyticsGrpcClient analyticsClient) : ControllerBase
{
    [HttpGet("books/most-borrowed")]
    [ProducesResponseType(typeof(PagedResponseDto<MostBorrowedBookResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponseDto<MostBorrowedBookResponseDto>>> GetMostBorrowedBooks(
        [FromQuery] int limit = 10,
        [FromQuery] int offset = 0,
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null,
        CancellationToken cancellationToken = default)
    {
        var grpcRequest = new GetMostBorrowedBooksRequest { Limit = limit, Offset = offset };
        if (from.HasValue)
        {
            grpcRequest.FromUtc = ApiGrpcMapper.ToTimestamp(from.Value);
        }

        if (to.HasValue)
        {
            grpcRequest.ToUtc = ApiGrpcMapper.ToTimestamp(to.Value);
        }

        var reply = await analyticsClient.GetMostBorrowedBooksAsync(grpcRequest, cancellationToken: cancellationToken);

        var items = reply.Items
            .Select(x => new MostBorrowedBookResponseDto(
                Guid.Parse(x.BookId),
                x.Title,
                x.Author,
                x.Isbn,
                x.PageCount,
                x.TotalCopies,
                x.AvailableCopies,
                x.TotalBorrows,
                x.ActiveBorrows))
            .ToList();

        return Ok(new PagedResponseDto<MostBorrowedBookResponseDto>(items, reply.TotalCount, reply.Limit, reply.Offset));
    }

    [HttpGet("users/top-borrowers")]
    [ProducesResponseType(typeof(PagedResponseDto<TopBorrowerResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponseDto<TopBorrowerResponseDto>>> GetTopBorrowers(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int limit = 10,
        [FromQuery] int offset = 0,
        CancellationToken cancellationToken = default)
    {
        if (!from.HasValue || !to.HasValue)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Validation Error",
                detail: "Both 'from' and 'to' query parameters are required to define the time frame.");
        }

        var reply = await analyticsClient.GetTopBorrowersAsync(
            new GetTopBorrowersRequest
            {
                FromUtc = ApiGrpcMapper.ToTimestamp(from.Value),
                ToUtc = ApiGrpcMapper.ToTimestamp(to.Value),
                Limit = limit,
                Offset = offset
            },
            cancellationToken: cancellationToken);

        var items = reply.Items
            .Select(x => new TopBorrowerResponseDto(
                Guid.Parse(x.UserId),
                x.FullName,
                x.Email,
                x.BorrowCount,
                x.DistinctBooksCount))
            .ToList();

        return Ok(new PagedResponseDto<TopBorrowerResponseDto>(items, reply.TotalCount, reply.Limit, reply.Offset));
    }

    [HttpGet("users/{userId:guid}/reading-pace")]
    [ProducesResponseType(typeof(UserReadingPaceResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserReadingPaceResponseDto>> GetUserReadingPace(
        Guid userId,
        [FromQuery] Guid? bookId = null,
        CancellationToken cancellationToken = default)
    {
        var grpcRequest = new GetUserReadingPaceRequest { UserId = userId.ToString() };
        if (bookId.HasValue)
        {
            grpcRequest.BookId = bookId.Value.ToString();
        }

        var reply = await analyticsClient.GetUserReadingPaceAsync(grpcRequest, cancellationToken: cancellationToken);

        var dto = new UserReadingPaceResponseDto(
            Guid.Parse(reply.UserId),
            reply.FullName,
            reply.CompletedLoansCount,
            reply.TotalPagesRead,
            reply.TotalReadingDays,
            reply.AveragePagesPerDay,
            reply.Books.Select(b => new BookReadingPaceItemResponseDto(
                Guid.Parse(b.LoanId),
                Guid.Parse(b.BookId),
                b.BookTitle,
                b.PageCount,
                b.BorrowedAtUtc.ToDateTime(),
                b.ReturnedAtUtc.ToDateTime(),
                b.DurationDays,
                b.PagesPerDay)).ToList());

        return Ok(dto);
    }

    [HttpGet("books/{bookId:guid}/also-borrowed")]
    [ProducesResponseType(typeof(PagedResponseDto<AlsoBorrowedBookResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResponseDto<AlsoBorrowedBookResponseDto>>> GetAlsoBorrowedBooks(
        Guid bookId,
        [FromQuery] int limit = 10,
        [FromQuery] int offset = 0,
        CancellationToken cancellationToken = default)
    {
        var reply = await analyticsClient.GetAlsoBorrowedBooksAsync(
            new GetAlsoBorrowedBooksRequest
            {
                BookId = bookId.ToString(),
                Limit = limit,
                Offset = offset
            },
            cancellationToken: cancellationToken);

        var items = reply.Items
            .Select(x => new AlsoBorrowedBookResponseDto(
                Guid.Parse(x.BookId),
                x.Title,
                x.Author,
                x.Isbn,
                x.CoBorrowerCount,
                x.TotalBorrowsByCoBorrowers))
            .ToList();

        return Ok(new PagedResponseDto<AlsoBorrowedBookResponseDto>(items, reply.TotalCount, reply.Limit, reply.Offset));
    }
}