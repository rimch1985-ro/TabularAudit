namespace TabularAudit.Domain.Errors;

public class TabularAuditException : Exception
{
    public TabularAuditException(string message) : base(message)
    {
    }

    public TabularAuditException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
