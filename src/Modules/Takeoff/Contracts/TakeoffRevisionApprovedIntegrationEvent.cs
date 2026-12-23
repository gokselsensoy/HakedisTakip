using BuildingBlocks.Application.Messaging;

namespace Modules.Takeoff.Contracts;

/// <summary>
/// Bir model revizyonunun metrajı onaylandı. Satırlar, karşılaştırılan revizyona göre poz miktarı farklarıdır;
/// karşılaştırılacak revizyon seçilmediyse boştur.
/// </summary>
public record TakeoffRevisionApprovedIntegrationEvent(
    Guid EventId,
    Guid RevisionId,
    Guid ContractId,
    DateOnly ApprovedOn,
    string Description,
    IReadOnlyList<PozQuantityChange> Changes) : IIntegrationEvent;

public record PozQuantityChange(string PozCode, string Description, string Unit, decimal QuantityChange, decimal? UnitPrice);
