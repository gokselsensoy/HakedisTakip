using BuildingBlocks.Application.Common;
using BuildingBlocks.Domain.Exceptions;
using BuildingBlocks.Domain.SeedWork;

namespace Modules.Projects.Domain;

/// <summary>İnşaat projesi (şantiye). Sözleşme, metraj ve ihale kayıtları projeye Id ile bağlanır.</summary>
public class Project : TenantAggregateRoot
{
    public const int CodeMaxLength = 30;
    public const int NameMaxLength = 200;
    public const int LocationMaxLength = 300;

    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string? Location { get; private set; }
    public DateOnly? StartDate { get; private set; }

    private Project() { }

    public static Project Create(string code, string name, string? location, DateOnly? startDate)
    {
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
            throw new DomainException("Proje kodu ve adı boş olamaz.", ErrorCodes.DomainRuleViolation);

        return new Project
        {
            Id = Guid.NewGuid(),
            Code = code.Trim().ToUpperInvariant(),
            Name = name.Trim(),
            Location = string.IsNullOrWhiteSpace(location) ? null : location.Trim(),
            StartDate = startDate
        };
    }
}
