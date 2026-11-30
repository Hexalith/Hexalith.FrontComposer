using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Microsoft.CodeAnalysis.Operations;

using FlowState = System.Collections.Generic.Dictionary<object, System.Collections.Immutable.ImmutableHashSet<Microsoft.CodeAnalysis.IParameterSymbol>>;
using Inputs = System.Collections.Immutable.ImmutableHashSet<Microsoft.CodeAnalysis.IParameterSymbol>;

namespace Hexalith.FrontComposer.Shell.Tests.Architecture;

/// <summary>Traces wrapper string inputs to same-file generated logging calls.</summary>
internal static class GeneratedLogArgumentFlow
{
    private const string TelemetryNamespace = "Hexalith.FrontComposer.Shell.Infrastructure.Telemetry.";
    private const string Pseudonymizer = TelemetryNamespace + "FrontComposerLogPseudonymizer";
    private const string SecurityLog = TelemetryNamespace + "FrontComposerSecurityLog";
    private const string HotPathLog = TelemetryNamespace + "FrontComposerHotPathLog";
    private const string WarningLog = TelemetryNamespace + "FrontComposerWarningLog";
    private const string DiagnosticLog = TelemetryNamespace + "FrontComposerDiagnosticLog";

    private static readonly Inputs EmptyInputs = Inputs.Empty.WithComparer(SymbolEqualityComparer.Default);

    /// <summary>Finds arguments that can carry an unredacted wrapper input to a logging method.</summary>
    internal static IEnumerable<string> Find(SyntaxTree tree, SemanticModel model)
    {
        SyntaxNode root = tree.GetRoot();
        HashSet<IMethodSymbol> generatedLogMethods = new(SymbolEqualityComparer.Default);
        foreach (MethodDeclarationSyntax method in root.DescendantNodes().OfType<MethodDeclarationSyntax>())
        {
            if (method.AttributeLists.Count > 0
                && model.GetDeclaredSymbol(method) is IMethodSymbol symbol
                && symbol.GetAttributes().Any(static attribute =>
                    attribute.AttributeClass?.ToDisplayString() == "Microsoft.Extensions.Logging.LoggerMessageAttribute"))
            {
                _ = generatedLogMethods.Add(symbol);
            }
        }

        foreach (MethodDeclarationSyntax declaration in root.DescendantNodes().OfType<MethodDeclarationSyntax>())
        {
            if (model.GetDeclaredSymbol(declaration) is not IMethodSymbol wrapper
                || !wrapper.Parameters.Any(static parameter => parameter.Type.SpecialType == SpecialType.System_String))
            {
                continue;
            }

            ControlFlowGraph? graph = null;
            foreach (InvocationExpressionSyntax invocation in declaration.DescendantNodes().OfType<InvocationExpressionSyntax>())
            {
                IMethodSymbol? sink = FindLoggingSink(model, invocation, generatedLogMethods, wrapper);
                if (sink is null)
                {
                    continue;
                }

                graph ??= ControlFlowGraph.Create(declaration, model);
                if (graph is null)
                {
                    continue;
                }

                HashSet<IParameterSymbol> reported = new(SymbolEqualityComparer.Default);
                for (int index = 0; index < invocation.ArgumentList.Arguments.Count; index++)
                {
                    ArgumentSyntax argument = invocation.ArgumentList.Arguments[index];
                    IParameterSymbol? target = argument.NameColon is { } name
                        ? sink.Parameters.FirstOrDefault(parameter => parameter.Name == name.Name.Identifier.ValueText)
                        : sink.Parameters.ElementAtOrDefault(index);
                    foreach (IParameterSymbol input in FindRawInputs(graph, argument, wrapper, target).OrderBy(static input => input.Ordinal))
                    {
                        if (!IsApprovedMetadata(input, wrapper, sink, target) && reported.Add(input))
                        {
                            yield return $"{tree.FilePath}:{wrapper.Name}:{input.Name}";
                        }
                    }
                }
            }
        }
    }

    private static IMethodSymbol? FindLoggingSink(
        SemanticModel model,
        InvocationExpressionSyntax invocation,
        HashSet<IMethodSymbol> generatedLogMethods,
        IMethodSymbol wrapper)
    {
        SymbolInfo info = model.GetSymbolInfo(invocation);
        if (info.Symbol is IMethodSymbol method)
        {
            if (generatedLogMethods.Contains(method.OriginalDefinition))
            {
                return method;
            }

            if (method.MethodKind == MethodKind.DelegateInvoke
                && method.Parameters.FirstOrDefault()?.Type.ToDisplayString() == "Microsoft.Extensions.Logging.ILogger"
                && model.GetSymbolInfo(invocation.Expression).Symbol is IParameterSymbol callback
                && SymbolEqualityComparer.Default.Equals(callback.ContainingSymbol, wrapper))
            {
                return method;
            }
        }

        return info.CandidateSymbols.OfType<IMethodSymbol>()
            .FirstOrDefault(candidate => generatedLogMethods.Contains(candidate.OriginalDefinition));
    }

