using System.Security.Cryptography;
using AegisSmartOptimizer.Core.Contracts;

namespace AegisSmartOptimizer.Core.Updates;

public sealed class SecureUpdaterService
{
    public UpdatePlan BuildPlan(string currentVersion, string targetVersion, UpdateChannel channel, bool deltaAvailable, bool signatureVerified)
    {
        return new UpdatePlan(
            currentVersion,
            targetVersion,
            channel,
            deltaAvailable,
            VerificationRequired: !signatureVerified,
            RollbackAvailable: true,
            deltaAvailable
                ? "Delta update can be staged after manifest verification. Previous version remains available for rollback."
                : "Full update package required. Previous version remains available for rollback.");
    }

    public async Task<string> ComputeSha256Async(string path, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(path))
        {
            return string.Empty;
        }

        await using var stream = File.OpenRead(path);
        var hash = await SHA256.HashDataAsync(stream, cancellationToken);
        return Convert.ToHexString(hash);
    }

    public bool VerifyHash(string expectedSha256, string actualSha256)
    {
        return !string.IsNullOrWhiteSpace(expectedSha256)
            && expectedSha256.Equals(actualSha256, StringComparison.OrdinalIgnoreCase);
    }
}
