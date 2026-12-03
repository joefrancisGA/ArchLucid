namespace ArchLucid.Application.Agents.Evidence;

/// <summary>Normalizes curated-evidence payload strings before persistence or promotion (TB-274).</summary>
internal static class ProposedEvidencePayloadNormalizer
{
    public static void NormalizeTextFields(ProposedEvidencePayload payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        payload.Type = NormalizeText(payload.Type);
        payload.Title = NormalizeText(payload.Title);
        payload.Description = NormalizeText(payload.Description);
        payload.Rationale = NormalizeText(payload.Rationale);
    }

    private static string NormalizeText(string value) =>
        ProposedEvidenceTextValidation.StripUnicodeFormatCharacters(value).Trim();
}
