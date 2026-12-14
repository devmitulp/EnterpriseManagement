namespace EnterpriseManagement.Domain.Exceptions;

/// <summary>
/// Thrown when a requested domain entity cannot be located.
/// </summary>
public class EntityNotFoundException : DomainException
{
    public EntityNotFoundException(string message)
        : base(message)
    {
    }

    public EntityNotFoundException(string entityName, object key)
        : base($"Entity \"{entityName}\" ({key}) was not found.")
    {
    }
}
