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
public sealed class LoansController(LoanGrpc.LoanGrpcClient loanClient) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponseDto<LoanResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponseDto<LoanResponseDto>>> GetAll(
        [FromQuery] Guid? userId,
        [FromQuery] Guid? bookId,
        [FromQuery] bool? activeOnly,
        [FromQuery] int limit = 20,
        [FromQuery] int offset = 0,
        CancellationToken cancellationToken = default)
    {
        var grpcRequest = new GetLoansRequest { Limit = limit, Offset = offset };
        if (userId.HasValue)
        {
            grpcRequest.UserId = userId.Value.ToString();
        }

        if (bookId.HasValue)
        {
            grpcRequest.BookId = bookId.Value.ToString();
        }

        if (activeOnly.HasValue)
        {
            grpcRequest.ActiveOnly = activeOnly.Value;
        }

        var reply = await loanClient.GetLoansAsync(grpcRequest, cancellationToken: cancellationToken);
        var items = reply.Loans.Select(ApiGrpcMapper.ToResponse).ToList();
        return Ok(new PagedResponseDto<LoanResponseDto>(items, reply.TotalCount, limit, offset));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(LoanResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LoanResponseDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var reply = await loanClient.GetLoanByIdAsync(
            new GetLoanByIdRequest { LoanId = id.ToString() },
            cancellationToken: cancellationToken);

        return Ok(ApiGrpcMapper.ToResponse(reply));
    }

    [HttpPost]
    [ProducesResponseType(typeof(LoanResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LoanResponseDto>> Borrow(
        [FromBody] BorrowBookRequestDto request,
        CancellationToken cancellationToken)
    {
        var grpcRequest = new BorrowBookRequest
        {
            BookId = request.BookId.ToString(),
            UserId = request.UserId.ToString(),
            LoanDurationDays = request.LoanDurationDays
        };

        var reply = await loanClient.BorrowBookAsync(grpcRequest, cancellationToken: cancellationToken);
        var dto = ApiGrpcMapper.ToResponse(reply);
        return CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto);
    }

    [HttpPost("{id:guid}/return")]
    [ProducesResponseType(typeof(LoanResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LoanResponseDto>> Return(
        Guid id,
        [FromBody] ReturnBookRequestDto? request,
        CancellationToken cancellationToken)
    {
        var grpcRequest = new ReturnBookRequest { LoanId = id.ToString() };

        var reply = await loanClient.ReturnBookAsync(grpcRequest, cancellationToken: cancellationToken);
        return Ok(ApiGrpcMapper.ToResponse(reply));
    }
}