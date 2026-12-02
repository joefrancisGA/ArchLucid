using System.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace ArchLucid.Analyzers;

internal static class TenantScopedSqlExpressionResolver
{
    private static readonly HashSet<string> RecognizedScopeHelperMethods = new(StringComparer.Ordinal)
    {
        "InnerJoinRuns",
        "AndTripleWhere",
        "AndProjectIdTripleWhere",
        "AndScopeProjectIdTripleWhere",
    };

    // Per-Resolve active path: Roslyn may return fresh syntax-node wrappers for the
    // same tree/span, and compilation analyzers may run concurrently.
    private static readonly System.Threading.AsyncLocal<HashSet<(SyntaxTree Tree, int Start, int Length)>?>
        ActiveResolutionPath = new();

    private const int MaxResolutionDepth = 128;

    internal sealed class ResolutionResult
    {
        internal ResolutionResult(
            string? sqlText,
            bool isStaticallyResolved,
            bool hasScopeHelperInvocation,
            IReadOnlyList<string>? branchSqlTexts = null)
        {
            SqlText = sqlText;
            IsStaticallyResolved = isStaticallyResolved;
            HasScopeHelperInvocation = hasScopeHelperInvocation;
            BranchSqlTexts = branchSqlTexts ?? Array.Empty<string>();
        }

        internal string? SqlText { get; }

        internal bool IsStaticallyResolved { get; }

        internal bool HasScopeHelperInvocation { get; }

        internal IReadOnlyList<string> BranchSqlTexts { get; }

        internal IEnumerable<string> GetSqlTextsToAnalyze()
        {
            if (BranchSqlTexts.Count > 0)
                return BranchSqlTexts;

            if (IsStaticallyResolved && SqlText is not null)
                return new[] { SqlText };

            return Array.Empty<string>();
        }

        internal ResolutionResult WithScopeHelper(bool hasScopeHelperInvocation) =>
            new ResolutionResult(SqlText, IsStaticallyResolved, hasScopeHelperInvocation, BranchSqlTexts);
    }

    internal static ResolutionResult Resolve(ExpressionSyntax? expression, SemanticModel semanticModel)
    {
        if (expression is null)
            return new ResolutionResult(null, false, false);

        HashSet<(SyntaxTree Tree, int Start, int Length)>? previousPath = ActiveResolutionPath.Value;
        ActiveResolutionPath.Value = new HashSet<(SyntaxTree Tree, int Start, int Length)>();

        try
        {
            return ResolveCore(expression, semanticModel, visitingInterpolatedHole: false);
        }
        finally
        {
            ActiveResolutionPath.Value = previousPath;
        }
    }

    internal static IEnumerable<string> GetExpressionTextsForDiagnostics(
        ExpressionSyntax expression,
        SemanticModel semanticModel)
    {
        yield return expression.ToString();

        ISymbol? symbol = semanticModel.GetSymbolInfo(expression).Symbol;
        SyntaxReference? syntaxReference = symbol?.DeclaringSyntaxReferences.FirstOrDefault();

        if (syntaxReference is null)
            yield break;

        SyntaxNode syntax = syntaxReference.GetSyntax();

        if (syntax is VariableDeclaratorSyntax declarator &&
            declarator.Initializer?.Value is ExpressionSyntax initializer)
        {
            yield return initializer.ToString();
        }
        else if (syntax is PropertyDeclarationSyntax propertyDeclaration &&
                 propertyDeclaration.Initializer?.Value is ExpressionSyntax propertyInitializer)
        {
            yield return propertyInitializer.ToString();
        }

        if (symbol is not null)
        {
            foreach (TargetAssignment targetAssignment in GetTargetAssignments(symbol, semanticModel))
                yield return targetAssignment.Right.ToString();
        }
    }

    private static ResolutionResult ResolveCore(
        ExpressionSyntax expression,
        SemanticModel semanticModel,
        bool visitingInterpolatedHole)
    {
        HashSet<(SyntaxTree Tree, int Start, int Length)>? path = ActiveResolutionPath.Value;

        if (path is null)
            return new ResolutionResult(null, false, false);

        var key = (expression.SyntaxTree, expression.SpanStart, expression.Span.Length);

        // A cycle or pathological chain is unresolved, not proof of tenant scope.
        // Static SQL fragments on sibling arms continue to reach ARCH006.
        if (path.Count >= MaxResolutionDepth || !path.Add(key))
            return new ResolutionResult(null, false, false);

        try
        {
            switch (expression)
            {
            case LiteralExpressionSyntax literal when literal.IsKind(SyntaxKind.StringLiteralExpression):
                return new ResolutionResult(literal.Token.ValueText, true, false);

            case IdentifierNameSyntax identifier:
                return ResolveFromSymbol(identifier, semanticModel);

            case MemberAccessExpressionSyntax memberAccess:

                if (IsRecognizedScopeHelper(memberAccess, semanticModel))
                    return new ResolutionResult(string.Empty, true, true);

                return ResolveFromSymbol(memberAccess, semanticModel);

            case InvocationExpressionSyntax invocation:

                if (IsRecognizedScopeHelperInvocation(invocation, semanticModel))
                    return new ResolutionResult(string.Empty, true, true);

                if (TryResolveStringFormatInvocation(invocation, semanticModel, out ResolutionResult formatResolution))
                    return formatResolution;

                if (invocation.Expression is MemberAccessExpressionSyntax concatAccess &&
                    (string.Equals(concatAccess.Name.Identifier.Text, "Concat", StringComparison.Ordinal) ||
                     string.Equals(concatAccess.Name.Identifier.Text, "Join", StringComparison.Ordinal)))
                {
                    if (string.Equals(concatAccess.Name.Identifier.Text, "Join", StringComparison.Ordinal) &&
                        TryResolveLiteralStringJoin(invocation, semanticModel, out ResolutionResult joinResolution))
                        return joinResolution;

                    return ResolveStringConcat(invocation, semanticModel);
                }

                // Direct Dapper arguments such as Query(FormatRunSql(tenantId)) are
                // parameterized. Fold them the same way record : this(...) chains do,
                // or the tenant table inside the callee never reaches ARCH006.
                if (TryResolveFromMethodInvocation(
                        invocation,
                        semanticModel,
                        out ResolutionResult methodResolution,
                        allowParameterizedCallee: true))
                    return methodResolution;

                return ResolveFromSymbol(invocation, semanticModel);

            case BinaryExpressionSyntax { RawKind: (int)SyntaxKind.AddExpression } add:
                return ResolveBinaryAdd(add, semanticModel);

            case BinaryExpressionSyntax { RawKind: (int)SyntaxKind.CoalesceExpression } coalesce:
                return ResolveNullCoalescing(coalesce, semanticModel, visitingInterpolatedHole);

            case InterpolatedStringExpressionSyntax interpolated:
                return ResolveInterpolatedString(interpolated, semanticModel);

            case ParenthesizedExpressionSyntax parenthesized:
                return ResolveCore(parenthesized.Expression, semanticModel, visitingInterpolatedHole);

            case ConditionalExpressionSyntax conditional:
                return ResolveConditional(conditional, semanticModel, visitingInterpolatedHole);

            case SwitchExpressionSyntax switchExpression:
                return ResolveSwitchExpression(switchExpression, semanticModel, visitingInterpolatedHole);

            default:

                if (visitingInterpolatedHole)
                    return new ResolutionResult(null, false, IsScopeHelperExpression(expression, semanticModel));

                return new ResolutionResult(null, false, IsScopeHelperExpression(expression, semanticModel));
            }
        }
        finally
        {
            path.Remove(key);
        }
    }

