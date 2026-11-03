namespace Geekhub.Backend.Domain.Adapters
{
    public interface IMinioAdapter
    {
        Task UploadAsync(string objectKey, Stream content, long size, string contentType, CancellationToken cancellationToken = default);
        Task RemoveAsync(string objectKey, CancellationToken cancellationToken = default);
        Task<string> GetPresignedUrlAsync(string objectKey, TimeSpan expiration);
    }
}