    private static Inputs FindRawInputs(
        ControlFlowGraph graph,
        ArgumentSyntax query,
        IMethodSymbol wrapper,
        IParameterSymbol? target)
    {
        FlowState?[] exits = new FlowState[graph.Blocks.Length];
        FlowState wrapperInputs = new();
        foreach (IParameterSymbol parameter in wrapper.Parameters.Where(static parameter =>
            parameter.Type.SpecialType == SpecialType.System_String))
        {
            wrapperInputs.Add(parameter, EmptyInputs.Add(parameter));
        }

        // Each slot holds a finite set of parameter origins. Joining incoming edges keeps
        // possible origins, and a definite assignment replaces the value in its slot.
        Inputs result = EmptyInputs;
        bool changed;
        do
        {
            changed = false;
            foreach (BasicBlock block in graph.Blocks)
            {
                if (!block.IsReachable)
                {
                    continue;
                }

                FlowState state = EntryState(block);
                Transfer(block, state, observe: false);
                FlowState? previous = exits[block.Ordinal];
                if (previous is null || previous.Count != state.Count
                    || state.Any(item => !Read(previous, item.Key).SetEquals(item.Value)))
                {
                    exits[block.Ordinal] = state;
                    changed = true;
                }
            }
        }
        while (changed);

        foreach (BasicBlock block in graph.Blocks.Where(static block => block.IsReachable))
        {
            Transfer(block, EntryState(block), observe: true);
        }

        return result;

        FlowState EntryState(BasicBlock block)
        {
            if (block.Predecessors.IsEmpty)
            {
                return new FlowState(wrapperInputs);
            }

            FlowState state = new();
            foreach (ControlFlowBranch branch in block.Predecessors)
            {
                if (exits[branch.Source.Ordinal] is FlowState source)
                {
                    foreach ((object slot, Inputs origins) in source)
                    {
                        state[slot] = Read(state, slot).Union(origins);
                    }
                }
            }

            return state;
        }

        void Transfer(BasicBlock block, FlowState state, bool observe)
        {
            foreach (IOperation operation in block.Operations)
            {
                _ = Evaluate(operation, state, observe);
            }

            if (block.BranchValue is IOperation branch)
            {
                _ = Evaluate(branch, state, observe);
            }
        }

        Inputs Evaluate(IOperation operation, FlowState state, bool observe)
        {
            switch (operation)
            {
                case ILocalReferenceOperation local:
                    return Read(state, local.Local);
                case IParameterReferenceOperation parameter:
                    return Read(state, parameter.Parameter);
                case IFlowCaptureReferenceOperation reference:
                    return Read(state, reference.Id);
                case IFlowCaptureOperation capture:
                    Inputs captured = Evaluate(capture.Value, state, observe);
                    Write(state, capture.Id, captured);
                    return captured;
                case IDeconstructionAssignmentOperation deconstruction:
                    // Calculate every input before writing any variable. A tuple can swap aliases.
                    (IOperation Target, Inputs Value)[] assignments = [.. Deconstruct(deconstruction.Target, deconstruction.Value, state, observe)];
                    foreach ((IOperation slot, Inputs value) in assignments)
                    {
                        WriteTarget(state, slot, value);
                    }

                    return assignments.Aggregate(EmptyInputs, static (origins, assignment) => origins.Union(assignment.Value));
                case IAssignmentOperation assignment:
                    Inputs written = Evaluate(assignment.Value, state, observe);
                    if (assignment is not ISimpleAssignmentOperation)
                    {
                        written = written.Union(Evaluate(assignment.Target, state, observe));
                    }

                    WriteTarget(state, assignment.Target, written);
                    return written;
                case IInvocationOperation invocation:
                    Inputs invoked = invocation.Instance is null ? EmptyInputs : Evaluate(invocation.Instance, state, observe);
                    bool approved = IsApprovedSanitizer(invocation.TargetMethod, target);
                    bool hasPassThroughFallback = invocation.TargetMethod is { Name: "RoleCategory", Parameters.Length: 2 }
                        && invocation.TargetMethod.ContainingType.ToDisplayString() == WarningLog;
                    foreach (IArgumentOperation argument in invocation.Arguments)
                    {
                        Inputs argumentInputs = Evaluate(argument, state, observe);
                        if (!approved || (hasPassThroughFallback && argument.Parameter?.Ordinal != 0))
                        {
                            invoked = invoked.Union(argumentInputs);
                        }
                    }

                    return invoked;
                case IArgumentOperation argument:
                    Inputs observed = Evaluate(argument.Value, state, observe);
                    if (observe && argument.Syntax.Span == query.Span)
                    {
                        result = result.Union(observed);
                    }

                    return observed;
                case IAnonymousFunctionOperation or ILocalFunctionOperation:
                    return EmptyInputs;
            }

            Inputs children = EmptyInputs;
            foreach (IOperation child in operation.ChildOperations)
            {
                children = children.Union(Evaluate(child, state, observe));
            }

            return operation.ConstantValue.HasValue ? EmptyInputs : children;
        }

        IEnumerable<(IOperation Target, Inputs Value)> Deconstruct(
            IOperation targetSlot,
            IOperation source,
            FlowState state,
            bool observe)
        {
            if (targetSlot is IDeclarationExpressionOperation declaration)
            {
                return Deconstruct(declaration.Expression, source, state, observe);
            }

            if (targetSlot is ITupleOperation targets)
            {
                if (source is IConversionOperation conversion)
                {
                    return Deconstruct(targets, conversion.Operand, state, observe);
                }

                if (source is ITupleOperation values && values.Elements.Length == targets.Elements.Length)
                {
                    return targets.Elements.Zip(values.Elements).SelectMany(pair =>
                        Deconstruct(pair.First, pair.Second, state, observe));
                }

                // An opaque tuple is conservative. Its exact element is unknown in this method.
                Inputs value = Evaluate(source, state, observe);
                return TupleTargets(targets).Select(slot => (slot, value));
            }

            return [(targetSlot, Evaluate(source, state, observe))];
        }
    }

