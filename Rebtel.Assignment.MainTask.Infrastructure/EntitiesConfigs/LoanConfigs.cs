using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rebtel.Assignment.MainTask.Domain.Entities;

namespace Rebtel.Assignment.MainTask.Infrastructure.EntitiesConfigs;

public sealed class LoanConfigs : IEntityTypeConfiguration<Loan>
{
    public void Configure(EntityTypeBuilder<Loan> builder)
    {
        builder.ToTable("Loans");

        builder.HasKey(l => l.Id);

        builder.Property(l => l.BookId).IsRequired();
        builder.Property(l => l.UserId).IsRequired();
        builder.Property(l => l.BorrowedAtUtc).IsRequired();
        builder.Property(l => l.DueDateUtc).IsRequired();
        builder.Property(l => l.ReturnedAtUtc).IsRequired(false);
        builder.Property(l => l.CreatedAtUtc).IsRequired();

        builder.Property(l => l.RowVersion)
            .IsRowVersion();

        builder.Ignore(l => l.Status);
        builder.Ignore(l => l.IsActive);

        builder.HasOne(l => l.Book)
            .WithMany(b => b.Loans)
            .HasForeignKey(l => l.BookId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(l => l.User)
            .WithMany(u => u.Loans)
            .HasForeignKey(l => l.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Ensure a user cannot have two active loans for the same book
        builder.HasIndex(l => new { l.UserId, l.BookId })
            .IsUnique()
            .HasFilter("[ReturnedAtUtc] IS NULL");

        // Cover analytics queries — included columns let index-only scans
        builder.HasIndex(l => new { l.BookId, l.UserId });
        builder.HasIndex(l => l.BorrowedAtUtc)
            .IncludeProperties(l => new { l.UserId, l.BookId, l.ReturnedAtUtc });
        builder.HasIndex(l => new { l.UserId, l.BorrowedAtUtc })
            .IncludeProperties(l => l.BookId);
    }
}
