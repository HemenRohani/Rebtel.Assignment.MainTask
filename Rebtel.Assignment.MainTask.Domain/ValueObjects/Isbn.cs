using Rebtel.Assignment.MainTask.Domain.Exceptions;

namespace Rebtel.Assignment.MainTask.Domain.ValueObjects;

public sealed record Isbn
{
    public string Value { get; }

    public Isbn(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainValidationException("ISBN is required.");

        // Normalize: keep only letters/digits, convert to uppercase
        var normalized = new string(value.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();

        if (normalized.Length == 10)
        {
            if (!IsValidIsbn10(normalized))
                throw new DomainValidationException($"'{value}' is not a valid ISBN-10 format.");
        }
        else if (normalized.Length == 13)
        {
            if (!IsValidIsbn13(normalized))
                throw new DomainValidationException($"'{value}' is not a valid ISBN-13 format.");
        }
        else
        {
            throw new DomainValidationException(
                $"'{value}' does not match ISBN-10 (10 digits) or ISBN-13 (13 digits) length.");
        }

        Value = normalized;
    }

    public override string ToString() => Value;

    private static bool IsValidIsbn10(string isbn)
    {
        if (isbn.Length != 10) return false;

        var sum = 0;
        for (var i = 0; i < 9; i++)
        {
            if (!char.IsDigit(isbn[i])) return false;
            sum += (10 - i) * (isbn[i] - '0');
        }

        // Last character can be digit or 'X' (value 10)
        var lastChar = isbn[9];
        if (char.IsDigit(lastChar))
        {
            sum += lastChar - '0';
        }
        else if (lastChar == 'X')
        {
            sum += 10;
        }
        else
        {
            return false;
        }

        return sum % 11 == 0;
    }

    private static bool IsValidIsbn13(string isbn)
    {
        if (isbn.Length != 13) return false;

        var sum = 0;
        for (var i = 0; i < 13; i++)
        {
            if (!char.IsDigit(isbn[i])) return false;

            var digit = isbn[i] - '0';
            sum += i % 2 == 0 ? digit : digit * 3;
        }

        return sum % 10 == 0;
    }
}
