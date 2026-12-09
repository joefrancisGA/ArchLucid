using System.Text.Json;

using ArchLucid.ContextIngestion.Models;
using ArchLucid.Contracts.Architecture;

using Microsoft.Extensions.Logging;

namespace ArchLucid.ContextIngestion.Infrastructure;

public sealed partial class TerraformShowJsonInfrastructureDeclarationParser
{
    /// <summary>Builds an FND-141 provenance graph from pinned <c>terraform show -json</c> content (read-only, no inference from names).</summary>
    public DeploymentConfigurationProvenanceGraph BuildDeploymentProvenanceGraph(
        InfrastructureDeclarationReference declaration)
    {
        DeploymentConfigurationProvenanceGraph graph = new()
        {
            DeclarationId = declaration.DeclarationId ?? string.Empty,
            SourceFormat = declaration.Format?.Trim() ?? string.Empty,
        };

        if (string.IsNullOrWhiteSpace(declaration.Content))
        {
            graph.LineageGaps.Add("empty_declaration_content");

            return graph;
        }

        try
        {
            using JsonDocument doc = JsonDocument.Parse(declaration.Content);
            JsonElement root = doc.RootElement;

            if (!TryGetTerraformShowValuesRoot(root, out JsonElement values))
            {
                graph.LineageGaps.Add("missing_values_root");

                return graph;
            }

            string declarationNodeId = BuildDeclarationNodeId(declaration.DeclarationId);
            AddDeclarationNode(graph, declarationNodeId, declaration);

            if (!TryGetPropertyIgnoreCase(values, "root_module", out JsonElement rootModule)
                && !TryGetPropertyIgnoreCase(values, "rootModule", out rootModule))
            {
                graph.LineageGaps.Add("missing_root_module");

                return graph;
            }

            string rootModuleId = BuildModuleNodeId(moduleAddress: string.Empty);
            AddModuleNode(graph, rootModuleId, moduleAddress: string.Empty, parentModuleId: null);
            AddGovernedByEdge(graph, rootModuleId, declarationNodeId);

            WalkModuleContents(rootModule, rootModuleId, declarationNodeId, graph);
        }
        catch (JsonException ex)
        {
            logger.LogWarning(
                ex,
                "Failed to build deployment provenance for '{Name}' (DeclarationId={DeclarationId}).",
                declaration.Name,
                declaration.DeclarationId);

            graph.LineageGaps.Add("json_parse_failed");
        }

        return graph;
    }

    private static void WalkModuleContents(
        JsonElement module,
        string moduleId,
        string declarationNodeId,
        DeploymentConfigurationProvenanceGraph graph)
    {
        TryAddExplicitModuleConfiguredBy(module, moduleId, declarationNodeId, graph);

        string moduleAddress = ModuleAddressFromNodeId(moduleId);

        if (TryGetPropertyIgnoreCase(module, "resources", out JsonElement resources)
            && resources.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement res in resources.EnumerateArray())
            {
                TryAddResourceProvenance(res, moduleAddress, moduleId, declarationNodeId, graph);
            }
        }

        if ((!TryGetPropertyIgnoreCase(module, "child_modules", out JsonElement children)
                && !TryGetPropertyIgnoreCase(module, "childModules", out children))
            || children.ValueKind != JsonValueKind.Array)
        {
            return;
        }

