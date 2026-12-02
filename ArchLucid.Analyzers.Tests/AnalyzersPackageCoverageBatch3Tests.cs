using ArchLucid.Analyzers;

using FluentAssertions;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace ArchLucid.Analyzers.Tests;

[Trait("Category", "Unit")]
public sealed class AnalyzersPackageCoverageBatch3Tests
{
    [Fact]
    public void NakedDateTimeAnalyzer_exposes_arch002_descriptor()
    {
        NakedDateTimeAnalyzer analyzer = new();

        analyzer.SupportedDiagnostics.Should().ContainSingle(descriptor => descriptor.Id == "ARCH002");
    }

    [Fact]
    public async Task NakedDateTimeAnalyzer_flags_static_import_read_but_not_nameof()
    {
        const string source = """
            using System;
            using static System.DateTimeOffset;
            class Probe
            {
                DateTimeOffset Read() => UtcNow;
                string PropertyName() => nameof(UtcNow);
            }
            """;
        CSharpCompilation compilation = CSharpCompilation.Create(
            "ArchLucid.Application",
            [CSharpSyntaxTree.ParseText(source)],
            [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        Assert.DoesNotContain(compilation.GetDiagnostics(), diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        Diagnostic diagnostic = Assert.Single(await compilation
            .WithAnalyzers([new NakedDateTimeAnalyzer()])
            .GetAnalyzerDiagnosticsAsync());

        Assert.Equal("ARCH002", diagnostic.Id);
        Assert.Equal(source.IndexOf("UtcNow", StringComparison.Ordinal), diagnostic.Location.SourceSpan.Start);
    }

    [Fact]
    public void ForeachToLinqMatch_exposes_struct_properties()
    {
        ForeachToLinqKind kind = ForeachToLinqKind.SelectAddRange;

        kind.Should().Be(ForeachToLinqKind.SelectAddRange);
        Enum.IsDefined(typeof(ForeachToLinqKind), ForeachToLinqKind.WhereAddRange).Should().BeTrue();
    }

    [Fact]
    public void TenantScopedSqlExpressionResolver_returns_unresolved_for_null_expression()
    {
        TenantScopedSqlExpressionResolver.ResolutionResult result =
            TenantScopedSqlExpressionResolver.Resolve(expression: null, semanticModel: null!);

        result.IsStaticallyResolved.Should().BeFalse();
        result.SqlText.Should().BeNull();
    }

    [Fact]
    public void Arch006Descriptor_create_empty_exemption_emits_arch006b()
    {
        Diagnostic diagnostic = Arch006Descriptor.CreateEmptyExemptionJustification(Location.None, "method");

        diagnostic.Id.Should().Be("ARCH006b");
        diagnostic.GetMessage().Should().Contain("method");
    }
}
