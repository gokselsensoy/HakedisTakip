using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.SeedWork;
using MediatR;
using Modules.ProgressPayment.Application.Abstractions;
using Microsoft.Extensions.Logging;

namespace Modules.ProgressPayment.Application.Pipelines
{
    public class TransactionPipelineBehaviour<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        where TRequest : IRequest<TResponse>
    {
        private readonly ILogger<TransactionPipelineBehaviour<TRequest, TResponse>> _logger;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IDenetimKaydedici _denetim;

        public TransactionPipelineBehaviour(
            ILogger<TransactionPipelineBehaviour<TRequest, TResponse>> logger,
            IUnitOfWork unitOfWork,
            IDenetimKaydedici denetim)
        {
            _logger = logger;
            _unitOfWork = unitOfWork;
            _denetim = denetim;
        }

        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            // Pipeline bütün modüllerin istekleri için çalışır; bu transaction yalnız hakediş modülünün veritabanınadır.
            if (typeof(TRequest).Assembly != typeof(IProgressPaymentOutbox).Assembly)
            {
                return await next();
            }

            var isCommand = typeof(TRequest).GetInterfaces().Any(i =>
                i == typeof(ICommand) || (i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ICommand<>)));

            if (!isCommand)
            {
                return await next();
            }

            if (_unitOfWork.HasActiveTransaction)
            {
                return await next();
            }

            var requestName = typeof(TRequest).Name;

            try
            {
                await _unitOfWork.BeginTransactionAsync(cancellationToken);
                _logger.LogInformation("Transaction Başlatıldı: {RequestName}", requestName);

                var response = await next();

                await _denetim.KaydetAsync(request, response, cancellationToken);
                await _unitOfWork.CommitTransactionAsync(cancellationToken);
                _logger.LogInformation("Transaction Onaylandı (Commit): {RequestName}", requestName);

                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Transaction Sırasında Hata: {RequestName}. Transaction Geri Alınıyor (Rollback)...", requestName);
                await _unitOfWork.RollbackTransactionAsync(cancellationToken);

                throw;
            }
        }
    }
}
