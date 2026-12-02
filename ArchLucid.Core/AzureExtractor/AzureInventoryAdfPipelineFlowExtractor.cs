using System.Text.Json;

namespace ArchLucid.Core.AzureExtractor;

/// <summary>
///     Extracts declared pipeline activity input/output dataset flows from sanitized ARM pipeline payloads.
/// </summary>
public static class AzureInventoryAdfPipelineFlowExtractor
{
    public const int DefaultMaxNestedPipelineDepth = 3;

    // ForEach, Until, IfCondition, and Switch nest child activities under typeProperties.
    // Eight levels covers those containers inside each other without following a hostile payload forever.
    private const int MaxNestedControlFlowDepth = 8;

    public static IReadOnlyList<AzureInventoryAdfPipelineFlowRow> ExtractFlows(
        string factoryResourceId,
        IReadOnlyList<JsonElement> pipelineResources,
        int maxNestedPipelineDepth = DefaultMaxNestedPipelineDepth,
        IReadOnlyList<AzureInventoryAdfDataflowRow>? dataflowRows = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(factoryResourceId);
        ArgumentNullException.ThrowIfNull(pipelineResources);

        if (maxNestedPipelineDepth < 0)
        {
            maxNestedPipelineDepth = 0;
        }

        Dictionary<string, JsonElement> pipelinesByName = BuildPipelineIndex(pipelineResources);
        Dictionary<string, AzureInventoryAdfDataflowRow> dataflowsByName = BuildDataflowIndex(factoryResourceId, dataflowRows);
        List<AzureInventoryAdfPipelineFlowRow> flows = [];
        HashSet<string> flowKeys = new(StringComparer.OrdinalIgnoreCase);

        foreach (JsonElement pipelineResource in pipelineResources)
        {
            if (!TryReadPipelineIdentity(pipelineResource, out string? pipelineResourceId, out string? pipelineName))
            {
                continue;
            }

            ExtractActivities(
                factoryResourceId,
                pipelineResourceId!,
                pipelineName!,
                pipelineResource,
                pipelinesByName,
                dataflowsByName,
                maxNestedPipelineDepth,
                [],
                flows,
                flowKeys);
        }

        return flows;
    }

