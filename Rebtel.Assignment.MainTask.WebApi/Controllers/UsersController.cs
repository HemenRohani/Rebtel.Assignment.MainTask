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
public sealed class UsersController(UserGrpc.UserGrpcClient userClient) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponseDto<UserResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponseDto<UserResponseDto>>> GetAll(
        [FromQuery] int limit = 20,
        [FromQuery] int offset = 0,
        CancellationToken cancellationToken = default)
    {
        var reply = await userClient.GetUsersAsync(
            new GetUsersRequest { Limit = limit, Offset = offset },
            cancellationToken: cancellationToken);

        var items = reply.Users.Select(ApiGrpcMapper.ToResponse).ToList();
        return Ok(new PagedResponseDto<UserResponseDto>(items, reply.TotalCount, reply.Limit, reply.Offset));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(UserResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserResponseDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var reply = await userClient.GetUserByIdAsync(
            new GetUserByIdRequest { UserId = id.ToString() },
            cancellationToken: cancellationToken);

        return Ok(ApiGrpcMapper.ToResponse(reply));
    }

    [HttpPost]
    [ProducesResponseType(typeof(UserResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserResponseDto>> Create(
        [FromBody] CreateUserRequestDto request,
        CancellationToken cancellationToken)
    {
        var reply = await userClient.CreateUserAsync(
            new CreateUserRequest
            {
                FullName = request.FullName,
                Email = request.Email
            },
            cancellationToken: cancellationToken);

        var dto = ApiGrpcMapper.ToResponse(reply);
        return CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto);
    }
}