using Grpc.Core;
using MediatR;
using Rebtel.Assignment.MainTask.Application.Commands;
using Rebtel.Assignment.MainTask.Application.Dtos;
using Rebtel.Assignment.MainTask.Application.Queries;
using Rebtel.Assignment.MainTask.Contracts;

namespace Rebtel.Assignment.MainTask.Service.Services;

public sealed class UserGrpcService(IMediator mediator) : UserGrpc.UserGrpcBase
{
    public override async Task<GetUsersReply> GetUsers(GetUsersRequest request, ServerCallContext context)
    {
        var result = await mediator.Send(
            new GetUsersQuery(request.Limit, request.Offset),
            context.CancellationToken);
        var paged = result.ThrowOnFailure();

        var reply = new GetUsersReply { TotalCount = paged.TotalCount, Limit = paged.Limit, Offset = paged.Offset };
        reply.Users.AddRange(paged.Items.Select(MapToReply));
        return reply;
    }

    public override async Task<UserReply> GetUserById(GetUserByIdRequest request, ServerCallContext context)
    {
        var userId = GrpcMappingHelpers.ParseRequiredGuid(request.UserId, nameof(request.UserId));
        var result = await mediator.Send(new GetUserByIdQuery(userId), context.CancellationToken);
        return MapToReply(result.ThrowOnFailure());
    }

    public override async Task<UserReply> CreateUser(CreateUserRequest request, ServerCallContext context)
    {
        var result = await mediator.Send(
            new CreateUserCommand(request.FullName, request.Email),
            context.CancellationToken);

        return MapToReply(result.ThrowOnFailure());
    }

    private static UserReply MapToReply(UserDto dto) => new()
    {
        Id = dto.Id.ToString(),
        FullName = dto.FullName,
        Email = dto.Email,
        CreatedAtUtc = GrpcMappingHelpers.ToTimestamp(dto.CreatedAtUtc)
    };
}