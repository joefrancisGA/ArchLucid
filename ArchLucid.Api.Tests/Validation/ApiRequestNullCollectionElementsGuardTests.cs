using System.Collections.Concurrent;
using System.Reflection;
using System.Text.Json;

using ArchLucid.Api.Controllers.Authority;
using ArchLucid.Api.Controllers.OperationalSecurity;
using ArchLucid.Api.Models;
using ArchLucid.Api.Models.Coverage;
using ArchLucid.Api.Validation;
using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.Configuration.Summary;

using FluentAssertions;

using Microsoft.AspNetCore.Mvc;

namespace ArchLucid.Api.Tests.Validation;

[Trait("Category", "Unit")]
[Trait("Suite", "Api")]
public sealed class ApiRequestNullCollectionElementsGuardTests
{
    [Fact]
    public void ContainsNullCollectionElement_returns_false_for_null_root()
    {
        ApiRequestNullCollectionElementsGuard.ContainsNullCollectionElement(null).Should().BeFalse();
    }

    [Fact]
    public void ContainsNullCollectionElement_returns_false_for_empty_entries()
    {
        PutRunCoverageAcknowledgementRequest request = new() { Entries = [] };

        ApiRequestNullCollectionElementsGuard.ContainsNullCollectionElement(request).Should().BeFalse();
    }

    [Fact]
    public void ContainsNullCollectionElement_returns_true_for_null_entry_element()
    {
        PutRunCoverageAcknowledgementRequest request = new()
        {
            Entries = new RunCoverageAcknowledgementEntryRequest[] { null! },
        };

        ApiRequestNullCollectionElementsGuard.ContainsNullCollectionElement(request).Should().BeTrue();
    }

    [Theory]
    [InlineData("""{"sourceTexts":[null,{"content":"diagram"}],"sourceTextsContainedNullElements":false}""", true)]
    [InlineData("""{"sourceTexts":[null]}""", true)]
    [InlineData("""{"sourceTexts":[{"content":"diagram"}],"sourceTextsContainedNullElements":true}""", false)]
    [InlineData("""{"sourceTexts":null}""", false)]
    [InlineData("{}", false)]
    public void ContainsNullCollectionElement_checks_closed_loop_source_entries_before_normalization(
        string json, bool expected)
    {
        ClosedLoopReasoningRequest request =
            JsonSerializer.Deserialize<ClosedLoopReasoningRequest>(json, ContractJson.CamelCaseCompact)!;

        request.SourceTexts.Should().NotContainNulls();
        ApiRequestNullCollectionElementsGuard.ContainsNullCollectionElement(request).Should().Be(expected);
    }

    [Fact]
    public void ContainsNullCollectionElement_ignores_byte_arrays()
    {
        byte[] payload = [0x01, 0x00];

        ApiRequestNullCollectionElementsGuard.ContainsNullCollectionElement(payload).Should().BeFalse();
    }

    [Fact]
    public void ContainsNullCollectionElement_allows_null_elements_when_property_annotated_nullable()
    {
        NullableStringListRequest request = new()
        {
            Tags = new List<string?> { "ok", null },
        };

        ApiRequestNullCollectionElementsGuard.ContainsNullCollectionElement(request).Should().BeFalse();
    }

    [Fact]
    public void ContainsNullCollectionElement_rejects_null_elements_when_property_annotated_non_nullable()
    {
        NonNullableStringListRequest request = new()
        {
            Tags = new List<string> { "ok", null! },
        };

        ApiRequestNullCollectionElementsGuard.ContainsNullCollectionElement(request).Should().BeTrue();
    }

    [Fact]
    public void ContainsNullCollectionElement_allows_null_elements_in_nullable_value_type_array()
    {
        NullableIntArrayRequest request = new()
        {
            Values = new int?[] { 1, null },
        };

        ApiRequestNullCollectionElementsGuard.ContainsNullCollectionElement(request).Should().BeFalse();
    }

    [Fact]
    public void ContainsNullCollectionElement_returns_true_for_null_non_nullable_collection_property()
    {
        WorkspaceAllowedEngineSetUpdateRequest request = new()
        {
            AllowedAliasIds = null!,
            DefaultAliasId = "gpt-4",
        };

        ApiRequestNullCollectionElementsGuard.ContainsNullCollectionElement(request).Should().BeTrue();
    }

    [Fact]
    public void ContainsNullCollectionElement_allows_null_nullable_collection_property()
    {
        NullableCollectionPropertyRequest request = new()
        {
            Tags = null,
        };

        ApiRequestNullCollectionElementsGuard.ContainsNullCollectionElement(request).Should().BeFalse();
    }

    [Fact]
    public void ContainsNullCollectionElement_returns_true_for_null_dictionary_value_on_non_nullable_value_type()
    {
        PolicyPackDryRunRequest request = new();
        request.ProposedThresholds["threshold"] = null!;

        ApiRequestNullCollectionElementsGuard.ContainsNullCollectionElement(request).Should().BeTrue();
    }

