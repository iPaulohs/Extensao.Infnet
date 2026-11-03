namespace Microsoft.Extensions.DependencyInjection
{
    public class MinIoAdapterOptions
    {
        public string Endpoint { get; set; } = string.Empty;
        public string AccessKey { get; set; } = string.Empty;
        public string SecretKey { get; set; } = string.Empty;
        public string BucketName { get; set; } = "geekhub";
        public bool UseSSL { get; set; } = false;
    }
}
