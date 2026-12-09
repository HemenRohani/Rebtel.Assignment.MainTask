using FluentAssertions;
using NSubstitute;
using Rebtel.Assignment.MainTask.Application.Commands;
using Rebtel.Assignment.MainTask.Application.Queries;
using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Entities;
using Rebtel.Assignment.MainTask.Domain.Interfaces;
using Rebtel.Assignment.MainTask.Domain.Repositories;
using Rebtel.Assignment.MainTask.Domain.ValueObjects;

namespace Rebtel.Assignment.MainTask.UnitTests.Application;

public sealed class CommandAndQueryHandlerTests
{
    private readonly IBookRepository _bookRepository = Substitute.For<IBookRepository>();
    private readonly IUserRepository _userRepository = Substitute.For<IUserRepository>();
    private readonly ILoanRepository _loanRepository = Substitute.For<ILoanRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    [Fact]
    public async Task CreateBookHandler_ShouldReturnConflict_WhenIsbnAlreadyExists()
    {
        var existingBook = new Book("Existing", "Author", new Isbn("978-0135957059"), 100, 1, 2020);
        _bookRepository.GetByIsbnAsync("9780135957059", Arg.Any<CancellationToken>())
            .Returns(existingBook);

        var handler = new CreateBookCommandHandler(_bookRepository, _unitOfWork);

        var result = await handler.Handle(
            new CreateBookCommand("New", "Author", "978-0135957059", 200, 2, 2024),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Conflict);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task BorrowBookHandler_ShouldBorrowBookAndSave_WhenValid()
    {
        var book = new Book("DDD", "Eric Evans", new Isbn("9780321125217"), 560, 2, 2003);
        var user = new User("Alice", new Email("alice@library.local"));

        _bookRepository.GetByIdAsync(book.Id, Arg.Any<CancellationToken>()).Returns(book);
        _userRepository.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);
        _loanRepository.HasActiveLoanAsync(user.Id, book.Id, Arg.Any<CancellationToken>()).Returns(false);

        var handler = new BorrowBookCommandHandler(_bookRepository, _userRepository, _loanRepository, _unitOfWork, TimeProvider.System);

        var result = await handler.Handle(new BorrowBookCommand(book.Id, user.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.BookId.Should().Be(book.Id);
        result.Value.UserId.Should().Be(user.Id);
        book.AvailableCopies.Should().Be(1);
        await _loanRepository.Received(1).AddAsync(Arg.Any<Loan>(), Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task BorrowBookHandler_ShouldReturnConflict_WhenUserAlreadyHasActiveLoanForBook()
    {
        var book = new Book("DDD", "Eric Evans", new Isbn("9780321125217"), 560, 2, 2003);
        var user = new User("Alice", new Email("alice@library.local"));

        _bookRepository.GetByIdAsync(book.Id, Arg.Any<CancellationToken>()).Returns(book);
        _userRepository.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);
        _loanRepository.HasActiveLoanAsync(user.Id, book.Id, Arg.Any<CancellationToken>()).Returns(true);

        var handler = new BorrowBookCommandHandler(_bookRepository, _userRepository, _loanRepository, _unitOfWork, TimeProvider.System);

        var result = await handler.Handle(new BorrowBookCommand(book.Id, user.Id), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Conflict);
    }

    [Fact]
    public async Task GetTopBorrowersHandler_ShouldReturnValidationError_WhenFromExceedsTo()
    {
        var handler = new GetTopBorrowersQueryHandler(_userRepository);
        var now = DateTime.UtcNow;

        var result = await handler.Handle(
            new GetTopBorrowersQuery(now, now.AddDays(-1), 10),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public async Task GetAlsoBorrowedBooksHandler_ShouldReturnNotFound_WhenBookDoesNotExist()
    {
        var bookId = Guid.NewGuid();
        _bookRepository.ExistsAsync(bookId, Arg.Any<CancellationToken>()).Returns(false);

        var handler = new GetAlsoBorrowedBooksQueryHandler(_bookRepository);

        var result = await handler.Handle(new GetAlsoBorrowedBooksQuery(bookId, 10), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.NotFound);
    }
}