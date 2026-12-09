using System.ComponentModel.DataAnnotations;

namespace Rebtel.Assignment.MainTask.WebApi.Models;

public sealed record CreateBookRequestDto(
    [param: Required, MaxLength(200)] string Title,
    [param: Required, MaxLength(150)] string Author,
    [param: Required, MaxLength(20)] string Isbn,
    [param: Range(1, 50000)] int PageCount,
    [param: Range(1, 10000)] int TotalCopies,
    [param: Range(1, 3000)] int PublishedYear);

public sealed record BookResponseDto(
    Guid Id,
    string Title,
    string Author,
    string Isbn,
    int PageCount,
    int TotalCopies,
    int AvailableCopies,
    int PublishedYear,
    DateTime CreatedAtUtc);

public sealed record CreateUserRequestDto(
    [param: Required, MaxLength(150)] string FullName,
    [param: Required, EmailAddress, MaxLength(200)] string Email);

public sealed record UserResponseDto(
    Guid Id,
    string FullName,
    string Email,
    DateTime CreatedAtUtc);

public sealed record BorrowBookRequestDto(
    [param: Required] Guid BookId,
    [param: Required] Guid UserId,
    [param: Range(1, 365)] int LoanDurationDays = 14);

public sealed record LoanResponseDto(
    Guid Id,
    Guid BookId,
    string BookTitle,
    Guid UserId,
    string UserFullName,
    DateTime BorrowedAtUtc,
    DateTime DueDateUtc,
    DateTime? ReturnedAtUtc,
    string Status);

public sealed record MostBorrowedBookResponseDto(
    Guid BookId,
    string Title,
    string Author,
    string Isbn,
    int PageCount,
    int TotalCopies,
    int AvailableCopies,
    int TotalBorrows,
    int ActiveBorrows);

public sealed record TopBorrowerResponseDto(
    Guid UserId,
    string FullName,
    string Email,
    int BorrowCount,
    int DistinctBooksCount);

public sealed record BookReadingPaceItemResponseDto(
    Guid LoanId,
    Guid BookId,
    string BookTitle,
    int PageCount,
    DateTime BorrowedAtUtc,
    DateTime ReturnedAtUtc,
    double DurationDays,
    double PagesPerDay);

public sealed record UserReadingPaceResponseDto(
    Guid UserId,
    string FullName,
    int CompletedLoansCount,
    int TotalPagesRead,
    double TotalReadingDays,
    double AveragePagesPerDay,
    IReadOnlyList<BookReadingPaceItemResponseDto> Books);

public sealed record AlsoBorrowedBookResponseDto(
    Guid BookId,
    string Title,
    string Author,
    string Isbn,
    int CoBorrowerCount,
    int TotalBorrowsByCoBorrowers);

/// <summary>A page of results. Limit and Offset are the values the service actually applied.</summary>
public sealed record PagedResponseDto<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Limit,
    int Offset);
