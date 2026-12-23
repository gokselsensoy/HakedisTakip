namespace Modules.ProgressPayment.Contracts
{
    /// <param name="IsEmptyDraft">Taslak ve henüz kalemi yok: dışarıdan kalem aktarılabilir.</param>
    public record ContractSummary(Guid Id, string ContractNo, Guid ProjectId, bool IsActive, bool IsEmptyDraft);

    /// <summary>Diğer modüllerin sözleşme bilgisine erişim yolu. Yalnız geçerli firmanın sözleşmelerini görür.</summary>
    public interface IContractDirectory
    {
        Task<ContractSummary?> FindAsync(Guid contractId, CancellationToken cancellationToken = default);
    }
}