    private static ResolutionResult ResolveConditional(
        ConditionalExpressionSyntax conditional,
        SemanticModel semanticModel,
        bool visitingInterpolatedHole)
    {
        ResolutionResult whenTrue = ResolveCore(conditional.WhenTrue, semanticModel, visitingInterpolatedHole);
        ResolutionResult whenFalse = ResolveCore(conditional.WhenFalse, semanticModel, visitingInterpolatedHole);
        bool hasScopeHelper = whenTrue.HasScopeHelperInvocation || whenFalse.HasScopeHelperInvocation;
        List<string> branchSqlTexts = new();

        AppendDistinctBranchSqlTexts(branchSqlTexts, whenTrue);
        AppendDistinctBranchSqlTexts(branchSqlTexts, whenFalse);

        if (branchSqlTexts.Count == 0)
            return new ResolutionResult(null, false, hasScopeHelper);

        return new ResolutionResult(branchSqlTexts[0], true, hasScopeHelper, branchSqlTexts);
    }

    private static ResolutionResult ResolveSwitchExpression(
        SwitchExpressionSyntax switchExpression,
        SemanticModel semanticModel,
        bool visitingInterpolatedHole)
    {
        bool hasScopeHelper = false;
        List<string> branchSqlTexts = new();

        foreach (SwitchExpressionArmSyntax arm in switchExpression.Arms)
        {
            ResolutionResult armResolution = ResolveCore(arm.Expression, semanticModel, visitingInterpolatedHole);
            hasScopeHelper |= armResolution.HasScopeHelperInvocation;
            AppendDistinctBranchSqlTexts(branchSqlTexts, armResolution);
        }

        if (branchSqlTexts.Count == 0)
            return new ResolutionResult(null, false, hasScopeHelper);

        return new ResolutionResult(branchSqlTexts[0], true, hasScopeHelper, branchSqlTexts);
    }

    private static void AppendDistinctBranchSqlTexts(List<string> branchSqlTexts, ResolutionResult resolution)
    {
        if (resolution.BranchSqlTexts.Count > 0)
        {
            foreach (string branchSqlText in resolution.BranchSqlTexts)
            {
                if (!branchSqlTexts.Contains(branchSqlText, StringComparer.Ordinal))
                    branchSqlTexts.Add(branchSqlText);
            }

            return;
        }

        if (resolution.IsStaticallyResolved && resolution.SqlText is not null &&
            !branchSqlTexts.Contains(resolution.SqlText, StringComparer.Ordinal))
            branchSqlTexts.Add(resolution.SqlText);
    }

    private static ResolutionResult ResolveNullCoalescing(
        BinaryExpressionSyntax coalesce,
        SemanticModel semanticModel,
        bool visitingInterpolatedHole)
    {
        ResolutionResult left = ResolveCore(coalesce.Left, semanticModel, visitingInterpolatedHole);
        ResolutionResult right = ResolveCore(coalesce.Right, semanticModel, visitingInterpolatedHole);
        bool hasScopeHelper = left.HasScopeHelperInvocation || right.HasScopeHelperInvocation;
        List<string> branchSqlTexts = new();

        AppendDistinctBranchSqlTexts(branchSqlTexts, left);
        AppendDistinctBranchSqlTexts(branchSqlTexts, right);

        if (branchSqlTexts.Count == 0)
            return new ResolutionResult(null, false, hasScopeHelper);

        return new ResolutionResult(branchSqlTexts[0], true, hasScopeHelper, branchSqlTexts);
    }

