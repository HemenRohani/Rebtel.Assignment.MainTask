using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rebtel.Assignment.MainTask.Domain.Entities;

namespace Rebtel.Assignment.MainTask.Infrastructure.EntitiesConfigs;

public sealed class BookConfigs : IEntityTypeConfiguration<Book>
{
    public void Configure(EntityTypeBuilder<Book> builder)
    {
        builder.ToTable("Books", table =>
        {
            table.HasCheckConstraint("CK_Books_PageCount_Positive", "[PageCount] > 0");
            table.HasCheckConstraint("CK_Books_TotalCopies_Positive", "[TotalCopies] >= 1");
            table.HasCheckConstraint("CK_Books_AvailableCopies_Range", "[AvailableCopies] >= 0 AND [AvailableCopies] <= [TotalCopies]");
        });

        builder.HasKey(b => b.Id);

        builder.Property(b => b.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(b => b.Author)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(b => b.Isbn)
            .HasConversion(isbn => isbn.Value, value => new Domain.ValueObjects.Isbn(value))
            .IsRequired()
            .HasMaxLength(20);

        builder.HasIndex(b => b.Isbn)
            .IsUnique();

        builder.Property(b => b.PageCount)
            .IsRequired();

        builder.Property(b => b.TotalCopies)
            .IsRequired();

        builder.Property(b => b.AvailableCopies)
            .IsRequired();

        builder.Property(b => b.PublishedYear)
            .IsRequired();

        builder.Property(b => b.CreatedAtUtc)
            .IsRequired();

        builder.Property(b => b.RowVersion)
            .IsRowVersion();
    }
}
