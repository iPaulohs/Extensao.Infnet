using Geekhub.Backend.Domain.Adapters;
using Microsoft.Extensions.DependencyInjection;
using Minio;
using Minio.DataModel.Args;

namespace Geekhub.Backend.Infrastructure.MinIoAdapter;

public class MinioAdapter(IMinioClient client, MinIoAdapterOptions options) : IMinioAdapter
{
    public async Task UploadAsync(string objectKey, Stream content, long size, string contentType, CancellationToken cancellationToken = default)
    {
        var bucketExists = await client.BucketExistsAsync(
            new BucketExistsArgs().WithBucket(options.BucketName), cancellationToken);

        if (!bucketExists)
        {
            await client.MakeBucketAsync(
                new MakeBucketArgs().WithBucket(options.BucketName), cancellationToken);
        }

        await client.PutObjectAsync(new PutObjectArgs()
            .WithBucket(options.BucketName)
            .WithObject(objectKey)
            .WithStreamData(content)
            .WithObjectSize(size)
            .WithContentType(contentType), cancellationToken);
    }

    public async Task RemoveAsync(string objectKey, CancellationToken cancellationToken = default)
    {
        await client.RemoveObjectAsync(new RemoveObjectArgs()
            .WithBucket(options.BucketName)
            .WithObject(objectKey), cancellationToken);
    }

    public async Task<string> GetPresignedUrlAsync(string objectKey, TimeSpan expiration)
    {
        return await client.PresignedGetObjectAsync(new PresignedGetObjectArgs()
            .WithBucket(options.BucketName)
            .WithObject(objectKey)
            .WithExpiry((int)expiration.TotalSeconds));
    }
}
