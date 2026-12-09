using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Exceptions;
using Rebtel.Assignment.MainTask.Domain.ValueObjects;

namespace Rebtel.Assignment.MainTask.Domain.Entities;

public class Book : BaseEntity
{
    public string Title { get; private set; } = string.Empty;
    public string Author { get; private set; } = string.Empty;
    public Isbn Isbn { get; private set; } = null!;
    public int PageCount { get; private set; }
    public int TotalCopies { get; private set; }
    public int AvailableCopies { get; private set; }
    public int PublishedYear { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public ICollection<Loan> Loans { get; private set; } = new List<Loan>();

    private Book() { }

    public Book(
        string title,
        string author,
        Isbn isbn,
        int pageCount,
        int totalCopies,
        int publishedYear,
        Guid? id = null,
        DateTime? createdAtUtc = null,
        int? availableCopies = null)
        : base(id ?? Guid.NewGuid(), createdAtUtc ?? DateTime.UtcNow)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainValidationException("Book title is required.");
        if (string.IsNullOrWhiteSpace(author))
            throw new DomainValidationException("Book author is required.");
        if (pageCount <= 0)
            throw new DomainValidationException("Book page count must be greater than zero.");
        if (totalCopies <= 0)
            throw new DomainValidationException("Total copies must be at least 1.");
        if (publishedYear < 1 || publishedYear > DateTime.UtcNow.Year + 1)
            throw new DomainValidationException("Published year is invalid.");

        var initialAvailable = availableCopies ?? totalCopies;
        if (initialAvailable < 0 || initialAvailable > totalCopies)
            throw new DomainValidationException("Available copies must be between 0 and total copies.");

        Title = title.Trim();
        Author = author.Trim();
        Isbn = isbn;
        PageCount = pageCount;
        TotalCopies = totalCopies;
        AvailableCopies = initialAvailable;
        PublishedYear = publishedYear;
    }

    public void BorrowCopy()
    {
        if (AvailableCopies <= 0)
        {
            throw new ConflictException($"No copies of '{Title}' are currently available for borrowing.");
        }

        AvailableCopies--;
    }

    public void ReturnCopy()
    {
        if (AvailableCopies >= TotalCopies)
        {
            throw new ConflictException($"All copies of '{Title}' are already marked as returned.");
        }

        AvailableCopies++;
    }
}