    [Fact]
    public void ContainsNullCollectionElement_allows_null_dictionary_value_when_value_type_is_nullable()
    {
        NullableDictionaryValueRequest request = new()
        {
            Metadata = new Dictionary<string, string?> { ["k"] = null },
        };

        ApiRequestNullCollectionElementsGuard.ContainsNullCollectionElement(request).Should().BeFalse();
    }

    [Fact]
    public void ContainsNullCollectionElement_returns_true_for_null_metadata_dictionary_on_operational_security_ingest_item()
    {
        OperationalSecurityFindingIngestRequest request = new()
        {
            Items =
            [
                new OperationalSecurityFindingIngestRequestItem
                {
                    Metadata = null!,
                },
            ],
        };

        ApiRequestNullCollectionElementsGuard.ContainsNullCollectionElement(request).Should().BeTrue();
    }

    [Fact]
    public void ContainsNullCollectionElement_allows_null_dictionary_values_on_operational_security_ingest_item_metadata()
    {
        OperationalSecurityFindingIngestRequest request = new()
        {
            Items =
            [
                new OperationalSecurityFindingIngestRequestItem
                {
                    Metadata = new Dictionary<string, string?>(StringComparer.Ordinal) { ["k"] = null },
                },
            ],
        };

        ApiRequestNullCollectionElementsGuard.ContainsNullCollectionElement(request).Should().BeFalse();
    }

    [Fact]
    public void ContainsNullCollectionElement_rejects_null_elements_when_calls_overlap()
    {
        PutRunCoverageAcknowledgementRequest invalidCoverage = new()
        {
            Entries = new RunCoverageAcknowledgementEntryRequest[] { null! },
        };

        OperationalSecurityFindingIngestRequest invalidIngest = new()
        {
            Items =
            [
                new OperationalSecurityFindingIngestRequestItem
                {
                    Metadata = null!,
                },
            ],
        };

        ParallelOptions parallelOptions = new() { MaxDegreeOfParallelism = 8 };
        Exception? caught = null;

        Parallel.For(
            0,
            256,
            parallelOptions,
            _ =>
            {
                try
                {
                    bool coverageInvalid =
                        ApiRequestNullCollectionElementsGuard.ContainsNullCollectionElement(invalidCoverage);

                    bool ingestInvalid =
                        ApiRequestNullCollectionElementsGuard.ContainsNullCollectionElement(invalidIngest);

                    coverageInvalid.Should().BeTrue();
                    ingestInvalid.Should().BeTrue();
                }
                catch (Exception ex)
                {
                    Interlocked.CompareExchange(ref caught, ex, null);
                }
            });

        caught.Should().BeNull();
    }

    [Fact]
    public void ContainsNullCollectionElement_returns_true_for_null_element_in_root_batch_request_list()
    {
        IReadOnlyList<ArchitectureRequest> requests = new List<ArchitectureRequest> { null! };

        MethodInfo batchMethod = typeof(RunsController).GetMethod(
            nameof(RunsController.CreateRunBatch),
            BindingFlags.Instance | BindingFlags.Public)
            ?? throw new InvalidOperationException(nameof(RunsController.CreateRunBatch));

        ParameterInfo bodyParameter = batchMethod.GetParameters().Single(static parameter =>
            parameter.GetCustomAttribute<FromBodyAttribute>() is not null);

        ApiRequestNullCollectionElementsGuard.ContainsNullCollectionElement(requests, bodyParameter).Should().BeTrue();
    }

    [Fact]
    public void ContainsNullCollectionElement_returns_true_for_null_element_in_root_batch_list_without_body_parameter()
    {
        IReadOnlyList<ArchitectureRequest> requests = new List<ArchitectureRequest> { null! };

        ApiRequestNullCollectionElementsGuard.ContainsNullCollectionElement(requests).Should().BeTrue();
    }

    [Fact]
    public void ContainsNullCollectionElement_returns_true_for_null_element_in_root_hashset_without_body_parameter()
    {
        HashSet<string> ids = new(StringComparer.Ordinal) { null! };

        ApiRequestNullCollectionElementsGuard.ContainsNullCollectionElement(ids).Should().BeTrue();
    }

    [Fact]
    public void ContainsNullCollectionElement_returns_true_for_null_element_in_root_queue_without_body_parameter()
    {
        Queue<string> queue = new();
        queue.Enqueue(null!);

        ApiRequestNullCollectionElementsGuard.ContainsNullCollectionElement(queue).Should().BeTrue();
    }

    [Fact]
    public void ContainsNullCollectionElement_returns_true_for_null_element_in_root_linked_list_without_body_parameter()
    {
        LinkedList<string> linked = new();
        linked.AddLast((string)null!);

        ApiRequestNullCollectionElementsGuard.ContainsNullCollectionElement(linked).Should().BeTrue();
    }

