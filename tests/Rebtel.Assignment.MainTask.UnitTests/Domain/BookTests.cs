using FluentAssertions;
using Rebtel.Assignment.MainTask.Domain.Entities;
using Rebtel.Assignment.MainTask.Domain.Exceptions;
using Rebtel.Assignment.MainTask.Domain.ValueObjects;

namespace Rebtel.Assignment.MainTask.UnitTests.Domain;

public sealed class BookTests
{
    private static readonly Isbn ValidIsbn = new("978-0132350884");

    [Fact]
    public void Constructor_ShouldInitializeAvailableCopiesToTotalCopies_WhenValid()
    {
        var book = new Book("Clean Code", "Robert C. Martin", new Isbn("978-0132350884"), 464, 3, 2008);

        book.Title.Should().Be("Clean Code");
        book.Author.Should().Be("Robert C. Martin");
        book.Isbn.Value.Should().Be("9780132350884");
        book.PageCount.Should().Be(464);
        book.TotalCopies.Should().Be(3);
        book.AvailableCopies.Should().Be(3);
        book.PublishedYear.Should().Be(2008);
    }

    [Theory]
    [InlineData("", "Author")]
    [InlineData("Title", "")]
    public void Constructor_ShouldThrowDomainValidationException_WhenTitleOrAuthorIsEmpty(
        string title, string author)
    {
        var act = () => new Book(title, author, ValidIsbn, 100, 1, 2020);

        act.Should().Throw<DomainValidationException>();
    }

    [Fact]
    public void Constructor_ShouldThrowDomainValidationException_WhenPageCountIsZero()
    {
        var act = () => new Book("Title", "Author", ValidIsbn, 0, 1, 2020);
        act.Should().Throw<DomainValidationException>();
    }

    [Fact]
    public void Constructor_ShouldThrowDomainValidationException_WhenTotalCopiesIsZero()
    {
        var act = () => new Book("Title", "Author", ValidIsbn, 100, 0, 2020);
        act.Should().Throw<DomainValidationException>();
    }

    [Fact]
    public void Constructor_ShouldThrowDomainValidationException_WhenPublishedYearIsInvalid()
    {
        var act = () => new Book("Title", "Author", ValidIsbn, 100, 1, 0);
        act.Should().Throw<DomainValidationException>();
    }

    [Fact]
    public void BorrowCopy_ShouldDecrementAvailableCopies_AndThrowWhenExhausted()
    {
        var book = new Book("Test Book", "Author", new Isbn("978-0132350884"), 200, 1, 2022);

        book.BorrowCopy();
        book.AvailableCopies.Should().Be(0);

        var act = () => book.BorrowCopy();
        act.Should().Throw<ConflictException>();
    }

    [Fact]
    public void ReturnCopy_ShouldIncrementAvailableCopies_AndThrowWhenAlreadyFull()
    {
        var book = new Book("Test Book", "Author", new Isbn("978-0132350884"), 200, 1, 2022);
        book.BorrowCopy();

        book.ReturnCopy();
        book.AvailableCopies.Should().Be(1);

        var act = () => book.ReturnCopy();
        act.Should().Throw<ConflictException>();
    }
}
