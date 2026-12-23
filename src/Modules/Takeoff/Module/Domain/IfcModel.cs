using BuildingBlocks.Domain.SeedWork;

namespace Modules.Takeoff.Domain;

/// <summary>Bir projenin zamanla revizyon alan modeli (ör. "Statik model").</summary>
public class IfcModel : TenantAggregateRoot
{
    public const int NameMaxLength = 200;

    public Guid ProjectId { get; private set; }
    public string Name { get; private set; } = null!;

    private IfcModel() { }

    public static IfcModel Create(Guid projectId, string name) => new() { Id = Guid.NewGuid(), ProjectId = projectId, Name = name.Trim() };
}
