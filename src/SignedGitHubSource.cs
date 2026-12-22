using System;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Velopack;
using Velopack.Logging;
using Velopack.Sources;

namespace Lilac
{
    // Fetch a single signed envelope so a new publication can never split the
    // feed from its signature. Direct asset links do not require a GitHub account.
    internal sealed class SignedGitHubSource : IUpdateSource
    {
        internal const string Project = "https://github.com/CaoWenzhao/MissGPT";
        internal const string Latest = Project + "/releases/latest";
        internal const string Manifest = Latest + "/download/update.json";
        private static readonly HttpClient Client = MakeClient();
        private readonly Func<Task<string>> getEnvelope;
        private readonly Func<VelopackAsset, IUpdateSource> getPackageSource;

        internal SignedGitHubSource() : this(
            () => Client.GetStringAsync(Manifest),
            asset => new SimpleWebSource(Project + "/releases/download/v" + asset.Version + "/", timeout: 180))
        {
        }

        // Dependency injection for the offline update tests. No URL overrides in
        // command-line arguments, external configuration or desktop shortcuts.
        internal SignedGitHubSource(Func<Task<string>> fetch, Func<VelopackAsset, IUpdateSource> packages)
        {
            getEnvelope = fetch;
            getPackageSource = packages;
        }

        private static HttpClient MakeClient()
        {
            var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20), MaxResponseContentBufferSize = 512 * 1024 };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("MissGPT/2");
            client.DefaultRequestHeaders.CacheControl = new System.Net.Http.Headers.CacheControlHeaderValue { NoCache = true };
            return client;
        }

        private sealed class Envelope
        {
            public string Payload
            {
                get; set;
            }
            public string Signature
            {
                get; set;
            }
        }

        internal static VelopackAssetFeed Verify(string json)
        {
            if (string.IsNullOrWhiteSpace(json) || json.Length > 512 * 1024)
                throw new InvalidDataException("版本清单不完整。");

            var envelope = JsonConvert.DeserializeObject<Envelope>(json, new JsonSerializerSettings { MaxDepth = 4 });
            if (string.IsNullOrEmpty(envelope?.Payload) || string.IsNullOrEmpty(envelope.Signature))
                throw new InvalidDataException("缺少发布签名。");

            byte[] payload = Convert.FromBase64String(envelope.Payload);
            byte[] signature = Convert.FromBase64String(envelope.Signature);
            using (var key = new StreamReader(Desk.Read("update-public.xml"), Encoding.UTF8))
            using (var rsa = new RSACryptoServiceProvider(new CspParameters(24) { Flags = CspProviderFlags.CreateEphemeralKey }))
            {
                rsa.FromXmlString(key.ReadToEnd());
                if (!rsa.VerifyData(payload, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
                    throw new CryptographicException("更新签名不匹配。");
            }

            var feed = VelopackAssetFeed.FromJson(Encoding.UTF8.GetString(payload));
            if (feed?.Assets == null || feed.Assets.Length != 1)
                throw new InvalidDataException("版本数量不正确。");
            Validate(feed.Assets[0]);
            return feed;
        }

        private static void Validate(VelopackAsset asset)
        {
            if (asset?.Version == null || asset.PackageId != "MissGPT" || asset.Type != VelopackAssetType.Full ||
                !Regex.IsMatch(asset.Version.ToString(), @"\A\d+\.\d+\.\d+\z") ||
                asset.FileName != "MissGPT-" + asset.Version + "-full.nupkg" ||
                asset.Size <= 0 || asset.Size > 128 * 1024 * 1024 ||
                !Regex.IsMatch(asset.SHA256 ?? "", @"\A[0-9a-fA-F]{64}\z"))
                throw new InvalidDataException("更新包的名称、版本或摘要不符合要求。");
        }

        public async Task<VelopackAssetFeed> GetReleaseFeed(IVelopackLogger logger, string appId,
            string channel, Guid? stagedUserId, VelopackAsset latestLocalRelease)
        {
            return Verify(await getEnvelope().ConfigureAwait(false));
        }

        public async Task DownloadReleaseEntry(IVelopackLogger logger, VelopackAsset asset, string destination,
            Action<int> progress, CancellationToken cancellationToken)
        {
            Validate(asset);
            await getPackageSource(asset).DownloadReleaseEntry(logger, asset, destination, progress, cancellationToken)
                .ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            using (var file = File.OpenRead(destination))
            using (var sha = SHA256.Create())
            {
                if (file.Length != asset.Size || !string.Equals(asset.SHA256,
                    BitConverter.ToString(sha.ComputeHash(file)).Replace("-", ""), StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("下载的文件未通过校验。");
            }
        }
    }
}
