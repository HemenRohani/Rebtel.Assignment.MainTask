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
public sealed class BooksController(BookGrpc.BookGrpcClient bookClient) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponseDto<BookResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponseDto<BookResponseDto>>> GetAll(
        [FromQuery] int limit = 20,
        [FromQuery] int offset = 0,
        CancellationToken cancellationToken = default)
    {
        var reply = await bookClient.GetBooksAsync(
            new GetBooksRequest { Limit = limit, Offset = offset },
            cancellationToken: cancellationToken);

        var items = reply.Books.Select(ApiGrpcMapper.ToResponse).ToList();
        return Ok(new PagedResponseDto<BookResponseDto>(items, reply.TotalCount, reply.Limit, reply.Offset));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(BookResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookResponseDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var reply = await bookClient.GetBookByIdAsync(
            new GetBookByIdRequest { BookId = id.ToString() },
            cancellationToken: cancellationToken);

        return Ok(ApiGrpcMapper.ToResponse(reply));
    }

    [HttpPost]
    [ProducesResponseType(typeof(BookResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BookResponseDto>> Create(
        [FromBody] CreateBookRequestDto request,
        CancellationToken cancellationToken)
    {
        var reply = await bookClient.CreateBookAsync(
            new CreateBookRequest
            {
                Title = request.Title,
                Author = request.Author,
                Isbn = request.Isbn,
                PageCount = request.PageCount,
                TotalCopies = request.TotalCopies,
                PublishedYear = request.PublishedYear
            },
            cancellationToken: cancellationToken);

        var dto = ApiGrpcMapper.ToResponse(reply);
        return CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto);
    }
}