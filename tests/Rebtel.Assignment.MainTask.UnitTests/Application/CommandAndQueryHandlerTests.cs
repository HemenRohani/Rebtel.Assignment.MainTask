using FluentAssertions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Rebtel.Assignment.MainTask.Application.Commands;
using Rebtel.Assignment.MainTask.Application.Queries;
using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Entities;
using Rebtel.Assignment.MainTask.Domain.Exceptions;
using Rebtel.Assignment.MainTask.Domain.Interfaces;
using Rebtel.Assignment.MainTask.Domain.ReadModels;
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

        var handler = new CreateBookCommandHandler(_bookRepository, _unitOfWork, TimeProvider.System);

        var result = await handler.Handle(
            new CreateBookCommand("New", "Author", "978-0135957059", 200, 2, 2024),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Conflict);
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateBookHandler_ShouldReturnConflict_WhenUniqueIndexRejectsConcurrentInsert()
    {
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(new ConflictException("A record with the same unique key already exists."));

        var handler = new CreateBookCommandHandler(_bookRepository, _unitOfWork, TimeProvider.System);

        var result = await handler.Handle(
            new CreateBookCommand("New", "Author", "978-0135957059", 200, 2, 2024),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Conflict);
    }

    [Fact]
    public async Task BorrowBookHandler_ShouldBorrowBookAndSave_WhenValid()
    {
        var (book, user) = ArrangeBookAndUser(totalCopies: 2);

        var handler = CreateBorrowHandler();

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
        var (book, user) = ArrangeBookAndUser(totalCopies: 2);
        _loanRepository.HasActiveLoanAsync(user.Id, book.Id, Arg.Any<CancellationToken>()).Returns(true);

        var result = await CreateBorrowHandler().Handle(new BorrowBookCommand(book.Id, user.Id), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Conflict);
    }

    [Fact]
    public async Task BorrowBookHandler_ShouldRetry_WhenConcurrencyConflictOccurs()
    {
        var (book, user) = ArrangeBookAndUser(totalCopies: 5);
        var calls = 0;
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(_ =>
            ++calls == 1
                ? throw new ConcurrencyConflictException("modified by another request")
                : Task.FromResult(1));

        var result = await CreateBorrowHandler().Handle(new BorrowBookCommand(book.Id, user.Id), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        calls.Should().Be(2);
        _unitOfWork.Received(1).DiscardChanges();
    }

    [Fact]
    public async Task BorrowBookHandler_ShouldReturnConflict_WhenConcurrencyConflictPersistsAfterAllRetries()
    {
        var (book, user) = ArrangeBookAndUser(totalCopies: 5);
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(new ConcurrencyConflictException("modified by another request"));

        var result = await CreateBorrowHandler().Handle(new BorrowBookCommand(book.Id, user.Id), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Conflict);
        await _unitOfWork.Received(BorrowBookCommandHandler.MaxAttempts).SaveChangesAsync(Arg.Any<CancellationToken>());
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

    [Fact]
    public async Task GetLoansHandler_ShouldApplyDefaultLimit_WhenLimitIsZero()
    {
        // proto3 sends 0 when a gRPC client omits 'limit': it must mean "default", not "Take(0)".
        _loanRepository
            .GetLoansAsync(null, null, null, Arg.Any<int>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(new PagedResult<LoanReadModel>([], 0));

        var handler = new GetLoansQueryHandler(_loanRepository);

        var result = await handler.Handle(new GetLoansQuery(Limit: 0), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Limit.Should().Be(20);
        await _loanRepository.Received(1)
            .GetLoansAsync(null, null, null, 20, 0, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetMostBorrowedBooksHandler_ShouldApplyDefaultLimit_WhenLimitIsZero()
    {
        _bookRepository
            .GetMostBorrowedBooksAsync(Arg.Any<int>(), Arg.Any<int>(), null, null, Arg.Any<CancellationToken>())
            .Returns(new PagedResult<MostBorrowedBookReadModel>([], 0));

        var handler = new GetMostBorrowedBooksQueryHandler(_bookRepository);

        var result = await handler.Handle(new GetMostBorrowedBooksQuery(Limit: 0), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Limit.Should().Be(GetMostBorrowedBooksQueryHandler.DefaultLimit);
        await _bookRepository.Received(1).GetMostBorrowedBooksAsync(
            GetMostBorrowedBooksQueryHandler.DefaultLimit, 0, null, null, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(101, 0)]
    [InlineData(10, -1)]
    public async Task GetBooksHandler_ShouldReturnValidationError_WhenPagingIsOutOfRange(int limit, int offset)
    {
        var handler = new GetBooksQueryHandler(_bookRepository);

        var result = await handler.Handle(new GetBooksQuery(limit, offset), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Type.Should().Be(ErrorType.Validation);
    }

    private BorrowBookCommandHandler CreateBorrowHandler() =>
        new(_bookRepository, _userRepository, _loanRepository, _unitOfWork, TimeProvider.System);

    private (Book Book, User User) ArrangeBookAndUser(int totalCopies)
    {
        // The mock returns the same Book instance on every read, so each retry attempt decrements it again;
        // retry tests therefore use enough copies to cover MaxAttempts.
        var book = new Book("DDD", "Eric Evans", new Isbn("9780321125217"), 560, totalCopies, 2003);
        var user = new User("Alice", new Email("alice@library.local"));

        _bookRepository.GetByIdAsync(book.Id, Arg.Any<CancellationToken>()).Returns(book);
        _userRepository.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);
        _loanRepository.HasActiveLoanAsync(user.Id, book.Id, Arg.Any<CancellationToken>()).Returns(false);

        return (book, user);
    }
}
