using Rebtel.Assignment.MainTask.Domain.Common;
using Rebtel.Assignment.MainTask.Domain.Exceptions;
using Rebtel.Assignment.MainTask.Domain.ValueObjects;

namespace Rebtel.Assignment.MainTask.Domain.Entities;

public class User : BaseEntity
{
    public string FullName { get; private set; } = string.Empty;
    public Email Email { get; private set; } = null!;

    public ICollection<Loan> Loans { get; private set; } = new List<Loan>();

    private User() { }

    public User(
        string fullName,
        Email email,
        Guid? id = null,
        DateTime? createdAtUtc = null)
        : base(id ?? Guid.NewGuid(), createdAtUtc ?? DateTime.UtcNow)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            throw new DomainValidationException("User full name is required.");

        FullName = fullName.Trim();
        Email = email;
    }
}
