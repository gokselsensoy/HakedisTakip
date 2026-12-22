using MediatR;

namespace BuildingBlocks.Application.Messaging
{
    public interface ICachableQuery<out TResponse> : IRequest<TResponse>
    {
        string CacheKey { get; }
        TimeSpan CacheDuration { get; }
    }
}
