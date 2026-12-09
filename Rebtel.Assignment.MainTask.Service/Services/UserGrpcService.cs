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
        var limit = request.Limit > 0 ? request.Limit : 20;
        var offset = request.Offset >= 0 ? request.Offset : 0;

        var result = await mediator.Send(new GetUsersQuery(limit, offset), context.CancellationToken);
        var paged = result.ThrowOnFailure();

        var reply = new GetUsersReply { TotalCount = paged.TotalCount };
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