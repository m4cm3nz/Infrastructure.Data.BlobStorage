namespace Infrastructure.Data.BlobStorage
{
    public class Settings
    {
        public string ConnectionString { get; set; }
        public string  Container { get; set; }
        public bool UseDefaultAzureCredential { get; set; }
        public string UrlContainer { get; set; }

        /// <summary>
        /// Controls what <c>Download</c> and <c>DownloadContent</c> do when a download fails.
        /// <para>
        /// <c>false</c> (default): every exception is logged and the method returns <c>null</c>.
        /// A caller cannot tell a missing blob from a storage failure.
        /// </para>
        /// <para>
        /// <c>true</c>: the methods return <c>null</c> only when the blob (or its container) does not
        /// exist, without logging an error. Any other exception is logged once and rethrown unchanged.
        /// </para>
        /// The default is planned to change to <c>true</c> in v11.0.0.
        /// </summary>
        public bool ThrowOnDownloadError { get; set; }
    }
}
