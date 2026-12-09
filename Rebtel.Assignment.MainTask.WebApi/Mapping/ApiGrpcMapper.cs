using Google.Protobuf.WellKnownTypes;
using Rebtel.Assignment.MainTask.Contracts;
using Rebtel.Assignment.MainTask.WebApi.Models;

namespace Rebtel.Assignment.MainTask.WebApi.Mapping;

internal static class ApiGrpcMapper
{
    public static BookResponseDto ToResponse(BookReply reply) => new(
        Guid.Parse(reply.Id),
        reply.Title,
        reply.Author,
        reply.Isbn,
        reply.PageCount,
        reply.TotalCopies,
        reply.AvailableCopies,
        reply.PublishedYear,
        reply.CreatedAtUtc.ToDateTime());

    public static UserResponseDto ToResponse(UserReply reply) => new(
        Guid.Parse(reply.Id),
        reply.FullName,
        reply.Email,
        reply.CreatedAtUtc.ToDateTime());

    public static LoanResponseDto ToResponse(LoanReply reply) => new(
        Guid.Parse(reply.Id),
        Guid.Parse(reply.BookId),
        reply.BookTitle,
        Guid.Parse(reply.UserId),
        reply.UserFullName,
        reply.BorrowedAtUtc.ToDateTime(),
        reply.DueDateUtc.ToDateTime(),
        reply.ReturnedAtUtc is not null ? reply.ReturnedAtUtc.ToDateTime() : null,
        reply.Status);

    public static Timestamp ToTimestamp(DateTime value)
    {
        var utc = value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };

        return Timestamp.FromDateTime(utc);
    }
}
