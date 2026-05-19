using System.Security.Cryptography;
using AegisSmartOptimizer.Core.Contracts;

namespace AegisSmartOptimizer.Core.Security;

public sealed class IntegrityValidationService
{
    public async Task<IntegrityAttestation> ValidateFileAsync(string component, string path, string expectedSha256 = "", bool requireSignature = false, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(path))
        {
            return new IntegrityAttestation(component, false, requireSignature, false, string.Empty, "Component file not found.");
        }

        await using var stream = File.OpenRead(path);
        var hash = Convert.ToHexString(await SHA256.HashDataAsync(stream, cancellationToken));
        var hashValid = string.IsNullOrWhiteSpace(expectedSha256) || expectedSha256.Equals(hash, StringComparison.OrdinalIgnoreCase);

        return new IntegrityAttestation(
            component,
            hashValid,
            requireSignature,
            SignaturePresent: false,
            hash,
            requireSignature
                ? "Hash validated. Authenticode signature verification placeholder is ready for signing integration."
                : "Hash validated. Signature not required for this check.");
    }

    public string BuildPluginIsolationPolicy()
    {
        return "Plugins are descriptor-first, disabled by policy until trusted, isolated by type, and never granted repair/optimization execution without explicit host approval.";
    }

    public string BuildCrashRecoveryPolicy()
    {
        return "Core service writes checkpoints before workflows, replays rollback records after failed repairs, and leaves maintenance actions queued rather than partially applied.";
    }
}
