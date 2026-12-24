using System.ComponentModel.DataAnnotations;

namespace CompanyPaisa.Archive.S3;

/// <summary>Where the bucket is. The two keys are secrets: set as Railway variables, never in a settings file in git.</summary>
public sealed class S3BlobStoreOptions
{
    /// <summary>For R2: https://&lt;account id&gt;.r2.cloudflarestorage.com.</summary>
    [Required, Url] public string ServiceUrl { get; set; } = "";
    [Required] public string Bucket { get; set; } = "";
    /// <summary>Put before every path, so one bucket can hold several stores ("backups"). Empty: the whole bucket.</summary>
    public string Prefix { get; set; } = "";
    [Required] public string AccessKeyId { get; set; } = "";
    [Required] public string SecretAccessKey { get; set; } = "";
}
