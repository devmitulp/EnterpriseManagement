namespace EnterpriseManagement.Domain.Exceptions;

/// <summary>
/// Represents a transient database failure such as a SQL deadlock or connection interruption.
/// </summary>
public sealed class TransientDatabaseException : DomainException
{
    public TransientDatabaseException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
