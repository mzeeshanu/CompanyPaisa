using System.Net;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;

namespace CompanyPaisa.Archive.S3;

/// <summary>
/// Blobs as objects in a bucket. "Only if nothing is there yet" is decided by the store itself, as part of the write
/// (If-None-Match), so it holds between computers too; and an object only appears once it is complete.
/// </summary>
public sealed class S3BlobStore : IDeletableBlobStore, IDisposable
{
    private const int MaxAttempts = 5;
    private readonly AmazonS3Client _s3;
    private readonly string _bucket, _prefix;

    public S3BlobStore(S3BlobStoreOptions options)
    {
        _bucket = options.Bucket;
        _prefix = options.Prefix.Length == 0 ? "" : new ArchiveKey(options.Prefix.Trim('/')).Path + "/";
        _s3 = new AmazonS3Client(new BasicAWSCredentials(options.AccessKeyId, options.SecretAccessKey), new AmazonS3Config
        {
            ServiceURL = options.ServiceUrl,
            AuthenticationRegion = "auto",   // R2 has one region
            ForcePathStyle = true,
            // R2 doesn't take the checksums newer SDKs add by themselves. The signature already covers the body's hash.
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED
        });
    }

    public async Task<bool> TryAddAsync(string path, ReadOnlyMemory<byte> content, CancellationToken ct = default)
    {
        var key = Key(path);
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await _s3.PutObjectAsync(new PutObjectRequest
                {
                    BucketName = _bucket, Key = key, IfNoneMatch = "*",
                    InputStream = new MemoryStream(content.ToArray(), writable: false),
                    UseChunkEncoding = false   // R2 doesn't take a body signed in pieces
                }, ct);
                return true;
            }
            catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.PreconditionFailed)
            {
                return false;   // something is stored there; it stays
            }
            catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.Conflict && attempt < MaxAttempts)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(100 * attempt), ct);   // two writers at once: ask again who won
            }
        }
    }

    public async Task<byte[]?> ReadAsync(string path, CancellationToken ct = default)
    {
        try
        {
            using var response = await _s3.GetObjectAsync(_bucket, Key(path), ct);
            using var bytes = new MemoryStream();
            await response.ResponseStream.CopyToAsync(bytes, ct);
            return bytes.ToArray();
        }
        catch (AmazonS3Exception ex) when (IsMissingObject(ex))
        {
            return null;
        }
    }

    public bool Exists(string path)
    {
        try
        {
            Wait(_s3.GetObjectMetadataAsync(_bucket, Key(path)));
            return true;
        }
        catch (AmazonS3Exception ex) when (IsMissingObject(ex))
        {
            return false;
        }
    }

    public IEnumerable<string> List(string prefix = "")
    {
        var request = new ListObjectsV2Request { BucketName = _bucket, Prefix = _prefix + prefix };
        ListObjectsV2Response page;
        do
        {
            page = Wait(_s3.ListObjectsV2Async(request));
            foreach (var item in page.S3Objects ?? []) yield return item.Key[_prefix.Length..];
            request.ContinuationToken = page.NextContinuationToken;
        } while (page.IsTruncated == true);
    }

    public Task DeleteAsync(string path, CancellationToken ct = default) => _s3.DeleteObjectAsync(_bucket, Key(path), ct);

    public void Dispose() => _s3.Dispose();

    private string Key(string path) => _prefix + new ArchiveKey(path).Path;

    /// <summary>A wrong bucket name is also a 404, but a mistake to hear about, not a missing file. (A HEAD has no body to say which.)</summary>
    private static bool IsMissingObject(AmazonS3Exception ex) => ex.StatusCode == HttpStatusCode.NotFound && ex.ErrorCode != "NoSuchBucket";

    // The port is synchronous here, for the local disk; the hosts have no synchronization context to block.
    private static T Wait<T>(Task<T> task) => task.ConfigureAwait(false).GetAwaiter().GetResult();
}
