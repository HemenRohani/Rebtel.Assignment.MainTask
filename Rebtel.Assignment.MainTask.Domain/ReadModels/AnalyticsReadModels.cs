namespace Rebtel.Assignment.MainTask.Domain.ReadModels;

public sealed record MostBorrowedBookReadModel(
    Guid BookId,
    string Title,
    string Author,
    string Isbn,
    int PageCount,
    int TotalCopies,
    int AvailableCopies,
    int TotalBorrows,
    int ActiveBorrows);

public sealed record TopBorrowerReadModel(
    Guid UserId,
    string FullName,
    string Email,
    int BorrowCount,
    int DistinctBooksCount);

public sealed record AlsoBorrowedBookReadModel(
    Guid BookId,
    string Title,
    string Author,
    string Isbn,
    int CoBorrowerCount,
    int TotalBorrowsByCoBorrowers);
