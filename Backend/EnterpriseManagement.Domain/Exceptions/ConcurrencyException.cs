namespace EnterpriseManagement.Domain.Exceptions;

/// <summary>
/// Represents an optimistic concurrency conflict detected during persistence.
/// </summary>
public sealed class ConcurrencyException : DomainException
{
    public ConcurrencyException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