    private static ResolutionResult MergeAdjacentStringParts(
        ResolutionResult left,
        ResolutionResult right,
        bool hasScopeHelper)
    {
        if (left.IsStaticallyResolved && right.IsStaticallyResolved)
        {
            string rightText = right.SqlText ?? string.Empty;

            if (left.BranchSqlTexts.Count > 0 && right.BranchSqlTexts.Count > 0)
            {
                List<string> mergedBranchSqlTexts = new();

                foreach (string leftBranchSqlText in left.BranchSqlTexts)
                {
                    foreach (string rightBranchSqlText in right.BranchSqlTexts)
                        mergedBranchSqlTexts.Add(leftBranchSqlText + rightBranchSqlText);
                }

                return new ResolutionResult(mergedBranchSqlTexts[0], true, hasScopeHelper, mergedBranchSqlTexts);
            }

            if (left.BranchSqlTexts.Count > 0)
            {
                List<string> mergedBranchSqlTexts = new();

                foreach (string branchSqlText in left.BranchSqlTexts)
                    mergedBranchSqlTexts.Add(branchSqlText + rightText);

                return new ResolutionResult(mergedBranchSqlTexts[0], true, hasScopeHelper, mergedBranchSqlTexts);
            }

            if (right.BranchSqlTexts.Count > 0)
            {
                string leftText = left.SqlText ?? string.Empty;
                List<string> mergedBranchSqlTexts = new();

                foreach (string branchSqlText in right.BranchSqlTexts)
                    mergedBranchSqlTexts.Add(leftText + branchSqlText);

                return new ResolutionResult(mergedBranchSqlTexts[0], true, hasScopeHelper, mergedBranchSqlTexts);
            }

            return new ResolutionResult(
                (left.SqlText ?? string.Empty) + rightText,
                true,
                hasScopeHelper);
        }

        if (left.IsStaticallyResolved && left.SqlText is not null)
            return new ResolutionResult(left.SqlText, true, hasScopeHelper);

        if (right.IsStaticallyResolved && right.SqlText is not null)
            return new ResolutionResult(right.SqlText, true, hasScopeHelper);

        List<string> branchSqlTexts = new();

        AppendDistinctBranchSqlTexts(branchSqlTexts, left);
        AppendDistinctBranchSqlTexts(branchSqlTexts, right);

        if (branchSqlTexts.Count > 0)
            return new ResolutionResult(branchSqlTexts[0], true, hasScopeHelper, branchSqlTexts);

        return new ResolutionResult(null, false, hasScopeHelper);
    }

    private static ResolutionResult ResolveBinaryAdd(BinaryExpressionSyntax add, SemanticModel semanticModel)
    {
        ResolutionResult left = ResolveCore(add.Left, semanticModel, visitingInterpolatedHole: false);
        ResolutionResult right = ResolveCore(add.Right, semanticModel, visitingInterpolatedHole: false);
        bool hasScopeHelper = left.HasScopeHelperInvocation || right.HasScopeHelperInvocation ||
            IsScopeHelperExpression(add.Left, semanticModel) ||
            IsScopeHelperExpression(add.Right, semanticModel);
        return MergeAdjacentStringParts(left, right, hasScopeHelper);
    }

    private static ResolutionResult ResolveInterpolatedString(
        InterpolatedStringExpressionSyntax interpolated,
        SemanticModel semanticModel)
    {
        bool hasScopeHelper = false;
        bool allStatic = true;
        System.Text.StringBuilder builder = new();

        foreach (InterpolatedStringContentSyntax content in interpolated.Contents)
        {
            switch (content)
            {
                case InterpolatedStringTextSyntax text:
                    builder.Append(text.TextToken.ValueText);

                    break;

                case InterpolationSyntax interpolation:
                    ResolutionResult hole = ResolveCore(interpolation.Expression, semanticModel, visitingInterpolatedHole: true);

                    if (hole.HasScopeHelperInvocation)
                        hasScopeHelper = true;

                    if (hole.IsStaticallyResolved && hole.SqlText is not null)
                        builder.Append(hole.SqlText);
                    else if (IsScopeHelperExpression(interpolation.Expression, semanticModel))
                        hasScopeHelper = true;
                    else
                        allStatic = false;

                    break;
            }
        }

        if (allStatic)
            return new ResolutionResult(builder.ToString(), true, hasScopeHelper);

        // A runtime interpolation hole must not drop static literal SQL (see ResolveBinaryAdd).
        if (builder.Length > 0)
            return new ResolutionResult(builder.ToString(), true, hasScopeHelper);

        return new ResolutionResult(null, false, hasScopeHelper);
    }

    // Multiple positional literal values identify the expanded String.Join overload.
    // Leave other forms on the existing fragment-resolution path.
    private static bool TryResolveLiteralStringJoin(
        InvocationExpressionSyntax invocation,
        SemanticModel semanticModel,
        out ResolutionResult result)
    {
        result = null!;
        SeparatedSyntaxList<ArgumentSyntax> arguments = invocation.ArgumentList.Arguments;

        if (arguments.Count < 3 ||
            semanticModel.GetSymbolInfo(invocation).Symbol is not IMethodSymbol
            {
                Name: "Join", ContainingType.SpecialType: SpecialType.System_String,
            } ||
            arguments[0].NameColon is not null ||
            arguments[0].Expression is not LiteralExpressionSyntax separator ||
            (!separator.IsKind(SyntaxKind.StringLiteralExpression) &&
             !separator.IsKind(SyntaxKind.CharacterLiteralExpression)))
            return false;

        string[] parts = new string[arguments.Count - 1];

        for (int i = 1; i < arguments.Count; i++)
        {
            ArgumentSyntax argument = arguments[i];
            if (argument.NameColon is not null ||
                argument.Expression is not LiteralExpressionSyntax part ||
                !part.IsKind(SyntaxKind.StringLiteralExpression))
                return false;

            parts[i - 1] = part.Token.ValueText;
        }

        result = new ResolutionResult(string.Join(separator.Token.ValueText, parts), true, false);
        return true;
    }

    private static ResolutionResult ResolveStringConcat(InvocationExpressionSyntax invocation, SemanticModel semanticModel)
    {
        ResolutionResult? merged = null;
        bool hasScopeHelper = false;

        foreach (ExpressionSyntax argument in invocation.ArgumentList.Arguments.Select(a => a.Expression))
        {
            ResolutionResult part = ResolveCore(argument, semanticModel, visitingInterpolatedHole: false);

            if (part.HasScopeHelperInvocation)
                hasScopeHelper = true;

            if (IsScopeHelperExpression(argument, semanticModel))
                hasScopeHelper = true;

            merged = merged is null
                ? part
                : MergeAdjacentStringParts(merged, part, hasScopeHelper);
        }

        return merged ?? new ResolutionResult(null, false, hasScopeHelper);
    }

