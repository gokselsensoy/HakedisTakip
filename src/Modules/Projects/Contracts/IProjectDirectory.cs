namespace Modules.Projects.Contracts;

public record ProjectSummary(Guid Id, string Code, string Name, string? Location);

/// <summary>Diğer modüllerin proje bilgisine tek erişim yolu. Yalnız geçerli firmanın projelerini görür.</summary>
public interface IProjectDirectory
{
    Task<ProjectSummary?> FindAsync(Guid projectId, CancellationToken cancellationToken = default);
}
