using Microsoft.EntityFrameworkCore;
using Rebtel.Assignment.MainTask.Domain.Entities;
using Rebtel.Assignment.MainTask.Domain.ValueObjects;

namespace Rebtel.Assignment.MainTask.Infrastructure.Seeding;

public static class LibraryDataSeeder
{
    public static async Task SeedAsync(AppDbContext context, CancellationToken cancellationToken = default)
    {
        if (await context.Books.AnyAsync(cancellationToken) ||
            await context.Users.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = DateTime.UtcNow;

        var cleanCode = new Book(
            "Clean Code",
            "Robert C. Martin",
            new Isbn("978-0132350884"),
            pageCount: 464,
            totalCopies: 4,
            publishedYear: 2008,
            id: Guid.Parse("11111111-1111-1111-1111-111111111101"),
            createdAtUtc: now.AddMonths(-6),
            availableCopies: 3);

        var ddia = new Book(
            "Designing Data-Intensive Applications",
            "Martin Kleppmann",
            new Isbn("978-1449373320"),
            pageCount: 616,
            totalCopies: 3,
            publishedYear: 2017,
            id: Guid.Parse("11111111-1111-1111-1111-111111111102"),
            createdAtUtc: now.AddMonths(-6),
            availableCopies: 2);

        var ddd = new Book(
            "Domain-Driven Design",
            "Eric Evans",
            new Isbn("978-0321125217"),
            pageCount: 560,
            totalCopies: 2,
            publishedYear: 2003,
            id: Guid.Parse("11111111-1111-1111-1111-111111111103"),
            createdAtUtc: now.AddMonths(-5),
            availableCopies: 2);

        var refactoring = new Book(
            "Refactoring",
            "Martin Fowler",
            new Isbn("978-0134757599"),
            pageCount: 448,
            totalCopies: 3,
            publishedYear: 2018,
            id: Guid.Parse("11111111-1111-1111-1111-111111111104"),
            createdAtUtc: now.AddMonths(-5),
            availableCopies: 2);

        var pragmatic = new Book(
            "The Pragmatic Programmer",
            "David Thomas, Andrew Hunt",
            new Isbn("978-0135957059"),
            pageCount: 352,
            totalCopies: 3,
            publishedYear: 2019,
            id: Guid.Parse("11111111-1111-1111-1111-111111111105"),
            createdAtUtc: now.AddMonths(-4),
            availableCopies: 3);

        var clrViaCSharp = new Book(
            "CLR via C#",
            "Jeffrey Richter",
            new Isbn("978-0735667457"),
            pageCount: 896,
            totalCopies: 2,
            publishedYear: 2012,
            id: Guid.Parse("11111111-1111-1111-1111-111111111106"),
            createdAtUtc: now.AddMonths(-4),
            availableCopies: 2);

        var alice = new User("Alice Andersson", new Email("alice.andersson@library.local"), Guid.Parse("22222222-2222-2222-2222-222222222201"), now.AddMonths(-6));
        var erik = new User("Erik Lindqvist", new Email("erik.lindqvist@library.local"), Guid.Parse("22222222-2222-2222-2222-222222222202"), now.AddMonths(-5));
        var sara = new User("Sara Nilsson", new Email("sara.nilsson@library.local"), Guid.Parse("22222222-2222-2222-2222-222222222203"), now.AddMonths(-4));
        var johan = new User("Johan Berg", new Email("johan.berg@library.local"), Guid.Parse("22222222-2222-2222-2222-222222222204"), now.AddMonths(-3));
        var maya = new User("Maya Patel", new Email("maya.patel@library.local"), Guid.Parse("22222222-2222-2222-2222-222222222205"), now.AddMonths(-2));

        var loans = new List<Loan>
        {
            // Alice: borrowed Clean Code, DDIA, DDD, Refactoring (3 returned, 1 active)
            new(cleanCode.Id, alice.Id, now.AddDays(-60), now.AddDays(-46), now.AddDays(-52)), // 8 days
            new(ddia.Id, alice.Id, now.AddDays(-45), now.AddDays(-31), now.AddDays(-35)),      // 10 days
            new(ddd.Id, alice.Id, now.AddDays(-25), now.AddDays(-11), now.AddDays(-15)),       // 10 days
            new(refactoring.Id, alice.Id, now.AddDays(-5), now.AddDays(9), null),              // active

            // Erik: borrowed Clean Code, DDIA, Pragmatic, CLR via C# (all returned)
            new(cleanCode.Id, erik.Id, now.AddDays(-50), now.AddDays(-36), now.AddDays(-40)),  // 10 days
            new(ddia.Id, erik.Id, now.AddDays(-35), now.AddDays(-21), now.AddDays(-23)),       // 12 days
            new(pragmatic.Id, erik.Id, now.AddDays(-18), now.AddDays(-4), now.AddDays(-10)),   // 8 days
            new(clrViaCSharp.Id, erik.Id, now.AddDays(-9), now.AddDays(5), now.AddDays(-1)),   // 8 days

            // Sara: borrowed Clean Code, DDIA, Refactoring (2 returned, 1 active)
            new(cleanCode.Id, sara.Id, now.AddDays(-40), now.AddDays(-26), now.AddDays(-36)),  // 4 days
            new(refactoring.Id, sara.Id, now.AddDays(-20), now.AddDays(-6), now.AddDays(-13)), // 7 days
            new(ddia.Id, sara.Id, now.AddDays(-3), now.AddDays(11), null),                     // active

            // Johan: borrowed Clean Code (active) and Pragmatic (returned same day)
            new(pragmatic.Id, johan.Id, now.AddDays(-14), now.AddDays(0), now.AddDays(-14).AddHours(6)), // same day -> 1 day min
            new(cleanCode.Id, johan.Id, now.AddDays(-2), now.AddDays(12), null),                         // active

            // Maya: borrowed DDD and Clean Code (both returned)
            new(cleanCode.Id, maya.Id, now.AddDays(-28), now.AddDays(-14), now.AddDays(-20)),  // 8 days
            new(ddd.Id, maya.Id, now.AddDays(-12), now.AddDays(2), now.AddDays(-4))            // 8 days
        };

        await context.Books.AddRangeAsync([cleanCode, ddia, ddd, refactoring, pragmatic, clrViaCSharp], cancellationToken);
        await context.Users.AddRangeAsync([alice, erik, sara, johan, maya], cancellationToken);
        await context.Loans.AddRangeAsync(loans, cancellationToken);

        await context.SaveChangesAsync(cancellationToken);
    }
}
