using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

using ArchLucid.Contracts.Findings;

namespace ArchLucid.Decisioning.Findings;

/// <summary>AS-060: score + hash inputs for overlay persistence without mutating sealed finding prose.</summary>
public static class FindingSemanticSupportBandOverlayScoring
{
    public static FindingSemanticSupportBandOverlayScoreResult ScoreFinding(
        Finding finding,
        string? scorerVersion = null)
    {
        ArgumentNullException.ThrowIfNull(finding);

        string findingMessage = FindingSemanticSupportBandClaimMessageResolver.Resolve(finding);
        IReadOnlyList<string> citationExcerpts = BuildCitationExcerpts(finding);

        FindingSemanticSupportBand band = finding.SemanticSupportBand
            ?? FindingSemanticSupportBandScorer.Score(findingMessage, citationExcerpts);

        // Reuse explicit or stored versions only with an assigned band. When this call
        // calculates a new band, it uses today's heuristic. Legacy unversioned bands stay on v1.
        string version;
        if (finding.SemanticSupportBand is null)
            version = FindingSemanticSupportBandScorerVersions.As057QuoteOverlapV2;
        else if (!string.IsNullOrWhiteSpace(scorerVersion))
            version = scorerVersion.Trim();
        else
            version = string.IsNullOrWhiteSpace(finding.SemanticSupportBandScorerVersion)
                ? FindingSemanticSupportBandScorerVersions.As057QuoteOverlapV1
                : finding.SemanticSupportBandScorerVersion.Trim();

        string? evidenceHash = TryHashCitationExcerpts(citationExcerpts, version);

        return new FindingSemanticSupportBandOverlayScoreResult(
            band,
            version,
            evidenceHash);
    }

    private static IReadOnlyList<string> BuildCitationExcerpts(Finding finding)
    {
        if (finding.EvidenceRefs.Count == 0)
            return [];

        return finding.EvidenceRefs
            .Where(static reference => !string.IsNullOrWhiteSpace(reference))
            .Select(static reference => reference.Trim())
            .ToList();
    }

    private static string? TryHashCitationExcerpts(IReadOnlyList<string> citationExcerpts, string version)
    {
        if (citationExcerpts.Count == 0)
            return null;

        if (string.Equals(version, FindingSemanticSupportBandScorerVersions.As057QuoteOverlapV2, StringComparison.Ordinal))
            return HashFramedCitationExcerpts(citationExcerpts);

        // Earlier scorer stamps keep their original digest encoding.
        StringBuilder builder = new();

        for (int i = 0; i < citationExcerpts.Count; i++)
        {
            if (i > 0)
                builder.Append('\n');

            builder.Append(citationExcerpts[i]);
        }

        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString()));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static string HashFramedCitationExcerpts(IReadOnlyList<string> citationExcerpts)
    {
        using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData("ArchLucid.as057.citation-excerpts.v2\0"u8);
        Span<byte> frame = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32BigEndian(frame, citationExcerpts.Count);
        hash.AppendData(frame);

        foreach (string excerpt in citationExcerpts)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(excerpt);
            BinaryPrimitives.WriteInt32BigEndian(frame, bytes.Length);
            hash.AppendData(frame);
            hash.AppendData(bytes);
        }

        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }
}

public sealed record FindingSemanticSupportBandOverlayScoreResult(
    FindingSemanticSupportBand Band,
    string ScorerVersion,
    string? EvidenceExcerptHashSha256);
