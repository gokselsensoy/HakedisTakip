using BuildingBlocks.Application.Messaging;

namespace Modules.Tender.Contracts;

/// <summary>Kazanılan teklifin kalemleri sözleşmeye aktarılmak üzere gönderildi.</summary>
public record TenderPricedIntegrationEvent(Guid EventId, Guid TenderId, Guid ContractId, IReadOnlyList<PricedItem> Items) : IIntegrationEvent;

/// <param name="Code">Sözleşme içinde benzersiz poz numarası.</param>
public record PricedItem(string Code, string Name, string Unit, decimal Quantity, decimal UnitPrice);
