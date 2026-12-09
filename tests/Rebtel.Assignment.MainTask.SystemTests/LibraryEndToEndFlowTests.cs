using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Rebtel.Assignment.MainTask.SystemTests.Fixtures;
using Rebtel.Assignment.MainTask.WebApi.Models;

namespace Rebtel.Assignment.MainTask.SystemTests;

public sealed class LibraryEndToEndFlowTests(LibrarySystemFixture fixture) : IClassFixture<LibrarySystemFixture>
{
    [Fact]
    public async Task SeededData_ShouldSupportAllFourAnalyticsEndpointsEndToEnd()
    {
        var books = await fixture.ApiClient.GetFromJsonAsync<PagedResponseDto<BookResponseDto>>("/api/books");
        var users = await fixture.ApiClient.GetFromJsonAsync<PagedResponseDto<UserResponseDto>>("/api/users");

        books.Should().NotBeNull();
        books!.Items.Count.Should().BeGreaterThanOrEqualTo(6);
        users.Should().NotBeNull();
        users!.Items.Count.Should().BeGreaterThanOrEqualTo(5);

        var mostBorrowed = await fixture.ApiClient.GetFromJsonAsync<PagedResponseDto<MostBorrowedBookResponseDto>>(
            "/api/analytics/books/most-borrowed?limit=5");
        mostBorrowed.Should().NotBeNull();
        mostBorrowed!.Items.Should().NotBeEmpty();
        mostBorrowed.Items[0].Title.Should().Be("Clean Code");

        var from = Uri.EscapeDataString(DateTime.UtcNow.AddDays(-90).ToString("O"));
        var to = Uri.EscapeDataString(DateTime.UtcNow.AddDays(1).ToString("O"));
        var topBorrowers = await fixture.ApiClient.GetFromJsonAsync<PagedResponseDto<TopBorrowerResponseDto>>(
            $"/api/analytics/users/top-borrowers?from={from}&to={to}&limit=5");
        topBorrowers.Should().NotBeNull();
        topBorrowers!.Items.Should().NotBeEmpty();

        var aliceId = Guid.Parse("22222222-2222-2222-2222-222222222201");
        var pace = await fixture.ApiClient.GetFromJsonAsync<UserReadingPaceResponseDto>(
            $"/api/analytics/users/{aliceId}/reading-pace");
        pace.Should().NotBeNull();
        pace!.CompletedLoansCount.Should().BeGreaterThanOrEqualTo(3);
        pace.AveragePagesPerDay.Should().BeGreaterThan(0);

        var cleanCodeId = Guid.Parse("11111111-1111-1111-1111-111111111101");
        var alsoBorrowed = await fixture.ApiClient.GetFromJsonAsync<PagedResponseDto<AlsoBorrowedBookResponseDto>>(
            $"/api/analytics/books/{cleanCodeId}/also-borrowed?limit=5");
        alsoBorrowed.Should().NotBeNull();
        alsoBorrowed!.Items.Should().NotBeEmpty();
        alsoBorrowed.Items.Should().NotContain(x => x.BookId == cleanCodeId);
    }

    [Fact]
    public async Task LendingLifecycle_ShouldEnforceStockAvailabilityAndRestoreCopyOnReturn()
    {
        var suffix = Guid.NewGuid().ToString("N")[..8];

        var bookResponse = await fixture.ApiClient.PostAsJsonAsync("/api/books", new CreateBookRequestDto(
            $"System Test Book {suffix}",
            "System Author",
            $"9780000000019",
            320,
            1, // single copy
            2025));
        bookResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var book = (await bookResponse.Content.ReadFromJsonAsync<BookResponseDto>())!;
        book.AvailableCopies.Should().Be(1);

        var user1Resp = await fixture.ApiClient.PostAsJsonAsync("/api/users",
            new CreateUserRequestDto($"Borrower One {suffix}", $"b1.{suffix}@library.local"));
        user1Resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var user1 = (await user1Resp.Content.ReadFromJsonAsync<UserResponseDto>())!;

        var user2Resp = await fixture.ApiClient.PostAsJsonAsync("/api/users",
            new CreateUserRequestDto($"Borrower Two {suffix}", $"b2.{suffix}@library.local"));
        user2Resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var user2 = (await user2Resp.Content.ReadFromJsonAsync<UserResponseDto>())!;

        // User 1 borrows the sole copy
        var borrowResp = await fixture.ApiClient.PostAsJsonAsync("/api/loans",
            new BorrowBookRequestDto(book.Id, user1.Id));
        borrowResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var loan1 = (await borrowResp.Content.ReadFromJsonAsync<LoanResponseDto>())!;

        // Book should now show 0 available copies
        var updatedBook = await fixture.ApiClient.GetFromJsonAsync<BookResponseDto>($"/api/books/{book.Id}");
        updatedBook!.AvailableCopies.Should().Be(0);

        // User 1 trying to borrow the same book again -> 409 Conflict
        var duplicateBorrowResp = await fixture.ApiClient.PostAsJsonAsync("/api/loans",
            new BorrowBookRequestDto(book.Id, user1.Id));
        duplicateBorrowResp.StatusCode.Should().Be(HttpStatusCode.Conflict);

        // User 2 trying to borrow when 0 copies left -> 409 Conflict
        var noStockBorrowResp = await fixture.ApiClient.PostAsJsonAsync("/api/loans",
            new BorrowBookRequestDto(book.Id, user2.Id));
        noStockBorrowResp.StatusCode.Should().Be(HttpStatusCode.Conflict);

        // User 1 returns the book
        var returnResp = await fixture.ApiClient.PostAsJsonAsync(
            $"/api/loans/{loan1.Id}/return",
            new ReturnBookRequestDto());
        returnResp.StatusCode.Should().Be(HttpStatusCode.OK);
        var returnedLoan = (await returnResp.Content.ReadFromJsonAsync<LoanResponseDto>())!;
        returnedLoan.Status.Should().Be("Returned");

        // Double return -> 409 Conflict
        var doubleReturnResp = await fixture.ApiClient.PostAsJsonAsync(
            $"/api/loans/{loan1.Id}/return",
            new ReturnBookRequestDto());
        doubleReturnResp.StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Now User 2 can borrow the freed copy
        var user2BorrowResp = await fixture.ApiClient.PostAsJsonAsync("/api/loans",
            new BorrowBookRequestDto(book.Id, user2.Id));
        user2BorrowResp.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task CompleteAnalyticsFlow_ShouldReflectNewBooksUsersBorrowsAndReturns()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6];

