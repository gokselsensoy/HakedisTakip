using BuildingBlocks.Application.Exceptions;
using Microsoft.EntityFrameworkCore;
using Modules.Takeoff.Calculation;
using Modules.Takeoff.Contracts;
using Modules.Takeoff.Domain;
using Modules.Takeoff.Ifc;
using Modules.Takeoff.Persistence;

namespace Modules.Takeoff.Features;

internal class TakeoffQuantities(TakeoffDbContext context, TakeoffService takeoff) : ITakeoffQuantities
{
    public async Task<IReadOnlyList<ModelQuantities>> GetAsync(
        Guid projectId, IReadOnlyCollection<Guid> revisionIds, DateOnly priceDate, CancellationToken cancellationToken = default)
    {
        var result = new List<ModelQuantities>();
        foreach (var id in revisionIds.Distinct())
        {
            var (revision, metraj, _) = await takeoff.CalculateAsync(id, priceDate, cancellationToken);
            var model = await context.Models.AsNoTracking().FirstOrDefaultAsync(m => m.Id == revision.ModelId && m.ProjectId == projectId, cancellationToken)
                ?? throw new NotFoundException(nameof(ModelRevision), id);
            result.Add(Summarize(revision.Id, model.Id, model.Name, revision.Label, revision.GeometryStatus == GeometryStatus.Done, metraj));
        }
        return result;
    }

    public async Task<LiveQuantities> MeasureAsync(
        string model, IReadOnlyCollection<LiveElement> elements, DateOnly priceDate, CancellationToken cancellationToken = default)
    {
        var metraj = await takeoff.CalculateAsync(elements.DistinctBy(e => e.GlobalId).Select(ToElement).ToList(), priceDate, cancellationToken);
        return new(Summarize(Guid.Empty, Guid.Empty, model, "Canlı", false, metraj),
            metraj.Elements.Select(e => new LiveElementTakeoff(e.Element.GlobalId,
                e.Lines.Select(l => l.PozCode).Concat(e.Issues.Select(i => i.PozCode).OfType<string>()).Distinct().ToList(),
                e.Layer == MappingLayer.None, e.Issues.Select(i => i.Message).ToList())).ToList());
    }

    private static ModelElement ToElement(LiveElement e)
    {
        var materials = (e.Materials ?? []).Where(m => !string.IsNullOrWhiteSpace(m)).Distinct().Order(StringComparer.Ordinal).ToList();
        return new()
        {
            GlobalId = e.GlobalId, IfcClass = e.IfcClass, PredefinedType = e.PredefinedType, Name = e.Name, TypeName = e.TypeName ?? string.Empty,
            Storey = e.Storey, StoreyElevation = e.StoreyElevation, ClassificationCode = e.ClassificationCode,
            Materials = materials.Count > 0 ? string.Join(ModelElement.MaterialSeparator, materials) : null,
            ConcreteClass = IfcReader.ConcreteClass([.. materials, e.TypeName]),
            // IFC'de olduğu gibi sıfır, "hesaplanmadı" sayılır.
            Quantities = (e.Quantities ?? new Dictionary<string, decimal>()).Where(q => q.Value > 0).ToDictionary()
        };
    }

    private static ModelQuantities Summarize(Guid revisionId, Guid modelId, string model, string revision, bool hasGeometry, TakeoffResult metraj) =>
        new(revisionId, modelId, model, revision, metraj.Elements.Count,
            metraj.Elements.Count(e => e.Layer == MappingLayer.None), metraj.Elements.Count(e => e.Issues.Count > 0), hasGeometry,
            metraj.Totals.Select(t => new PozQuantity(t.PozCode, t.Description, t.Unit, t.Quantity, t.UnitPrice)).ToList(),
            metraj.Elements.SelectMany(e => e.Issues).Select(i => i.PozCode).OfType<string>().Distinct().ToList());
}
