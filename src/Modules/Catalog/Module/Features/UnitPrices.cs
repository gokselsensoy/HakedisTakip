using BuildingBlocks.Application.Common;
using BuildingBlocks.Application.Exceptions;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Pagination;
using BuildingBlocks.Domain.Exceptions;
using BuildingBlocks.Infrastructure.Persistence;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Modules.Catalog.Contracts;
using Modules.Catalog.Domain;
using Modules.Catalog.Persistence;

namespace Modules.Catalog.Features;

public record UnitPriceBookDto(Guid Id, string Name, DateOnly ValidFrom, int ItemCount);

public record UnitPriceDto(string PozCode, string Description, string Unit, decimal UnitPrice, string BookName, DateOnly ValidFrom);

/// <summary>Dosya önceden ayrıştırılmış satırlar olarak gelir; aynı komutu demo verisi de kullanır.</summary>
public record ImportUnitPriceBookCommand(string Name, DateOnly ValidFrom, IReadOnlyList<PriceRow> Rows) : ICommand<Guid>;

public class ImportUnitPriceBookCommandValidator : AbstractValidator<ImportUnitPriceBookCommand>
{
    public ImportUnitPriceBookCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(UnitPriceBook.NameMaxLength);
        RuleFor(x => x.ValidFrom).NotEqual(default(DateOnly)).WithMessage("Geçerlilik tarihi zorunludur.");
        RuleFor(x => x.Rows).NotEmpty();
    }
}

internal class ImportUnitPriceBookCommandHandler(CatalogDbContext context) : IRequestHandler<ImportUnitPriceBookCommand, Guid>
{
    public async Task<Guid> Handle(ImportUnitPriceBookCommand request, CancellationToken cancellationToken)
    {
        var book = UnitPriceBook.Create(request.Name, request.ValidFrom, request.Rows);
        if (await context.Books.AnyAsync(b => b.Name == book.Name, cancellationToken))
            throw new DomainException($"'{book.Name}' adlı liste zaten var.", ApplicationErrorCodes.KayitZatenVar);

        context.Books.Add(book);
        await context.SaveChangesAsync(cancellationToken);
        return book.Id;
    }
}

public record DeleteUnitPriceBookCommand(Guid Id) : ICommand;

internal class DeleteUnitPriceBookCommandHandler(CatalogDbContext context) : IRequestHandler<DeleteUnitPriceBookCommand>
{
    public async Task Handle(DeleteUnitPriceBookCommand request, CancellationToken cancellationToken)
    {
        var book = await context.Books.FirstOrDefaultAsync(b => b.Id == request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(UnitPriceBook), request.Id);
        context.Books.Remove(book); // interceptor soft delete'e çevirir
        await context.SaveChangesAsync(cancellationToken);
    }
}

public record GetUnitPriceBooksQuery : IRequest<List<UnitPriceBookDto>>;

internal class GetUnitPriceBooksQueryHandler(CatalogDbContext context)
    : IRequestHandler<GetUnitPriceBooksQuery, List<UnitPriceBookDto>>
{
    public Task<List<UnitPriceBookDto>> Handle(GetUnitPriceBooksQuery request, CancellationToken cancellationToken) =>
        context.Books.AsNoTracking()
            .OrderByDescending(b => b.ValidFrom).ThenBy(b => b.Name)
            .Select(b => new UnitPriceBookDto(b.Id, b.Name, b.ValidFrom, b.Items.Count))
            .ToListAsync(cancellationToken);
}

/// <summary>Verilen tarihte geçerli fiyatlar: her poz için o tarihe kadar yayımlanmış en yeni listedeki satır.</summary>
public class SearchUnitPricesQuery : PaginatedRequest, IRequest<PaginatedResponse<UnitPriceDto>>
{
    /// <summary>Boşsa bugün.</summary>
    public DateOnly? Date { get; set; }
    /// <summary>Poz no veya tanım içinde arar.</summary>
    public string? Search { get; set; }
}

internal class SearchUnitPricesQueryHandler(CatalogDbContext context)
    : IRequestHandler<SearchUnitPricesQuery, PaginatedResponse<UnitPriceDto>>
{
    public Task<PaginatedResponse<UnitPriceDto>> Handle(SearchUnitPricesQuery request, CancellationToken cancellationToken)
    {
        var current = context.PricesAt(request.Date ?? DateOnly.FromDateTime(DateTime.UtcNow));

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var pattern = $"%{request.Search.Trim()}%";
            current = current.Where(x =>
                EF.Functions.ILike(x.PozCode, pattern) || EF.Functions.ILike(x.Description, pattern));
        }

        return current
            .OrderBy(x => x.PozCode)
            .Select(x => new UnitPriceDto(x.PozCode, x.Description, x.Unit, x.UnitPrice, x.BookName, x.ValidFrom))
            .ToPaginatedAsync(request, cancellationToken);
    }
}

internal class CatalogPriceReader(CatalogDbContext context) : ICatalogPrices
{
    public async Task<IReadOnlyDictionary<string, CatalogPrice>> FindAsync(
        IReadOnlyCollection<string> pozCodes, DateOnly date, CancellationToken cancellationToken = default) =>
        await context.PricesAt(date).Where(p => pozCodes.Contains(p.PozCode))
            .Select(p => new CatalogPrice(p.PozCode, p.Description, p.Unit, p.UnitPrice, p.BookName, p.ValidFrom))
            .ToDictionaryAsync(p => p.PozCode, cancellationToken);
}

internal static class PriceQueries
{
    internal class CurrentPrice
    {
        public required string PozCode { get; init; }
        public required string Description { get; init; }
        public required string Unit { get; init; }
        public required decimal UnitPrice { get; init; }
        public required string BookName { get; init; }
        public required DateOnly ValidFrom { get; init; }
        public required DateTime CreatedAt { get; init; }
    }

    /// <summary>Her poz için verilen tarihe kadar yayımlanmış en yeni listedeki satır.</summary>
    public static IQueryable<CurrentPrice> PricesAt(this CatalogDbContext context, DateOnly date)
    {
        var published =
            from i in context.Items.AsNoTracking()
            join b in context.Books on i.BookId equals b.Id
            where b.ValidFrom <= date
            select new CurrentPrice
            {
                PozCode = i.PozCode, Description = i.Description, Unit = i.Unit, UnitPrice = i.UnitPrice,
                BookName = b.Name, ValidFrom = b.ValidFrom, CreatedAt = b.CreatedAt
            };

        return published.Where(x => !published.Any(newer =>
            newer.PozCode == x.PozCode &&
            (newer.ValidFrom > x.ValidFrom || (newer.ValidFrom == x.ValidFrom && newer.CreatedAt > x.CreatedAt))));
    }
}