        var primaryBook = await CreateBookAsync($"Primary {suffix}", "9780201633610", 500, 3);
        var companionBook = await CreateBookAsync($"Companion {suffix}", "9781491950357", 250, 3);
        var isolatedBook = await CreateBookAsync($"Isolated {suffix}", "9781617294549", 150, 3);

        var fastReader = await CreateUserAsync($"Fast Reader {suffix}", $"fast.{suffix}@library.local");
        var steadyReader = await CreateUserAsync($"Steady Reader {suffix}", $"steady.{suffix}@library.local");
        var soloReader = await CreateUserAsync($"Solo Reader {suffix}", $"solo.{suffix}@library.local");

        // FastReader: borrows Primary and Companion, returns both
        var fastLoan1 = await BorrowAsync(primaryBook.Id, fastReader.Id);
        await ReturnAsync(fastLoan1.Id);

        var fastLoan2 = await BorrowAsync(companionBook.Id, fastReader.Id);
        await ReturnAsync(fastLoan2.Id);

        // SteadyReader: borrows Primary and Companion, returns both
        var steadyLoan1 = await BorrowAsync(primaryBook.Id, steadyReader.Id);
        await ReturnAsync(steadyLoan1.Id);

        var steadyLoan2 = await BorrowAsync(companionBook.Id, steadyReader.Id);
        await ReturnAsync(steadyLoan2.Id);

        // SoloReader: borrows only IsolatedBook (outside FastReader/SteadyReader co-borrowing)
        await BorrowAsync(isolatedBook.Id, soloReader.Id);

        // Check reading pace for FastReader — 2 completed loans
        var fastPace = await fixture.ApiClient.GetFromJsonAsync<UserReadingPaceResponseDto>(
            $"/api/analytics/users/{fastReader.Id}/reading-pace");
        fastPace.Should().NotBeNull();
        fastPace!.CompletedLoansCount.Should().Be(2);
        fastPace.TotalPagesRead.Should().Be(750); // 500 + 250
        fastPace.AveragePagesPerDay.Should().BeGreaterThan(0);

        // Check top borrowers in a wide window spanning current time ± 1 hour
        var from = Uri.EscapeDataString(DateTime.UtcNow.AddHours(-1).ToString("O"));
        var to = Uri.EscapeDataString(DateTime.UtcNow.AddHours(1).ToString("O"));
        var topInWindow = await fixture.ApiClient.GetFromJsonAsync<PagedResponseDto<TopBorrowerResponseDto>>(
            $"/api/analytics/users/top-borrowers?from={from}&to={to}&limit=5");

        topInWindow.Should().NotBeNull();
        topInWindow!.Items.Should().NotBeEmpty();

        // Check also-borrowed for primaryBook -> should contain companionBook (2 co-borrowers), NOT primaryBook or isolatedBook
        var alsoBorrowed2 = await fixture.ApiClient.GetFromJsonAsync<PagedResponseDto<AlsoBorrowedBookResponseDto>>(
            $"/api/analytics/books/{primaryBook.Id}/also-borrowed?limit=10");

        alsoBorrowed2.Should().NotBeNull();
        alsoBorrowed2!.Items.Should().ContainSingle(b => b.BookId == companionBook.Id && b.CoBorrowerCount == 2);
        alsoBorrowed2.Items.Should().NotContain(b => b.BookId == primaryBook.Id);
        alsoBorrowed2.Items.Should().NotContain(b => b.BookId == isolatedBook.Id);
    }

    private async Task<BookResponseDto> CreateBookAsync(string title, string isbn, int pages, int copies)
    {
        var resp = await fixture.ApiClient.PostAsJsonAsync("/api/books",
            new CreateBookRequestDto(title, "Author", isbn, pages, copies, 2024));
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<BookResponseDto>())!;
    }

    private async Task<UserResponseDto> CreateUserAsync(string name, string email)
    {
        var resp = await fixture.ApiClient.PostAsJsonAsync("/api/users",
            new CreateUserRequestDto(name, email));
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<UserResponseDto>())!;
    }

    private async Task<LoanResponseDto> BorrowAsync(Guid bookId, Guid userId)
    {
        var resp = await fixture.ApiClient.PostAsJsonAsync("/api/loans",
            new BorrowBookRequestDto(bookId, userId));
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<LoanResponseDto>())!;
    }

    private async Task ReturnAsync(Guid loanId)
    {
        var resp = await fixture.ApiClient.PostAsJsonAsync($"/api/loans/{loanId}/return",
            new ReturnBookRequestDto());
        resp.EnsureSuccessStatusCode();
    }
}