    private static ResolutionResult ResolveFromSymbol(ExpressionSyntax expression, SemanticModel semanticModel)
    {
        ISymbol? symbol = semanticModel.GetSymbolInfo(expression).Symbol;

        if (symbol is IFieldSymbol { IsConst: true } field && field.ConstantValue is string constValue)
            return new ResolutionResult(constValue, true, false);

        if (symbol is ILocalSymbol { IsConst: true } local && local.ConstantValue is string localConst)
            return new ResolutionResult(localConst, true, false);

        ResolutionResult? fromInitializer = TryResolveFromDeclaratorInitializer(symbol, semanticModel);
        ResolutionResult? fromAssignment = TryResolveFromSimpleAssignments(symbol, semanticModel);
        ResolutionResult? fromEnclosingAssignment =
            TryResolveFromEnclosingBlockAssignments(symbol, expression, semanticModel);
        fromAssignment = MergeBranchResolutions(fromAssignment, fromEnclosingAssignment);

        if (fromAssignment is not null &&
            fromInitializer is { IsStaticallyResolved: true, SqlText: "" or null, BranchSqlTexts.Count: 0 })
        {
            return fromAssignment;
        }

        ResolutionResult? merged = MergeBranchResolutions(fromInitializer, fromAssignment);

        if (merged is not null)
            return merged;

        ResolutionResult? fromPrimaryConstructor = TryResolveFromPrimaryConstructorParameterDefault(symbol, semanticModel);

        if (fromPrimaryConstructor is not null)
            return fromPrimaryConstructor;

        ResolutionResult? fromLocalFunctionParameter = TryResolveFromLocalFunctionParameterCallSites(symbol, semanticModel);

        if (fromLocalFunctionParameter is not null)
            return fromLocalFunctionParameter;

        if (expression is MemberAccessExpressionSyntax member &&
            (string.Equals(member.Name.Identifier.Text, "ScopeWhereClause", StringComparison.Ordinal) ||
             string.Equals(member.Name.Identifier.Text, "RunChildScopeWhereClause", StringComparison.Ordinal)) &&
            (member.Expression.ToString().Contains("RunChildRunScopeSql", StringComparison.Ordinal) ||
             member.Expression.ToString().Contains("PersistenceTenantScope", StringComparison.Ordinal)))
            return new ResolutionResult(RunChildScopeWhereClauseMarker, true, true);

        Optional<object?> constant = semanticModel.GetConstantValue(expression);

        if (constant.HasValue && constant.Value is string constantSql)
            return new ResolutionResult(constantSql, true, false);

        return new ResolutionResult(null, false, IsScopeHelperExpression(expression, semanticModel));
    }

    private static ResolutionResult? TryResolveFromDeclaratorInitializer(ISymbol? symbol, SemanticModel semanticModel)
    {
        SyntaxReference? syntaxReference = symbol?.DeclaringSyntaxReferences.FirstOrDefault();

        if (syntaxReference is null)
            return null;

        SyntaxNode syntax = syntaxReference.GetSyntax();
        SemanticModel modelForSyntax = GetSemanticModelForSyntax(syntax, semanticModel);

        if (symbol is ILocalSymbol or IFieldSymbol &&
            syntax is VariableDeclaratorSyntax declarator &&
            declarator.Initializer?.Value is ExpressionSyntax declaratorInitializer)
        {
            return ResolveCore(declaratorInitializer, modelForSyntax, visitingInterpolatedHole: false);
        }

        if (symbol is IPropertySymbol &&
            syntax is PropertyDeclarationSyntax propertyDeclaration &&
            TryGetPropertySqlExpression(propertyDeclaration) is ExpressionSyntax propertySql)
        {
            return ResolveCore(propertySql, modelForSyntax, visitingInterpolatedHole: false);
        }

        return null;
    }

    private static ResolutionResult? TryResolveFromPrimaryConstructorParameterDefault(
        ISymbol? symbol,
        SemanticModel semanticModel)
    {
        if (symbol is not IPropertySymbol property)
            return null;

        INamedTypeSymbol? containingType = property.ContainingType;

        if (containingType is null || !containingType.IsRecord)
            return null;

        foreach (SyntaxReference syntaxReference in containingType.DeclaringSyntaxReferences)
        {
            if (syntaxReference.GetSyntax() is not RecordDeclarationSyntax recordDeclaration)
                continue;

            ParameterListSyntax? parameterList = recordDeclaration.ParameterList;

            if (parameterList is null)
                continue;

            for (int parameterIndex = 0; parameterIndex < parameterList.Parameters.Count; parameterIndex++)
            {
                ParameterSyntax parameter = parameterList.Parameters[parameterIndex];

                if (!string.Equals(parameter.Identifier.Text, property.Name, StringComparison.Ordinal))
                    continue;

                if (parameter.Default?.Value is ExpressionSyntax defaultExpression)
                {
                    SemanticModel modelForSyntax = GetSemanticModelForSyntax(parameter, semanticModel);

                    return ResolveCore(defaultExpression, modelForSyntax, visitingInterpolatedHole: false);
                }

                ResolutionResult? fromThisInitializer = TryResolveFromRecordThisConstructorArgument(
                    recordDeclaration,
                    parameterIndex,
                    semanticModel);

                if (fromThisInitializer is not null)
                    return fromThisInitializer;

                return null;
            }
        }

        return null;
    }

