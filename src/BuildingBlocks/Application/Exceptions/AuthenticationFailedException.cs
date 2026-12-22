namespace BuildingBlocks.Application.Exceptions
{
    /// <summary>Kimlik doğrulanamadı (HTTP 401).</summary>
    public class AuthenticationFailedException(string errorCode) : Exception(errorCode)
    {
        public string ErrorCode { get; } = errorCode;
    }
}
