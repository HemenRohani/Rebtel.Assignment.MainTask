namespace Rebtel.Assignment.MainTask.Application.Dtos;

public sealed record BookDto(
    Guid Id,
    string Title,
    string Author,
    string Isbn,
    int PageCount,
    int TotalCopies,
    int AvailableCopies,
    int PublishedYear,
    DateTime CreatedAtUtc);
