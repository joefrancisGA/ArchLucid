using System.Text.Json;

using ArchLucid.Core.Text;

namespace ArchLucid.Core.AzureExtractor;

/// <summary>
///     Parses normalized <c>messaging-associations.json</c> companion rows (AX-DE-13).
/// </summary>
public static class AzureInventoryMessagingAssociationParser
{
    private const int MaxIdentifierLength = 512;

    private const int MaxNameLength = 260;

    public static bool TryParse(JsonElement element, out AzureInventoryMessagingAssociationRow? row, out string? errorMessage)
    {
        row = null;
        errorMessage = null;

        if (element.ValueKind is not JsonValueKind.Object)
        {
            errorMessage = "Messaging association row must be a JSON object.";

            return false;
        }

        string? parentResourceId = TryReadBoundedString(element, "parentResourceId", MaxIdentifierLength);
        string? childResourceId = TryReadBoundedString(element, "childResourceId", MaxIdentifierLength);
        string? childName = TryReadBoundedString(element, "childName", MaxNameLength);
        string? childType = TryReadBoundedString(element, "childType", MaxNameLength);
        string? associationType = TryReadBoundedString(element, "associationType", MaxNameLength);
        string? collectionStatus = TryReadBoundedString(element, "collectionStatus", MaxNameLength);

        if (string.IsNullOrWhiteSpace(parentResourceId)
            || string.IsNullOrWhiteSpace(childResourceId)
            || string.IsNullOrWhiteSpace(childName)
            || string.IsNullOrWhiteSpace(childType)
            || string.IsNullOrWhiteSpace(collectionStatus))
        {
            errorMessage = "parentResourceId, childResourceId, childName, childType, and collectionStatus are required.";

            return false;
        }

        if (!AzureInventoryAdfLinkedServiceCollectionStatus.IsValid(collectionStatus))
        {
            errorMessage = $"Unsupported collectionStatus '{collectionStatus}'.";

            return false;
        }

        row = new AzureInventoryMessagingAssociationRow
        {
            ParentResourceId = parentResourceId.Trim(),
            ChildResourceId = childResourceId.Trim(),
            ChildName = childName.Trim(),
            ChildType = childType.Trim(),
            AssociationType = string.IsNullOrWhiteSpace(associationType)
                ? AzureInventoryMessagingAssociationTypes.MessagingChild
                : associationType.Trim(),
            CaptureStorageAccountId = TryReadBoundedString(element, "captureStorageAccountId", MaxIdentifierLength),
            ForwardToName = TryReadBoundedString(element, "forwardToName", MaxNameLength),
            ForwardDeadLetteredMessagesToName = TryReadBoundedString(
                element,
                "forwardDeadLetteredMessagesToName",
                MaxNameLength),
            CollectionStatus = collectionStatus.Trim(),
            WarningCode = TryReadBoundedString(element, "warningCode", MaxNameLength),
        };

        return true;
    }

    private static string? TryReadBoundedString(JsonElement element, string propertyName, int maxLength)
    {
        string? value = TryReadString(element, propertyName);

        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string trimmed = value.Trim();

        if (trimmed.Length > maxLength)
        {
            trimmed = UnicodeTextBoundary.ScalarPrefix(trimmed, maxLength);
        }

        return trimmed;
    }

    private static string? TryReadString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out JsonElement value)
            || value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            return null;
        }

        return AzureInventoryArmNestedObjectPropertyReader.TryReadScalarString(value);
    }
}
