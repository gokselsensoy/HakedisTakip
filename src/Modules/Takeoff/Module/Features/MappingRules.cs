using BuildingBlocks.Application.Exceptions;
using BuildingBlocks.Application.Messaging;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Takeoff.Domain;
using Modules.Takeoff.Persistence;

namespace Modules.Takeoff.Features;

public record MappingRuleDto(
    Guid Id, string? IfcClass, string? PredefinedType, string? MaterialContains, string? ConcreteClass, string? TypeName,
    string? PozCode, QuantityBasis Basis, decimal Factor);

public record GetMappingRulesQuery : IRequest<List<MappingRuleDto>>;

internal class GetMappingRulesQueryHandler(TakeoffDbContext context) : IRequestHandler<GetMappingRulesQuery, List<MappingRuleDto>>
{
    public Task<List<MappingRuleDto>> Handle(GetMappingRulesQuery request, CancellationToken cancellationToken) =>
        context.MappingRules.AsNoTracking()
            .OrderBy(r => r.TypeName != null).ThenBy(r => r.IfcClass).ThenBy(r => r.TypeName).ThenBy(r => r.PozCode)
            .Select(r => new MappingRuleDto(r.Id, r.IfcClass, r.PredefinedType, r.MaterialContains, r.ConcreteClass, r.TypeName, r.PozCode, r.Basis, r.Factor))
            .ToListAsync(cancellationToken);
}

/// <summary>Genel kural ekler: koşulları sağlayan her eleman bu poza girer.</summary>
public record CreateMappingRuleCommand(
    string? IfcClass, string? PredefinedType, string? MaterialContains, string? ConcreteClass, string PozCode, QuantityBasis Basis, decimal Factor = 1)
    : ICommand<Guid>;

public class CreateMappingRuleCommandValidator : AbstractValidator<CreateMappingRuleCommand>
{
    public CreateMappingRuleCommandValidator()
    {
        RuleFor(x => x.IfcClass).MaximumLength(100);
        RuleFor(x => x.PredefinedType).MaximumLength(100);
        RuleFor(x => x.MaterialContains).MaximumLength(100);
        RuleFor(x => x.ConcreteClass).MaximumLength(20);
        RuleFor(x => x.PozCode).NotEmpty().MaximumLength(SharedKernel.PozCode.MaxLength);
        RuleFor(x => x.Basis).IsInEnum();
        RuleFor(x => x.Factor).GreaterThan(0).LessThanOrEqualTo(1000);
        // Kalıp ve donatı zaten yalnız beton sınıfı bilinen elemana uygulanır; ötekiler koşulsuz olursa her elemana uyardı.
        RuleFor(x => x).Must(x => x.Basis is QuantityBasis.FormworkArea or QuantityBasis.RebarWeight ||
                !string.IsNullOrWhiteSpace(x.IfcClass + x.PredefinedType + x.MaterialContains + x.ConcreteClass))
            .WithName("Koşul").WithMessage("En az bir koşul (sınıf, malzeme veya beton sınıfı) girin.");
    }
}

internal class CreateMappingRuleCommandHandler(TakeoffDbContext context) : IRequestHandler<CreateMappingRuleCommand, Guid>
{
    public async Task<Guid> Handle(CreateMappingRuleCommand r, CancellationToken cancellationToken)
    {
        SharedKernel.PozCode.TryParse(r.PozCode, out var code);
        var rule = MappingRule.Create(new(r.IfcClass, r.PredefinedType, r.MaterialContains, r.ConcreteClass, null, code.Value, r.Basis, r.Factor));
        context.MappingRules.Add(rule);
        await context.SaveChangesAsync(cancellationToken);
        return rule.Id;
    }
}

public record DeleteMappingRuleCommand(Guid Id) : ICommand;

internal class DeleteMappingRuleCommandHandler(TakeoffDbContext context) : IRequestHandler<DeleteMappingRuleCommand>
{
    public async Task Handle(DeleteMappingRuleCommand request, CancellationToken cancellationToken)
    {
        if (await context.MappingRules.Where(r => r.Id == request.Id).ExecuteDeleteAsync(cancellationToken) == 0)
            throw new NotFoundException(nameof(MappingRule), request.Id);
    }
}

public record TypeMappingItem(string PozCode, QuantityBasis Basis, decimal Factor = 1);