    private static ResolutionResult? TryResolveFromRecordThisConstructorArgument(
        RecordDeclarationSyntax recordDeclaration,
        int parameterIndex,
        SemanticModel semanticModel)
    {
        foreach (MemberDeclarationSyntax member in recordDeclaration.Members)
        {
            if (member is not ConstructorDeclarationSyntax constructorDeclaration)
                continue;

            if (constructorDeclaration.Initializer is not ConstructorInitializerSyntax initializer ||
                !initializer.IsKind(SyntaxKind.ThisConstructorInitializer))
            {
                continue;
            }

            SeparatedSyntaxList<ArgumentSyntax> arguments = initializer.ArgumentList!.Arguments;

            if (parameterIndex >= arguments.Count)
                continue;

            ExpressionSyntax argumentExpression = arguments[parameterIndex].Expression;
            SemanticModel modelForSyntax = GetSemanticModelForSyntax(argumentExpression, semanticModel);

            if (argumentExpression is InvocationExpressionSyntax constructorArgumentInvocation &&
                TryResolveFromMethodInvocation(
                    constructorArgumentInvocation,
                    modelForSyntax,
                    out ResolutionResult methodResolution,
                    allowParameterizedCallee: true) &&
                (methodResolution.IsStaticallyResolved ||
                 methodResolution.BranchSqlTexts.Count > 0 ||
                 methodResolution.HasScopeHelperInvocation))
            {
                return methodResolution;
            }

            return ResolveCore(argumentExpression, modelForSyntax, visitingInterpolatedHole: false);
        }

        return null;
    }

    private static ResolutionResult? TryResolveFromLocalFunctionParameterCallSites(
        ISymbol? symbol,
        SemanticModel semanticModel)
    {
        if (symbol is not IParameterSymbol parameter)
            return null;

        SyntaxReference? syntaxReference = parameter.DeclaringSyntaxReferences.FirstOrDefault();

        if (syntaxReference?.GetSyntax() is not ParameterSyntax parameterSyntax)
            return null;

        LocalFunctionStatementSyntax? localFunction = parameterSyntax.FirstAncestorOrSelf<LocalFunctionStatementSyntax>();

        if (localFunction is null)
            return null;

        int parameterIndex = localFunction.ParameterList.Parameters.IndexOf(
            candidate => string.Equals(candidate.Identifier.Text, parameter.Name, StringComparison.Ordinal));

        if (parameterIndex < 0)
            return null;

        BlockSyntax? enclosingBlock = localFunction.FirstAncestorOrSelf<BlockSyntax>();

        if (enclosingBlock is null)
            return null;

        SemanticModel modelForBlock = GetSemanticModelForSyntax(enclosingBlock, semanticModel);

        if (semanticModel.GetDeclaredSymbol(localFunction) is not IMethodSymbol localFunctionSymbol)
            return null;

        string? resolvedSql = null;
        int matchingCallSiteCount = 0;

        foreach (InvocationExpressionSyntax invocation in enclosingBlock.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            if (!SymbolEqualityComparer.Default.Equals(
                    semanticModel.GetSymbolInfo(invocation).Symbol,
                    localFunctionSymbol))
            {
                continue;
            }

            Microsoft.CodeAnalysis.Operations.IArgumentOperation? boundArgument =
                (modelForBlock.GetOperation(invocation) as Microsoft.CodeAnalysis.Operations.IInvocationOperation)?.Arguments
                    .FirstOrDefault(argument => SymbolEqualityComparer.Default.Equals(argument.Parameter, parameter));

            if (boundArgument is null || boundArgument.IsImplicit || boundArgument.Value.Syntax is not ExpressionSyntax argumentExpression)
                return null;
            ResolutionResult argumentResolution = ResolveCore(
                argumentExpression,
                modelForBlock,
                visitingInterpolatedHole: false);

            if (!argumentResolution.IsStaticallyResolved || argumentResolution.SqlText is null)
                return null;

            if (resolvedSql is not null &&
                !string.Equals(resolvedSql, argumentResolution.SqlText, StringComparison.Ordinal))
            {
                return null;
            }

            resolvedSql = argumentResolution.SqlText;
            matchingCallSiteCount++;
        }

        if (matchingCallSiteCount == 0 || resolvedSql is null)
            return null;

        return new ResolutionResult(resolvedSql, true, false);
    }

    /// <summary>
    /// Expression-bodied properties such as <c>static string Sql =&gt; "SELECT ..."</c> store the text on
    /// <see cref="PropertyDeclarationSyntax.ExpressionBody"/>, not on <see cref="PropertyDeclarationSyntax.Initializer"/>.
    /// </summary>
    private static ExpressionSyntax? TryGetPropertySqlExpression(PropertyDeclarationSyntax propertyDeclaration)
    {
        if (propertyDeclaration.Initializer?.Value is ExpressionSyntax initializer)
            return initializer;

        if (propertyDeclaration.ExpressionBody?.Expression is ExpressionSyntax expressionBody)
            return expressionBody;

        if (propertyDeclaration.AccessorList is not null)
        {
            foreach (AccessorDeclarationSyntax accessor in propertyDeclaration.AccessorList.Accessors)
            {
                if (accessor.ExpressionBody?.Expression is ExpressionSyntax accessorExpression)
                    return accessorExpression;

                if (accessor.Body is BlockSyntax accessorBody)
                {
                    ReturnStatementSyntax? returnStatement = accessorBody.Statements
                        .OfType<ReturnStatementSyntax>()
                        .SingleOrDefault();

                    if (returnStatement?.Expression is ExpressionSyntax returnExpression)
                        return returnExpression;
                }
            }
        }

        return null;
    }

    private static ResolutionResult? MergeBranchResolutions(
        ResolutionResult? left,
        ResolutionResult? right)
    {
        if (left is null)
            return right;

        if (right is null)
            return left;

        bool hasScopeHelper = left.HasScopeHelperInvocation || right.HasScopeHelperInvocation;
        List<string> branchSqlTexts = [];

        AppendDistinctBranchSqlTexts(branchSqlTexts, left);
        AppendDistinctBranchSqlTexts(branchSqlTexts, right);

        if (branchSqlTexts.Count == 0)
            return new ResolutionResult(null, false, hasScopeHelper);

        return new ResolutionResult(branchSqlTexts[0], true, hasScopeHelper, branchSqlTexts);
    }