    private static Dictionary<string, AzureInventoryAdfDataflowRow> BuildDataflowIndex(
        string factoryResourceId,
        IReadOnlyList<AzureInventoryAdfDataflowRow>? dataflowRows)
    {
        Dictionary<string, AzureInventoryAdfDataflowRow> dataflowsByName = new(StringComparer.OrdinalIgnoreCase);

        if (dataflowRows is null)
        {
            return dataflowsByName;
        }

        foreach (AzureInventoryAdfDataflowRow dataflowRow in dataflowRows)
        {
            if (!dataflowRow.FactoryResourceId.Equals(factoryResourceId, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            dataflowsByName[dataflowRow.DataflowName] = dataflowRow;
        }

        return dataflowsByName;
    }

    private static Dictionary<string, JsonElement> BuildPipelineIndex(IReadOnlyList<JsonElement> pipelineResources)
    {
        Dictionary<string, JsonElement> pipelinesByName = new(StringComparer.OrdinalIgnoreCase);

        foreach (JsonElement pipelineResource in pipelineResources)
        {
            string? pipelineName = TryReadString(pipelineResource, "name");

            if (string.IsNullOrWhiteSpace(pipelineName))
            {
                continue;
            }

            pipelinesByName[pipelineName.Trim()] = pipelineResource;
        }

        return pipelinesByName;
    }

    private static void ExtractActivities(
        string factoryResourceId,
        string pipelineResourceId,
        string pipelineName,
        JsonElement pipelineResource,
        IReadOnlyDictionary<string, JsonElement> pipelinesByName,
        IReadOnlyDictionary<string, AzureInventoryAdfDataflowRow> dataflowsByName,
        int remainingNestedDepth,
        HashSet<string> pipelineVisitStack,
        List<AzureInventoryAdfPipelineFlowRow> flows,
        HashSet<string> flowKeys)
    {
        if (!TryReadTopLevelActivities(pipelineResource, out JsonElement activitiesElement))
        {
            return;
        }

        WalkActivityArray(
            factoryResourceId,
            pipelineResourceId,
            pipelineName,
            activitiesElement,
            pipelinesByName,
            dataflowsByName,
            remainingNestedDepth,
            pipelineVisitStack,
            flows,
            flowKeys,
            MaxNestedControlFlowDepth);
    }

    private static bool TryReadTopLevelActivities(JsonElement pipelineResource, out JsonElement activitiesElement)
    {
        activitiesElement = default;

        if (!pipelineResource.TryGetProperty("properties", out JsonElement propertiesElement)
            || propertiesElement.ValueKind is not JsonValueKind.Object
            || !propertiesElement.TryGetProperty("activities", out activitiesElement)
            || activitiesElement.ValueKind is not JsonValueKind.Array)
        {
            return false;
        }

        return true;
    }

    private static void WalkActivityArray(
        string factoryResourceId,
        string pipelineResourceId,
        string pipelineName,
        JsonElement activitiesElement,
        IReadOnlyDictionary<string, JsonElement> pipelinesByName,
        IReadOnlyDictionary<string, AzureInventoryAdfDataflowRow> dataflowsByName,
        int remainingNestedDepth,
        HashSet<string> pipelineVisitStack,
        List<AzureInventoryAdfPipelineFlowRow> flows,
        HashSet<string> flowKeys,
        int remainingControlFlowDepth)
    {
        foreach (JsonElement activity in activitiesElement.EnumerateArray())
        {
            if (activity.ValueKind is not JsonValueKind.Object)
            {
                continue;
            }

            string? activityName = TryReadString(activity, "name");
            string? activityType = TryReadString(activity, "type");

            if (string.IsNullOrWhiteSpace(activityName) || string.IsNullOrWhiteSpace(activityType))
            {
                continue;
            }

            if (activityType.Equals("ExecutePipeline", StringComparison.OrdinalIgnoreCase))
            {
                TryExpandExecutePipeline(
                    factoryResourceId,
                    pipelineResourceId,
                    pipelineName,
                    activity,
                    pipelinesByName,
                    dataflowsByName,
                    remainingNestedDepth,
                    pipelineVisitStack,
                    flows,
                    flowKeys);

                continue;
            }

            if (activityType.Equals("ExecuteDataFlow", StringComparison.OrdinalIgnoreCase))
            {
                TryExpandExecuteDataFlow(
                    factoryResourceId,
                    pipelineResourceId,
                    pipelineName,
                    activityName,
                    activity,
                    dataflowsByName,
                    flows,
                    flowKeys);

                continue;
            }

            bool hasReadDatasetReference = AddDatasetReferences(
                factoryResourceId,
                pipelineResourceId,
                pipelineName,
                activityName,
                activityType,
                activity,
                "inputs",
                AzureInventoryAdfPipelineFlowDirection.Read,
                flows,
                flowKeys);

            if (!hasReadDatasetReference)
            {
                AddTypePropertyDatasetReference(
                    factoryResourceId,
                    pipelineResourceId,
                    pipelineName,
                    activityName,
                    activityType,
                    activity,
                    AzureInventoryAdfPipelineFlowDirection.Read,
                    "dataset",
                    flows,
                    flowKeys);

                AddTypePropertyDatasetReference(
                    factoryResourceId,
                    pipelineResourceId,
                    pipelineName,
                    activityName,
                    activityType,
                    activity,
                    AzureInventoryAdfPipelineFlowDirection.Read,
                    "source",
                    flows,
                    flowKeys);
            }

            bool hasWriteDatasetReference = AddDatasetReferences(
                factoryResourceId,
                pipelineResourceId,
                pipelineName,
                activityName,
                activityType,
                activity,
                "outputs",
                AzureInventoryAdfPipelineFlowDirection.Write,
                flows,
                flowKeys);

            if (!hasWriteDatasetReference)
            {
                AddTypePropertyDatasetReference(
                    factoryResourceId,
                    pipelineResourceId,
                    pipelineName,
                    activityName,
                    activityType,
                    activity,
                    AzureInventoryAdfPipelineFlowDirection.Write,
                    "sink",
                    flows,
                    flowKeys);
            }

            TryWalkNestedControlFlowActivities(
                factoryResourceId,
                pipelineResourceId,
                pipelineName,
                activity,
                pipelinesByName,
                dataflowsByName,
                remainingNestedDepth,
                pipelineVisitStack,
                flows,
                flowKeys,
                remainingControlFlowDepth);
        }
    }

    private static void TryWalkNestedControlFlowActivities(
        string factoryResourceId,
        string pipelineResourceId,
        string pipelineName,
        JsonElement activity,
        IReadOnlyDictionary<string, JsonElement> pipelinesByName,
        IReadOnlyDictionary<string, AzureInventoryAdfDataflowRow> dataflowsByName,
        int remainingNestedDepth,
        HashSet<string> pipelineVisitStack,
        List<AzureInventoryAdfPipelineFlowRow> flows,
        HashSet<string> flowKeys,
        int remainingControlFlowDepth)
    {
        if (remainingControlFlowDepth <= 0)
        {
            return;
        }

        if (!activity.TryGetProperty("typeProperties", out JsonElement typeProperties)
            || typeProperties.ValueKind is not JsonValueKind.Object)
        {
            return;
        }

        int childDepth = remainingControlFlowDepth - 1;
        WalkNamedActivityArray(
            factoryResourceId,
            pipelineResourceId,
            pipelineName,
            typeProperties,
            "activities",
            pipelinesByName,
            dataflowsByName,
            remainingNestedDepth,
            pipelineVisitStack,
            flows,
            flowKeys,
            childDepth);
        WalkNamedActivityArray(
            factoryResourceId,
            pipelineResourceId,
            pipelineName,
            typeProperties,
            "ifTrueActivities",
            pipelinesByName,
            dataflowsByName,
            remainingNestedDepth,
            pipelineVisitStack,
            flows,
            flowKeys,
            childDepth);
        WalkNamedActivityArray(
            factoryResourceId,
            pipelineResourceId,
            pipelineName,
            typeProperties,
            "ifFalseActivities",
            pipelinesByName,
            dataflowsByName,
            remainingNestedDepth,
            pipelineVisitStack,
            flows,
            flowKeys,
            childDepth);
        WalkNamedActivityArray(
            factoryResourceId,
            pipelineResourceId,
            pipelineName,
            typeProperties,
            "defaultActivities",
            pipelinesByName,
            dataflowsByName,
            remainingNestedDepth,
            pipelineVisitStack,
            flows,
            flowKeys,
            childDepth);

        if (!typeProperties.TryGetProperty("cases", out JsonElement cases)
            || cases.ValueKind is not JsonValueKind.Array)
        {
            return;
        }

        foreach (JsonElement switchCase in cases.EnumerateArray())
        {
            if (switchCase.ValueKind is not JsonValueKind.Object)
            {
                continue;
            }

            WalkNamedActivityArray(
                factoryResourceId,
                pipelineResourceId,
                pipelineName,
                switchCase,
                "activities",
                pipelinesByName,
                dataflowsByName,
                remainingNestedDepth,
                pipelineVisitStack,
                flows,
                flowKeys,
                childDepth);
        }
    }

    private static void WalkNamedActivityArray(
        string factoryResourceId,
        string pipelineResourceId,
        string pipelineName,
        JsonElement parent,
        string propertyName,
        IReadOnlyDictionary<string, JsonElement> pipelinesByName,
        IReadOnlyDictionary<string, AzureInventoryAdfDataflowRow> dataflowsByName,
        int remainingNestedDepth,
        HashSet<string> pipelineVisitStack,
        List<AzureInventoryAdfPipelineFlowRow> flows,
        HashSet<string> flowKeys,
        int remainingControlFlowDepth)
    {
        if (!parent.TryGetProperty(propertyName, out JsonElement nestedActivities)
            || nestedActivities.ValueKind is not JsonValueKind.Array)
        {
            return;
        }

        WalkActivityArray(
            factoryResourceId,
            pipelineResourceId,
            pipelineName,
            nestedActivities,
            pipelinesByName,
            dataflowsByName,
            remainingNestedDepth,
            pipelineVisitStack,
            flows,
            flowKeys,
            remainingControlFlowDepth);
    }

    private static void TryExpandExecutePipeline(
        string factoryResourceId,
        string pipelineResourceId,
        string pipelineName,
        JsonElement executePipelineActivity,
        IReadOnlyDictionary<string, JsonElement> pipelinesByName,
        IReadOnlyDictionary<string, AzureInventoryAdfDataflowRow> dataflowsByName,
        int remainingNestedDepth,
        HashSet<string> pipelineVisitStack,
        List<AzureInventoryAdfPipelineFlowRow> flows,
        HashSet<string> flowKeys)
    {
        if (remainingNestedDepth <= 0)
        {
            return;
        }

        if (!executePipelineActivity.TryGetProperty("typeProperties", out JsonElement typePropertiesElement)
            || typePropertiesElement.ValueKind is not JsonValueKind.Object
            || !typePropertiesElement.TryGetProperty("pipeline", out JsonElement nestedPipelineElement)
            || nestedPipelineElement.ValueKind is not JsonValueKind.Object)
        {
            return;
        }

        string? nestedPipelineName = TryReadString(nestedPipelineElement, "referenceName");

        if (!AzureInventoryAdfStaticReferenceValidator.IsStaticReferenceName(nestedPipelineName)
            || !pipelinesByName.TryGetValue(nestedPipelineName!.Trim(), out JsonElement nestedPipelineResource))
        {
            return;
        }

        if (!TryReadPipelineIdentity(nestedPipelineResource, out string? nestedPipelineResourceId, out _))
        {
            return;
        }

        if (!pipelineVisitStack.Add(nestedPipelineName!.Trim()))
        {
            return;
        }

        ExtractActivities(
            factoryResourceId,
            nestedPipelineResourceId!,
            nestedPipelineName!.Trim(),
            nestedPipelineResource,
            pipelinesByName,
            dataflowsByName,
            remainingNestedDepth - 1,
            pipelineVisitStack,
            flows,
            flowKeys);

        pipelineVisitStack.Remove(nestedPipelineName!.Trim());
    }

    private static void TryExpandExecuteDataFlow(
        string factoryResourceId,
        string pipelineResourceId,
        string pipelineName,
        string activityName,
        JsonElement executeDataFlowActivity,
        IReadOnlyDictionary<string, AzureInventoryAdfDataflowRow> dataflowsByName,
        List<AzureInventoryAdfPipelineFlowRow> flows,
        HashSet<string> flowKeys)
    {
        if (!executeDataFlowActivity.TryGetProperty("typeProperties", out JsonElement typePropertiesElement)
            || typePropertiesElement.ValueKind is not JsonValueKind.Object
            || !typePropertiesElement.TryGetProperty("dataFlow", out JsonElement dataFlowElement)
            || dataFlowElement.ValueKind is not JsonValueKind.Object)
        {
            return;
        }

        string? dataflowName = TryReadString(dataFlowElement, "referenceName");

        if (!AzureInventoryAdfStaticReferenceValidator.IsStaticReferenceName(dataflowName)
            || !dataflowsByName.TryGetValue(dataflowName!.Trim(), out AzureInventoryAdfDataflowRow? dataflowRow))
        {
            return;
        }

        foreach (string linkedServiceName in dataflowRow.SourceLinkedServiceNames)
        {
            AddSyntheticLinkedServiceFlow(
                factoryResourceId,
                pipelineResourceId,
                pipelineName,
                activityName,
                executeDataFlowActivity,
                linkedServiceName,
                AzureInventoryAdfPipelineFlowDirection.Read,
                flows,
                flowKeys);
        }

        foreach (string linkedServiceName in dataflowRow.SinkLinkedServiceNames)
        {
            AddSyntheticLinkedServiceFlow(
                factoryResourceId,
                pipelineResourceId,
                pipelineName,
                activityName,
                executeDataFlowActivity,
                linkedServiceName,
                AzureInventoryAdfPipelineFlowDirection.Write,
                flows,
                flowKeys);
        }
    }

    private static void AddSyntheticLinkedServiceFlow(
        string factoryResourceId,
        string pipelineResourceId,
        string pipelineName,
        string activityName,
        JsonElement activity,
        string linkedServiceName,
        string flowDirection,
        List<AzureInventoryAdfPipelineFlowRow> flows,
        HashSet<string> flowKeys)
    {
        string? rawActivityType = TryReadString(activity, "type");
        string activityType = rawActivityType is null
            ? "Activity type was not stored"
            : rawActivityType;
        string flowKey =
            $"{factoryResourceId}|{pipelineResourceId}|{activityName}|{flowDirection}|ls:{linkedServiceName}";

        if (!flowKeys.Add(flowKey))
        {
            return;
        }

        flows.Add(new AzureInventoryAdfPipelineFlowRow
        {
            FactoryResourceId = factoryResourceId.Trim(),
            PipelineResourceId = pipelineResourceId.Trim(),
            PipelineName = pipelineName.Trim(),
            ActivityName = activityName.Trim(),
            ActivityType = activityType.Trim(),
            FlowDirection = flowDirection,
            DatasetName = $"__linkedService:{linkedServiceName}",
            CollectionStatus = AzureInventoryAdfLinkedServiceCollectionStatus.Succeeded,
        });
    }

    private static bool AddDatasetReferences(
        string factoryResourceId,
        string pipelineResourceId,
        string pipelineName,
        string activityName,
        string activityType,
        JsonElement activity,
        string propertyName,
        string flowDirection,
        List<AzureInventoryAdfPipelineFlowRow> flows,
        HashSet<string> flowKeys)
    {
        if (!activity.TryGetProperty(propertyName, out JsonElement referencesElement)
            || referencesElement.ValueKind is not JsonValueKind.Array)
        {
            return false;
        }

        bool hasStaticReference = false;

        foreach (JsonElement reference in referencesElement.EnumerateArray())
        {
            if (reference.ValueKind is not JsonValueKind.Object)
            {
                continue;
            }

            if (reference.TryGetProperty("type", out JsonElement referenceTypeElement)
                && referenceTypeElement.ValueKind is JsonValueKind.String
                && referenceTypeElement.GetString()?.Contains("Expression", StringComparison.OrdinalIgnoreCase) == true)
            {
                continue;
            }

            // Keep a static DatasetReference even when it also carries parameters.
            // Parameter values can include folder paths or other secret-bearing strings;
            // the flow row only stores the dataset name.
            string? datasetName = TryReadString(reference, "referenceName");

            if (!AzureInventoryAdfStaticReferenceValidator.IsStaticReferenceName(datasetName))
            {
                continue;
            }

            // The presence of a valid declared reference suppresses fallback even if its flow was already emitted.
            hasStaticReference = true;
            string flowKey =
                $"{factoryResourceId}|{pipelineResourceId}|{activityName}|{flowDirection}|{datasetName}";

            if (!flowKeys.Add(flowKey))
            {
                continue;
            }

            flows.Add(new AzureInventoryAdfPipelineFlowRow
            {
                FactoryResourceId = factoryResourceId.Trim(),
                PipelineResourceId = pipelineResourceId.Trim(),
                PipelineName = pipelineName.Trim(),
                ActivityName = activityName.Trim(),
                ActivityType = activityType.Trim(),
                FlowDirection = flowDirection,
                DatasetName = datasetName!.Trim(),
                CollectionStatus = AzureInventoryAdfLinkedServiceCollectionStatus.Succeeded,
            });
        }

        return hasStaticReference;
    }

    private static void AddTypePropertyDatasetReference(
        string factoryResourceId,
        string pipelineResourceId,
        string pipelineName,
        string activityName,
        string activityType,
        JsonElement activity,
        string flowDirection,
        string propertyName,
        List<AzureInventoryAdfPipelineFlowRow> flows,
        HashSet<string> flowKeys)
    {
        if (!activity.TryGetProperty("typeProperties", out JsonElement typePropertiesElement)
            || typePropertiesElement.ValueKind is not JsonValueKind.Object
            || !typePropertiesElement.TryGetProperty(propertyName, out JsonElement propertyElement)
            || propertyElement.ValueKind is not JsonValueKind.Object)
        {
            return;
        }

        JsonElement datasetElement = propertyElement;
        if (propertyName is "source" or "sink")
        {
            if (!propertyElement.TryGetProperty("dataset", out datasetElement)
                || datasetElement.ValueKind is not JsonValueKind.Object)
            {
                return;
            }
        }

        if (datasetElement.TryGetProperty("type", out JsonElement typeElement)
            && typeElement.ValueKind is JsonValueKind.String
            && typeElement.GetString()?.Contains("Expression", StringComparison.OrdinalIgnoreCase) == true)
        {
            return;
        }

        string? datasetName = TryReadString(datasetElement, "referenceName");
        if (!AzureInventoryAdfStaticReferenceValidator.IsStaticReferenceName(datasetName))
        {
            return;
        }

        string flowKey =
            $"{factoryResourceId}|{pipelineResourceId}|{activityName}|{flowDirection}|{datasetName}";
        if (!flowKeys.Add(flowKey))
        {
            return;
        }

        flows.Add(new AzureInventoryAdfPipelineFlowRow
        {
            FactoryResourceId = factoryResourceId.Trim(),
            PipelineResourceId = pipelineResourceId.Trim(),
            PipelineName = pipelineName.Trim(),
            ActivityName = activityName.Trim(),
            ActivityType = activityType.Trim(),
            FlowDirection = flowDirection,
            DatasetName = datasetName!.Trim(),
            CollectionStatus = AzureInventoryAdfLinkedServiceCollectionStatus.Succeeded,
        });
    }

    private static bool TryReadPipelineIdentity(
        JsonElement pipelineResource,
        out string? pipelineResourceId,
        out string? pipelineName)
    {
        pipelineResourceId = TryReadString(pipelineResource, "id");
        pipelineName = TryReadString(pipelineResource, "name");

        return !string.IsNullOrWhiteSpace(pipelineResourceId) && !string.IsNullOrWhiteSpace(pipelineName);
    }

    private static string? TryReadString(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out JsonElement value))
        {
            return null;
        }

        return value.ValueKind is JsonValueKind.String ? value.GetString() : value.GetRawText().Trim('"');
    }
}