        foreach (JsonElement child in children.EnumerateArray())
        {
            string childAddress = ResolveModuleAddress(child);
            string childModuleId = BuildModuleNodeId(childAddress);

            AddModuleNode(graph, childModuleId, childAddress, moduleId);
            AddDerivedFromEdge(graph, childModuleId, moduleId);
            AddGovernedByEdge(graph, childModuleId, declarationNodeId);
            WalkModuleContents(child, childModuleId, declarationNodeId, graph);
        }
    }

    private static string ModuleAddressFromNodeId(string moduleId)
    {
        const string prefix = "module:";

        if (moduleId.Equals("module:root", StringComparison.Ordinal))
        {
            return string.Empty;
        }

        if (moduleId.StartsWith(prefix, StringComparison.Ordinal))
        {
            return moduleId[prefix.Length..];
        }

        return string.Empty;
    }

    private static void TryAddResourceProvenance(
        JsonElement res,
        string moduleAddress,
        string moduleId,
        string declarationNodeId,
        DeploymentConfigurationProvenanceGraph graph)
    {
        if (IsDeposedTerraformResource(res))
        {
            // Deposed instances stay out of the default lineage spine; callers reconcile separately.
            return;
        }

        if (!TryGetResourceAddress(res, out string terraformAddress))
        {
            graph.LineageGaps.Add("resource_missing_address");

            return;
        }

        string resourceNodeId = BuildTerraformResourceNodeId(terraformAddress);
        AddTerraformResourceNode(graph, resourceNodeId, terraformAddress, res, moduleAddress);
        AddDeployedByEdge(graph, resourceNodeId, moduleId);
        AddGovernedByEdge(graph, resourceNodeId, declarationNodeId);

        TryAddObservedRuntimeLink(res, resourceNodeId, graph);
        TryAddExplicitDependsOnEdges(res, resourceNodeId, graph);
    }

    private static void TryAddObservedRuntimeLink(
        JsonElement res,
        string resourceNodeId,
        DeploymentConfigurationProvenanceGraph graph)
    {
        if (!TryGetPropertyIgnoreCase(res, "values", out JsonElement values)
            || values.ValueKind != JsonValueKind.Object)
        {
            graph.LineageGaps.Add($"observed_runtime_unknown:{resourceNodeId}");

            return;
        }

        if (!TryGetPropertyIgnoreCase(values, "id", out JsonElement idEl) || idEl.ValueKind != JsonValueKind.String)
        {
            graph.LineageGaps.Add($"observed_runtime_unknown:{resourceNodeId}");

            return;
        }

        string? armId = idEl.GetString();

        if (string.IsNullOrWhiteSpace(armId))
        {
            graph.LineageGaps.Add($"observed_runtime_unknown:{resourceNodeId}");

            return;
        }

        string observedId = BuildObservedRuntimeNodeId(armId);
        AddObservedRuntimeNode(graph, observedId, armId.Trim());
        AddObservedFromEdge(graph, observedId, resourceNodeId);
    }

    private static void TryAddExplicitDependsOnEdges(
        JsonElement res,
        string resourceNodeId,
        DeploymentConfigurationProvenanceGraph graph)
    {
        if (!TryGetPropertyIgnoreCase(res, "depends_on", out JsonElement dependsOn)
            && !TryGetPropertyIgnoreCase(res, "dependsOn", out dependsOn))
        {
            return;
        }

        if (dependsOn.ValueKind != JsonValueKind.Array)
        {
            return;
        }

        foreach (JsonElement dep in dependsOn.EnumerateArray())
        {
            if (dep.ValueKind != JsonValueKind.String)
            {
                continue;
            }

            string? address = dep.GetString();

            if (string.IsNullOrWhiteSpace(address))
            {
                continue;
            }

            string dependencyNodeId = BuildTerraformResourceNodeId(address.Trim());
            EnsureTerraformResourcePlaceholder(graph, dependencyNodeId, address.Trim());
            AddExplicitDependsOnEdge(graph, resourceNodeId, dependencyNodeId);
        }
    }

    private static void TryAddExplicitModuleConfiguredBy(
        JsonElement module,
        string moduleId,
        string declarationNodeId,
        DeploymentConfigurationProvenanceGraph graph)
    {
        if (!TryGetPropertyIgnoreCase(module, "module_source", out JsonElement sourceEl)
            && !TryGetPropertyIgnoreCase(module, "moduleSource", out sourceEl)
            && !TryGetPropertyIgnoreCase(module, "source", out sourceEl))
        {
            return;
        }

        if (sourceEl.ValueKind != JsonValueKind.String)
        {
            return;
        }

        string? source = sourceEl.GetString();

        if (string.IsNullOrWhiteSpace(source))
        {
            return;
        }

        ArchitectureLinkageEdge edge = new()
        {
            Id = BuildEdgeId(ArchitectureLinkageKinds.DeploymentConfiguration.Edges.ConfiguredBy, moduleId, declarationNodeId),
            Type = ArchitectureLinkageKinds.DeploymentConfiguration.Edges.ConfiguredBy,
            FromNodeId = moduleId,
            ToNodeId = declarationNodeId,
        };

        edge.Metadata["moduleSource"] = source.Trim();

        if (TryGetPropertyIgnoreCase(module, "module_version", out JsonElement versionEl)
            || TryGetPropertyIgnoreCase(module, "moduleVersion", out versionEl)
            || TryGetPropertyIgnoreCase(module, "version", out versionEl))
        {
            if (versionEl.ValueKind == JsonValueKind.String)
            {
                string? version = versionEl.GetString();

                if (!string.IsNullOrWhiteSpace(version))
                {
                    edge.Metadata["moduleVersion"] = version.Trim();
                }
            }
        }

        graph.Edges.Add(edge);
    }

    private static void AddDeclarationNode(
        DeploymentConfigurationProvenanceGraph graph,
        string nodeId,
        InfrastructureDeclarationReference declaration)
    {
        ArchitectureLinkageNode node = new()
        {
            Id = nodeId,
            Type = ArchitectureLinkageKinds.DeploymentConfiguration.Nodes.InfrastructureDeclaration,
            ReferenceId = declaration.DeclarationId ?? string.Empty,
            Name = declaration.Name ?? declaration.DeclarationId ?? "declaration",
        };

        node.Metadata["format"] = declaration.Format ?? string.Empty;

        graph.Nodes.Add(node);
    }

    private static void AddModuleNode(
        DeploymentConfigurationProvenanceGraph graph,
        string nodeId,
        string moduleAddress,
        string? parentModuleId)
    {
        ArchitectureLinkageNode node = new()
        {
            Id = nodeId,
            Type = ArchitectureLinkageKinds.DeploymentConfiguration.Nodes.TerraformModuleInstance,
            ReferenceId = moduleAddress,
            Name = string.IsNullOrEmpty(moduleAddress) ? "root_module" : moduleAddress,
        };

        if (parentModuleId is not null)
        {
            node.Metadata["parentModuleNodeId"] = parentModuleId;
        }

        graph.Nodes.Add(node);
    }

    private static void AddTerraformResourceNode(
        DeploymentConfigurationProvenanceGraph graph,
        string nodeId,
        string terraformAddress,
        JsonElement res,
        string moduleAddress)
    {
        ArchitectureLinkageNode node = new()
        {
            Id = nodeId,
            Type = ArchitectureLinkageKinds.DeploymentConfiguration.Nodes.TerraformResource,
            ReferenceId = terraformAddress,
            Name = terraformAddress,
        };

        node.Metadata["moduleAddress"] = moduleAddress;

        if (TryGetPropertyIgnoreCase(res, "type", out JsonElement typeEl) && typeEl.ValueKind == JsonValueKind.String)
        {
            string? tfType = typeEl.GetString();

            if (!string.IsNullOrWhiteSpace(tfType))
            {
                node.Metadata["terraformType"] = tfType.Trim();
            }
        }

        graph.Nodes.Add(node);
    }

    private static void EnsureTerraformResourcePlaceholder(
        DeploymentConfigurationProvenanceGraph graph,
        string nodeId,
        string terraformAddress)
    {
        if (graph.Nodes.Any(n => string.Equals(n.Id, nodeId, StringComparison.Ordinal)))
        {
            return;
        }

        graph.Nodes.Add(new ArchitectureLinkageNode
        {
            Id = nodeId,
            Type = ArchitectureLinkageKinds.DeploymentConfiguration.Nodes.TerraformResource,
            ReferenceId = terraformAddress,
            Name = terraformAddress,
            Metadata = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["placeholder"] = "depends_on_target_not_expanded",
            },
        });
    }

    private static void AddObservedRuntimeNode(
        DeploymentConfigurationProvenanceGraph graph,
        string nodeId,
        string armResourceId)
    {
        graph.Nodes.Add(new ArchitectureLinkageNode
        {
            Id = nodeId,
            Type = ArchitectureLinkageKinds.DeploymentConfiguration.Nodes.ObservedRuntimeResource,
            ReferenceId = armResourceId,
            Name = armResourceId,
        });
    }

    private static void AddGovernedByEdge(
        DeploymentConfigurationProvenanceGraph graph,
        string fromNodeId,
        string declarationNodeId)
    {
        graph.Edges.Add(new ArchitectureLinkageEdge
        {
            Id = BuildEdgeId(ArchitectureLinkageKinds.DeploymentConfiguration.Edges.GovernedBy, fromNodeId, declarationNodeId),
            Type = ArchitectureLinkageKinds.DeploymentConfiguration.Edges.GovernedBy,
            FromNodeId = fromNodeId,
            ToNodeId = declarationNodeId,
        });
    }

    private static void AddDerivedFromEdge(
        DeploymentConfigurationProvenanceGraph graph,
        string childModuleId,
        string parentModuleId)
    {
        graph.Edges.Add(new ArchitectureLinkageEdge
        {
            Id = BuildEdgeId(ArchitectureLinkageKinds.DeploymentConfiguration.Edges.DerivedFrom, childModuleId, parentModuleId),
            Type = ArchitectureLinkageKinds.DeploymentConfiguration.Edges.DerivedFrom,
            FromNodeId = childModuleId,
            ToNodeId = parentModuleId,
        });
    }

    private static void AddDeployedByEdge(
        DeploymentConfigurationProvenanceGraph graph,
        string resourceNodeId,
        string moduleId)
    {
        graph.Edges.Add(new ArchitectureLinkageEdge
        {
            Id = BuildEdgeId(ArchitectureLinkageKinds.DeploymentConfiguration.Edges.DeployedBy, resourceNodeId, moduleId),
            Type = ArchitectureLinkageKinds.DeploymentConfiguration.Edges.DeployedBy,
            FromNodeId = resourceNodeId,
            ToNodeId = moduleId,
        });
    }

    private static void AddObservedFromEdge(
        DeploymentConfigurationProvenanceGraph graph,
        string observedNodeId,
        string resourceNodeId)
    {
        graph.Edges.Add(new ArchitectureLinkageEdge
        {
            Id = BuildEdgeId(ArchitectureLinkageKinds.DeploymentConfiguration.Edges.ObservedFrom, observedNodeId, resourceNodeId),
            Type = ArchitectureLinkageKinds.DeploymentConfiguration.Edges.ObservedFrom,
            FromNodeId = observedNodeId,
            ToNodeId = resourceNodeId,
        });
    }

    private static void AddExplicitDependsOnEdge(
        DeploymentConfigurationProvenanceGraph graph,
        string resourceNodeId,
        string dependencyNodeId)
    {
        graph.Edges.Add(new ArchitectureLinkageEdge
        {
            Id = BuildEdgeId(
                ArchitectureLinkageKinds.DeploymentConfiguration.Edges.ExplicitDependsOn,
                resourceNodeId,
                dependencyNodeId),
            Type = ArchitectureLinkageKinds.DeploymentConfiguration.Edges.ExplicitDependsOn,
            FromNodeId = resourceNodeId,
            ToNodeId = dependencyNodeId,
        });
    }

    private static string BuildDeclarationNodeId(string? declarationId) =>
        $"decl:{(string.IsNullOrWhiteSpace(declarationId) ? "unknown" : declarationId.Trim())}";

    private static string BuildModuleNodeId(string moduleAddress) =>
        string.IsNullOrEmpty(moduleAddress)
            ? "module:root"
            : $"module:{moduleAddress.Trim().ToLowerInvariant()}";

    private static string BuildTerraformResourceNodeId(string terraformAddress) =>
        $"tfres:{terraformAddress.Trim().ToLowerInvariant()}";

    private static string BuildObservedRuntimeNodeId(string armResourceId) =>
        $"arm:{armResourceId.Trim().ToLowerInvariant()}";

    private static string BuildEdgeId(string edgeType, string fromNodeId, string toNodeId) =>
        $"{edgeType}:{fromNodeId}->{toNodeId}";
}