    [Fact]
    public void ContainsNullCollectionElement_returns_true_for_null_element_in_root_concurrent_bag_without_body_parameter()
    {
        ConcurrentBag<string> bag = new();
        bag.Add(null!);

        ApiRequestNullCollectionElementsGuard.ContainsNullCollectionElement(bag).Should().BeTrue();
    }

    [Fact]
    public void ContainsNullCollectionElement_returns_true_for_null_element_in_root_concurrent_queue_without_body_parameter()
    {
        ConcurrentQueue<string> queue = new();
        queue.Enqueue(null!);

        ApiRequestNullCollectionElementsGuard.ContainsNullCollectionElement(queue).Should().BeTrue();
    }

    [Fact]
    public void ContainsNullCollectionElement_returns_true_for_null_element_in_root_blocking_collection_without_body_parameter()
    {
        BlockingCollection<string> blocking = new();
        blocking.Add(null!);

        ApiRequestNullCollectionElementsGuard.ContainsNullCollectionElement(blocking).Should().BeTrue();
    }

    [Fact]
    public void ContainsNullCollectionElement_returns_true_for_null_element_in_root_concurrent_stack_without_body_parameter()
    {
        ConcurrentStack<string> stack = new();
        stack.Push(null!);

        ApiRequestNullCollectionElementsGuard.ContainsNullCollectionElement(stack).Should().BeTrue();
    }

    [Fact]
    public void ContainsNullCollectionElement_returns_true_for_null_element_in_observable_collection_property()
    {
        ObservableCollectionRequest request = new()
        {
            Tags = new System.Collections.ObjectModel.ObservableCollection<string> { "ok", null! },
        };

        ApiRequestNullCollectionElementsGuard.ContainsNullCollectionElement(request).Should().BeTrue();
    }

    [Fact]
    public void ContainsNullCollectionElement_returns_true_for_null_element_in_readonly_collection_property()
    {
        ReadOnlyCollectionRequest request = new()
        {
            Tags = new System.Collections.ObjectModel.ReadOnlyCollection<string>(new List<string> { "ok", null! }),
        };

        ApiRequestNullCollectionElementsGuard.ContainsNullCollectionElement(request).Should().BeTrue();
    }

    [Fact]
    public void ContainsNullCollectionElement_returns_true_for_null_element_in_root_batch_array_with_body_parameter()
    {
        ArchitectureRequest?[] requests = [null];

        MethodInfo batchMethod = typeof(RunsController).GetMethod(
            nameof(RunsController.CreateRunBatch),
            BindingFlags.Instance | BindingFlags.Public)
            ?? throw new InvalidOperationException(nameof(RunsController.CreateRunBatch));

        ParameterInfo bodyParameter = batchMethod.GetParameters().Single(static parameter =>
            parameter.GetCustomAttribute<FromBodyAttribute>() is not null);

        ApiRequestNullCollectionElementsGuard.ContainsNullCollectionElement(requests, bodyParameter).Should().BeTrue();
    }

    [Fact]
    public void ContainsNullCollectionElement_returns_false_for_valid_root_batch_request_list_without_body_parameter()
    {
        IReadOnlyList<ArchitectureRequest> requests = [new ArchitectureRequest { Description = new string('x', 32) }];

        ApiRequestNullCollectionElementsGuard.ContainsNullCollectionElement(requests).Should().BeFalse();
    }

    [Fact]
    public void ContainsNullCollectionElement_returns_true_for_null_string_in_nested_list_collection()
    {
        NestedStringListRequest request = new()
        {
            Buckets = [new List<string> { "ok", null! }],
        };

        ApiRequestNullCollectionElementsGuard.ContainsNullCollectionElement(request).Should().BeTrue();
    }

    private sealed class NestedStringListRequest
    {
        public List<List<string>> Buckets { get; set; } = [];
    }

    private sealed class ReadOnlyCollectionRequest
    {
        public System.Collections.ObjectModel.ReadOnlyCollection<string> Tags { get; set; } =
            new(Array.Empty<string>());
    }

    private sealed class ObservableCollectionRequest
    {
        public System.Collections.ObjectModel.ObservableCollection<string> Tags { get; set; } = [];
    }

    private sealed class NullableStringListRequest
    {
        public List<string?> Tags { get; set; } = [];
    }

    private sealed class NonNullableStringListRequest
    {
        public List<string> Tags { get; set; } = [];
    }

    private sealed class NullableIntArrayRequest
    {
        public int?[] Values { get; set; } = [];
    }

    private sealed class NullableCollectionPropertyRequest
    {
        public List<string>? Tags { get; set; }
    }

    private sealed class NullableDictionaryValueRequest
    {
        public Dictionary<string, string?> Metadata { get; set; } = new();
    }
}
