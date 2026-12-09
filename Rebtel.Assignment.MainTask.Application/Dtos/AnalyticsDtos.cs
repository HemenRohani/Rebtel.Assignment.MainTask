namespace Rebtel.Assignment.MainTask.Application.Dtos;

public sealed record MostBorrowedBookDto(
    Guid BookId,
    string Title,
    string Author,
    string Isbn,
    int PageCount,
    int TotalCopies,
    int AvailableCopies,
    int TotalBorrows,
    int ActiveBorrows);

public sealed record TopBorrowerDto(
    Guid UserId,
    string FullName,
    string Email,
    int BorrowCount,
    int DistinctBooksCount);

public sealed record BookReadingPaceItemDto(
    Guid LoanId,
    Guid BookId,
    string BookTitle,
    int PageCount,
    DateTime BorrowedAtUtc,
    DateTime ReturnedAtUtc,
    double DurationDays,
    double PagesPerDay);

public sealed record UserReadingPaceDto(
    Guid UserId,
    string FullName,
    int CompletedLoansCount,
    int TotalPagesRead,
    double TotalReadingDays,
    double AveragePagesPerDay,
    IReadOnlyList<BookReadingPaceItemDto> Books);

public sealed record AlsoBorrowedBookDto(
    Guid BookId,
    string Title,
    string Author,
    string Isbn,
    int CoBorrowerCount,
    int TotalBorrowsByCoBorrowers);