/// <summary>
/// Bir tipin eşlemesini baştan yazar; aynı tipteki bütün elemanlara, sonraki revizyonlarda da uygulanır.
/// Boş liste + Excluded: tip metraja girmez. Boş liste tek başına: eşleme kalkar, genel kurallara dönülür.
/// </summary>
public record SaveTypeMappingCommand(string IfcClass, string TypeName, List<TypeMappingItem> Items, bool Excluded) : ICommand;

public class SaveTypeMappingCommandValidator : AbstractValidator<SaveTypeMappingCommand>
{
    public SaveTypeMappingCommandValidator()
    {
        RuleFor(x => x.IfcClass).NotEmpty().MaximumLength(100);
        RuleFor(x => x.TypeName).NotNull().MaximumLength(ModelElement.TextMaxLength);
        RuleFor(x => x.Items).NotNull().Must(i => i.Count <= 20).WithMessage("Bir tipe en fazla 20 poz bağlanabilir.");
        RuleFor(x => x.Items).Empty().When(x => x.Excluded).WithMessage("Metraja girmeyen tipe poz bağlanamaz.");
        RuleForEach(x => x.Items).ChildRules(i =>
        {
            i.RuleFor(x => x.PozCode).NotEmpty().MaximumLength(SharedKernel.PozCode.MaxLength);
            i.RuleFor(x => x.Basis).IsInEnum();
            i.RuleFor(x => x.Factor).GreaterThan(0).LessThanOrEqualTo(1000);
        });
    }
}

internal class SaveTypeMappingCommandHandler(TakeoffDbContext context) : IRequestHandler<SaveTypeMappingCommand>
{
    public async Task Handle(SaveTypeMappingCommand r, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.MappingRules.Where(m => m.IfcClass == r.IfcClass && m.TypeName == r.TypeName).ExecuteDeleteAsync(cancellationToken);
        if (r.Excluded) Add(null, QuantityBasis.Count, 1);
        foreach (var item in r.Items)
        {
            SharedKernel.PozCode.TryParse(item.PozCode, out var code);
            Add(code.Value, item.Basis, item.Factor);
        }
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        void Add(string? pozCode, QuantityBasis basis, decimal factor) =>
            context.MappingRules.Add(MappingRule.Create(new(r.IfcClass, null, null, null, r.TypeName, pozCode, basis, factor)));
    }
}

/// <summary>ÇŞB düzenindeki poz numaralarıyla başlangıç kuralları ekler; var olan aynı kural tekrar eklenmez.</summary>
public record AddStarterRulesCommand : ICommand<int>;

internal class AddStarterRulesCommandHandler(TakeoffDbContext context) : IRequestHandler<AddStarterRulesCommand, int>
{
    private static readonly MappingRuleData[] Starter =
    [
        Concrete("C16/20", "15.150.1003"), Concrete("C20/25", "15.150.1004"), Concrete("C25/30", "15.150.1005"),
        Concrete("C30/37", "15.150.1006"), Concrete("C35/45", "15.150.1007"),
        new(null, null, null, null, null, "15.180.1003", QuantityBasis.FormworkArea),
        new(null, null, null, null, null, "15.160.1004", QuantityBasis.RebarWeight),
        new("IfcWall", null, "tuğla", null, null, "15.220.1012", QuantityBasis.SideArea),
        new("IfcWall", null, "gazbeton", null, null, "15.225.1105", QuantityBasis.SideArea),
    ];

    private static MappingRuleData Concrete(string concreteClass, string pozCode) => new(null, null, null, concreteClass, null, pozCode, QuantityBasis.Volume);

    public async Task<int> Handle(AddStarterRulesCommand request, CancellationToken cancellationToken)
    {
        var existing = (await context.MappingRules.AsNoTracking().Where(r => r.TypeName == null).ToListAsync(cancellationToken))
            .Select(r => (r.IfcClass, r.MaterialContains, r.ConcreteClass, r.Basis)).ToHashSet();
        var added = Starter.Where(s => !existing.Contains((s.IfcClass, s.MaterialContains, s.ConcreteClass, s.Basis))).Select(MappingRule.Create).ToList();
        context.MappingRules.AddRange(added);
        await context.SaveChangesAsync(cancellationToken);
        return added.Count;
    }
}