    private static IEnumerable<IOperation> TupleTargets(IOperation operation)
        => operation switch
        {
            IDeclarationExpressionOperation declaration => TupleTargets(declaration.Expression),
            ITupleOperation tuple => tuple.Elements.SelectMany(TupleTargets),
            _ => [operation],
        };

    private static Inputs Read(FlowState state, object slot)
        => state.GetValueOrDefault(slot, EmptyInputs);

    private static void Write(FlowState state, object slot, Inputs inputs)
    {
        if (inputs.IsEmpty)
        {
            _ = state.Remove(slot);
        }
        else
        {
            state[slot] = inputs;
        }
    }

    private static void WriteTarget(FlowState state, IOperation target, Inputs inputs)
    {
        switch (target)
        {
            case ILocalReferenceOperation local:
                Write(state, local.Local, inputs);
                break;
            case IParameterReferenceOperation parameter:
                Write(state, parameter.Parameter, inputs);
                break;
            case IFlowCaptureReferenceOperation capture:
                Write(state, capture.Id, inputs);
                break;
        }
    }

    private static bool IsApprovedSanitizer(IMethodSymbol method, IParameterSymbol? target)
        => (method.ContainingType.ToDisplayString(), method.Name) switch
        {
            (Pseudonymizer, "Pseudonymize" or "Hash") => true,
            (SecurityLog, "SanitizeIdentifier" or "BoundedClaimReason" or "BoundedDirection" or "BoundedReason") => true,
            (SecurityLog, "BoundedProviderKind") => target?.Name == "providerKind",
            (HotPathLog, "Digest" or "DigestIdentifier") => true,
            (HotPathLog, "Category") => target?.Name is
                "failureCategory" or "state" or "newState" or "from" or "to" or "reason" or "source" or "outcome" or "status" or "currentStatus",
            (WarningLog, "Digest" or "DiagnosticCode" or "DiagnosticCategory" or "EnumCategory") => true,
            (WarningLog, "RoleCategory") => method.Parameters.Length == 2,
            (WarningLog, "ExceptionCategory") => target?.Name == "exceptionType",
            // This low-severity family deliberately preserves bounded diagnostic text.
            (DiagnosticLog, "Bounded") => target?.ContainingType.ToDisplayString() == DiagnosticLog,
            _ => false,
        };

    private static bool IsApprovedMetadata(
        IParameterSymbol input,
        IMethodSymbol wrapper,
        IMethodSymbol sink,
        IParameterSymbol? target)
    {
        string owner = wrapper.ContainingType.ToDisplayString();
        return (owner, input.Name, target?.Name) switch
        {
            (WarningLog, "diagnosticId", "diagnosticId") or (HotPathLog, "diagnosticId", "diag")
                or (SecurityLog, "exceptionType", "exceptionType") => SymbolEqualityComparer.Default.Equals(
                    wrapper.ContainingType,
                    sink.ContainingType),
            (SecurityLog, "exceptionType", _) => wrapper.Name == "LogAuthorizationFailure"
                && sink.MethodKind == MethodKind.DelegateInvoke
                && target?.Ordinal == 4,
            _ => false,
        };
    }
}