    private static ResolutionResult? TryResolveFromSimpleAssignments(
        ISymbol? symbol,
        SemanticModel semanticModel)
    {
        if (symbol is not ILocalSymbol and not IFieldSymbol and not IPropertySymbol)
            return null;

        bool hasScopeHelper = false;
        List<string> branchSqlTexts = [];

        foreach (TargetAssignment targetAssignment in GetTargetAssignments(symbol, semanticModel))
        {
            ApplyTargetAssignment(targetAssignment, branchSqlTexts, ref hasScopeHelper);
        }

        if (branchSqlTexts.Count == 0)
        {
            return hasScopeHelper
                ? new ResolutionResult(null, false, true)
                : null;
        }

        return new ResolutionResult(branchSqlTexts[0], true, hasScopeHelper, branchSqlTexts);
    }

    private static ResolutionResult? TryResolveFromEnclosingBlockAssignments(
        ISymbol? symbol,
        ExpressionSyntax useSite,
        SemanticModel semanticModel)
    {
        if (symbol is not ILocalSymbol and not IFieldSymbol and not IPropertySymbol)
            return null;

        BlockSyntax? block = useSite.FirstAncestorOrSelf<BlockSyntax>();

        if (block is null)
            return null;

        bool hasScopeHelper = false;
        List<string> branchSqlTexts = [];

        foreach (TargetAssignment targetAssignment in GetTargetAssignmentsInBlock(block, symbol, semanticModel))
            ApplyTargetAssignment(targetAssignment, branchSqlTexts, ref hasScopeHelper);

        if (branchSqlTexts.Count == 0)
        {
            return hasScopeHelper
                ? new ResolutionResult(null, false, true)
                : null;
        }

        return new ResolutionResult(branchSqlTexts[0], true, hasScopeHelper, branchSqlTexts);
    }

    private readonly struct TargetAssignment
    {
        internal TargetAssignment(bool isAddAssignment, ExpressionSyntax right, SemanticModel semanticModel)
        {
            IsAddAssignment = isAddAssignment;
            Right = right;
            SemanticModel = semanticModel;
        }

        internal bool IsAddAssignment { get; }

        internal ExpressionSyntax Right { get; }

        internal SemanticModel SemanticModel { get; }
    }

    private static IEnumerable<TargetAssignment> GetTargetAssignments(
        ISymbol symbol,
        SemanticModel semanticModel)
    {
        if (symbol is ILocalSymbol local)
        {
            SyntaxReference? syntaxReference = local.DeclaringSyntaxReferences.FirstOrDefault();

            if (syntaxReference?.GetSyntax() is not VariableDeclaratorSyntax declarator)
                yield break;

            BlockSyntax? block = declarator.FirstAncestorOrSelf<BlockSyntax>();

            if (block is null)
                yield break;

            foreach (TargetAssignment targetAssignment in GetTargetAssignmentsInBlock(block, symbol, semanticModel))
                yield return targetAssignment;

            yield break;
        }

        if (symbol is not IFieldSymbol and not IPropertySymbol)
            yield break;

        bool isStaticMember = symbol switch
        {
            IFieldSymbol field => field.IsStatic,
            IPropertySymbol property => property.IsStatic,
            _ => false,
        };

        foreach (IMethodSymbol method in symbol.ContainingType.GetMembers().OfType<IMethodSymbol>())
        {
            if (method.MethodKind is not MethodKind.Ordinary and not MethodKind.Constructor)
                continue;

            if (method.IsStatic != isStaticMember)
                continue;

            BlockSyntax? block = TryGetMethodBodyBlock(method);

            if (block is null)
                continue;

            foreach (TargetAssignment targetAssignment in GetTargetAssignmentsInBlock(block, symbol, semanticModel))
                yield return targetAssignment;
        }
    }

    private static void ApplyTargetAssignment(
        TargetAssignment targetAssignment,
        List<string> branchSqlTexts,
        ref bool hasScopeHelper)
    {
        ResolutionResult rightResolution = ResolveCore(
            targetAssignment.Right,
            targetAssignment.SemanticModel,
            visitingInterpolatedHole: false);
        hasScopeHelper |= rightResolution.HasScopeHelperInvocation;

        if (!targetAssignment.IsAddAssignment)
        {
            AppendDistinctBranchSqlTexts(branchSqlTexts, rightResolution);

            return;
        }

        if (!rightResolution.IsStaticallyResolved)
            return;

        string appended = rightResolution.SqlText ?? string.Empty;

        if (branchSqlTexts.Count == 0)
        {
            if (appended.Length > 0)
                branchSqlTexts.Add(appended);

            return;
        }

        List<string> updated = [];

        foreach (string existing in branchSqlTexts)
        {
            string combined = existing + appended;

            if (!updated.Contains(combined, StringComparer.Ordinal))
                updated.Add(combined);
        }

        branchSqlTexts.Clear();
        branchSqlTexts.AddRange(updated);
    }

    private static BlockSyntax? TryGetMethodBodyBlock(IMethodSymbol method)
    {
        SyntaxReference? syntaxReference = method.DeclaringSyntaxReferences.FirstOrDefault();

        if (syntaxReference?.GetSyntax() is ConstructorDeclarationSyntax constructorDeclaration)
            return constructorDeclaration.Body;

        if (syntaxReference?.GetSyntax() is MethodDeclarationSyntax methodDeclaration)
            return methodDeclaration.Body;

        return null;
    }

