namespace Modules.ProgressPayment.Contracts
{
    public record ContractSummary(Guid Id, string ContractNo, Guid ProjectId, bool IsActive);

    /// <summary>Diğer modüllerin sözleşme bilgisine erişim yolu. Yalnız geçerli firmanın sözleşmelerini görür.</summary>
    public interface IContractDirectory
    {
        Task<ContractSummary?> FindAsync(Guid contractId, CancellationToken cancellationToken = default);
    }
}
