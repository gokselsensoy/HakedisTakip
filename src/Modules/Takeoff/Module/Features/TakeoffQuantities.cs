using BuildingBlocks.Application.Exceptions;
using Microsoft.EntityFrameworkCore;
using Modules.Takeoff.Calculation;
using Modules.Takeoff.Contracts;
using Modules.Takeoff.Domain;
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
            result.Add(new(revision.Id, model.Id, model.Name, revision.Label, metraj.Elements.Count,
                metraj.Elements.Count(e => e.Layer == MappingLayer.None), metraj.Elements.Count(e => e.Issues.Count > 0),
                revision.GeometryStatus == GeometryStatus.Done,
                metraj.Totals.Select(t => new PozQuantity(t.PozCode, t.Description, t.Unit, t.Quantity, t.UnitPrice)).ToList()));
        }
        return result;
    }
}