    private static IEnumerable<TargetAssignment> GetTargetAssignmentsInBlock(
        BlockSyntax block,
        ISymbol targetSymbol,
        SemanticModel semanticModel)
    {
        SemanticModel modelForBlock = GetSemanticModelForSyntax(block, semanticModel);

        foreach (AssignmentExpressionSyntax assignment in block.DescendantNodes().OfType<AssignmentExpressionSyntax>())
        {
            if (!assignment.IsKind(SyntaxKind.SimpleAssignmentExpression) &&
                !assignment.IsKind(SyntaxKind.AddAssignmentExpression))
            {
                continue;
            }

            if (!TryGetAssignmentTargetSymbol(assignment.Left, modelForBlock, out ISymbol? leftSymbol))
                continue;

            if (leftSymbol is null || !SymbolEqualityComparer.Default.Equals(leftSymbol, targetSymbol))
                continue;

            yield return new TargetAssignment(
                assignment.IsKind(SyntaxKind.AddAssignmentExpression),
                assignment.Right,
                modelForBlock);
        }
    }

    private static bool TryGetAssignmentTargetSymbol(
        ExpressionSyntax left,
        SemanticModel semanticModel,
        out ISymbol? targetSymbol)
    {
        targetSymbol = null;

        if (left is IdentifierNameSyntax identifier)
        {
            targetSymbol = semanticModel.GetSymbolInfo(identifier).Symbol;

            return targetSymbol is not null;
        }

        if (left is MemberAccessExpressionSyntax memberAccess)
        {
            targetSymbol = semanticModel.GetSymbolInfo(memberAccess).Symbol;

            return targetSymbol is IFieldSymbol or IPropertySymbol;
        }

        return false;
    }

    private static SemanticModel GetSemanticModelForSyntax(SyntaxNode syntax, SemanticModel semanticModel)
    {
        if (ReferenceEquals(syntax.SyntaxTree, semanticModel.SyntaxTree))
            return semanticModel;

        if (!semanticModel.Compilation.ContainsSyntaxTree(syntax.SyntaxTree))
            return semanticModel;

        return semanticModel.Compilation.GetSemanticModel(syntax.SyntaxTree, ignoreAccessibility: false);
    }

    private const string RunChildScopeWhereClauseMarker =
        "run_scope.TenantId = @TenantId AND run_scope.WorkspaceId = @WorkspaceId AND run_scope.ScopeProjectId = @ScopeProjectId";

    private static bool IsRecognizedScopeHelperInvocation(InvocationExpressionSyntax invocation, SemanticModel semanticModel)
    {
        if (invocation.Expression is not MemberAccessExpressionSyntax memberAccess)
            return false;

        return IsRecognizedScopeHelper(memberAccess, semanticModel);
    }

    private static bool IsRecognizedScopeHelper(MemberAccessExpressionSyntax memberAccess, SemanticModel semanticModel)
    {
        string methodName = memberAccess.Name.Identifier.Text;

        if (!RecognizedScopeHelperMethods.Contains(methodName))
            return false;

        ISymbol? symbol = semanticModel.GetSymbolInfo(memberAccess).Symbol;

        if (symbol is not IMethodSymbol method)
            return false;

        string containingType = method.ContainingType.ToDisplayString();

        return containingType.Contains("RunChildRunScopeSql", StringComparison.Ordinal) ||
               containingType.Contains("RepositoryScopePredicate", StringComparison.Ordinal) ||
               containingType.Contains("PersistenceTenantScope", StringComparison.Ordinal);
    }

    private static bool IsScopeHelperExpression(ExpressionSyntax expression, SemanticModel semanticModel)
    {
        if (expression is InvocationExpressionSyntax invocation)
            return IsRecognizedScopeHelperInvocation(invocation, semanticModel);

        if (expression is MemberAccessExpressionSyntax memberAccess)
            return IsRecognizedScopeHelper(memberAccess, semanticModel);

        return false;
    }

    private static bool TryResolveFromMethodInvocation(
        InvocationExpressionSyntax invocation,
        SemanticModel semanticModel,
        out ResolutionResult result,
        bool allowParameterizedCallee = false)
    {
        result = null!;

        if (semanticModel.GetSymbolInfo(invocation).Symbol is not IMethodSymbol method)
            return false;

        if (!allowParameterizedCallee &&
            (method.Parameters.Length > 0 || invocation.ArgumentList.Arguments.Count > 0))
            return false;

        SyntaxReference? syntaxReference = method.DeclaringSyntaxReferences.FirstOrDefault();

        if (syntaxReference is null)
            return false;

        SyntaxNode syntax = syntaxReference.GetSyntax();
        ExpressionSyntax? returnExpression = TryGetSingleReturnExpression(syntax);

        if (returnExpression is null)
            return false;

        SemanticModel modelForSyntax = GetSemanticModelForSyntax(syntax, semanticModel);
        result = ResolveCore(returnExpression, modelForSyntax, visitingInterpolatedHole: false);

        // A non-static hole drops the whole interpolated return. The ctor-chain
        // caller then only sees the method name, so a tenant table in the literal
        // parts never reaches ARCH006. Keep those literals when the hole is not
        // itself a scope helper.
        if (!result.IsStaticallyResolved &&
            !result.HasScopeHelperInvocation &&
            returnExpression is InterpolatedStringExpressionSyntax interpolatedReturn)
        {
            ResolutionResult literalSql = ResolveInterpolatedLiteralSql(interpolatedReturn, modelForSyntax);

            if (literalSql.IsStaticallyResolved)
                result = literalSql;
        }

        return result.IsStaticallyResolved || result.BranchSqlTexts.Count > 0 || result.HasScopeHelperInvocation;
    }

