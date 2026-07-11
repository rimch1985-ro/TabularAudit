using TabularAudit.Domain.Entities;

namespace TabularAudit.Application.Abstractions;

public interface IReportWriter
{
    Task<string> WriteAsync(AuditReport report, string outputPath, CancellationToken cancellationToken = default);
}