    private static ResolutionResult ResolveInterpolatedLiteralSql(
        InterpolatedStringExpressionSyntax interpolated,
        SemanticModel semanticModel)
    {
        bool hasScopeHelper = false;
        System.Text.StringBuilder builder = new();

        foreach (InterpolatedStringContentSyntax content in interpolated.Contents)
        {
            switch (content)
            {
                case InterpolatedStringTextSyntax text:
                    builder.Append(text.TextToken.ValueText);

                    break;

                case InterpolationSyntax interpolation:
                    ResolutionResult hole = ResolveCore(interpolation.Expression, semanticModel, visitingInterpolatedHole: true);

                    if (hole.HasScopeHelperInvocation || IsScopeHelperExpression(interpolation.Expression, semanticModel))
                    {
                        hasScopeHelper = true;
                    }
                    else if (hole.IsStaticallyResolved && hole.SqlText is not null)
                    {
                        builder.Append(hole.SqlText);
                    }

                    break;
            }
        }

        string sql = builder.ToString();

        if (string.IsNullOrWhiteSpace(sql))
            return new ResolutionResult(null, false, hasScopeHelper);

        return new ResolutionResult(sql, true, hasScopeHelper);
    }

    /// <summary>
    /// A nested <c>string Sql() =&gt; "..."</c> is a <see cref="LocalFunctionStatementSyntax"/>, not a method declaration.
    /// Both shapes contribute one return expression when the body has a single return.
    /// </summary>
    private static ExpressionSyntax? TryGetSingleReturnExpression(SyntaxNode syntax)
    {
        if (syntax is MethodDeclarationSyntax methodDeclaration)
            return TryGetSingleReturnExpression(methodDeclaration.ExpressionBody, methodDeclaration.Body);

        if (syntax is LocalFunctionStatementSyntax localFunction)
            return TryGetSingleReturnExpression(localFunction.ExpressionBody, localFunction.Body);

        return null;
    }

    private static ExpressionSyntax? TryGetSingleReturnExpression(
        ArrowExpressionClauseSyntax? expressionBody,
        BlockSyntax? body)
    {
        if (expressionBody?.Expression is ExpressionSyntax expression)
            return expression;

        if (body is null)
            return null;

        ReturnStatementSyntax? returnStatement = body.Statements
            .OfType<ReturnStatementSyntax>()
            .SingleOrDefault();

        return returnStatement?.Expression;
    }

    private static bool TryResolveStringFormatInvocation(
        InvocationExpressionSyntax invocation,
        SemanticModel semanticModel,
        out ResolutionResult result)
    {
        result = null!;

        if (!IsStringFormatInvocation(invocation, semanticModel))
            return false;

        SeparatedSyntaxList<ArgumentSyntax> arguments = invocation.ArgumentList.Arguments;

        if (arguments.Count == 0)
            return false;

        if (semanticModel.GetSymbolInfo(invocation).Symbol is not IMethodSymbol method)
            return false;

        if (!TryGetFormatStringArgumentIndex(method, arguments, out int formatArgumentIndex))
            return false;

        ResolutionResult formatString = ResolveCore(
            arguments[formatArgumentIndex].Expression,
            semanticModel,
            visitingInterpolatedHole: false);

        if (!formatString.IsStaticallyResolved || formatString.SqlText is null)
            return false;

        object?[] formatArgs = new object?[arguments.Count - formatArgumentIndex - 1];
        bool hasScopeHelper = formatString.HasScopeHelperInvocation;
        bool formatArgumentIsNotStatic = false;

        for (int index = formatArgumentIndex + 1; index < arguments.Count; index++)
        {
            ResolutionResult argument = ResolveCore(arguments[index].Expression, semanticModel, visitingInterpolatedHole: false);

            if (!argument.IsStaticallyResolved)
            {
                // A runtime value must not drop the format literal. The table name
                // lives in that literal; discarding it hides ARCH006 at the call site.
                hasScopeHelper |= argument.HasScopeHelperInvocation;
                formatArgumentIsNotStatic = true;

                continue;
            }

            hasScopeHelper |= argument.HasScopeHelperInvocation;
            formatArgs[index - formatArgumentIndex - 1] = argument.SqlText ?? string.Empty;
        }

        if (formatArgumentIsNotStatic)
        {
            result = new ResolutionResult(formatString.SqlText, true, hasScopeHelper);

            return true;
        }

        string composed = string.Format(formatString.SqlText, formatArgs);
        result = new ResolutionResult(composed, true, hasScopeHelper);

        return true;
    }

    private static bool IsStringFormatInvocation(InvocationExpressionSyntax invocation, SemanticModel semanticModel)
    {
        if (semanticModel.GetSymbolInfo(invocation).Symbol is not IMethodSymbol method)
            return false;

        if (!string.Equals(method.Name, "Format", StringComparison.Ordinal))
            return false;

        return method.ContainingType.SpecialType == SpecialType.System_String;
    }

    private static bool TryGetFormatStringArgumentIndex(
        IMethodSymbol method,
        SeparatedSyntaxList<ArgumentSyntax> arguments,
        out int argumentIndex)
    {
        argumentIndex = -1;

        for (int index = 0; index < arguments.Count; index++)
        {
            string? parameterName = arguments[index].NameColon?.Name.Identifier.Text;

            if (parameterName is not null &&
                string.Equals(parameterName, "format", StringComparison.Ordinal))
            {
                argumentIndex = index;

                return true;
            }
        }

        int formatParameterIndex = -1;

        for (int parameterIndex = 0; parameterIndex < method.Parameters.Length; parameterIndex++)
        {
            IParameterSymbol parameter = method.Parameters[parameterIndex];

            if (parameter.Type.SpecialType != SpecialType.System_String)
                continue;

            if (!string.Equals(parameter.Name, "format", StringComparison.Ordinal))
                continue;

            formatParameterIndex = parameterIndex;

            break;
        }

        if (formatParameterIndex < 0)
        {
            argumentIndex = 0;

            return arguments.Count > 0;
        }

        for (int index = 0; index < arguments.Count; index++)
        {
            ArgumentSyntax argument = arguments[index];

            if (argument.NameColon is not null)
                continue;

            if (index >= method.Parameters.Length)
                continue;

            if (index == formatParameterIndex)
            {
                argumentIndex = index;

                return true;
            }
        }

        return false;
    }
}
