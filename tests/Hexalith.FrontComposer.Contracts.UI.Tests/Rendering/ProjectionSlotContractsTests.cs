using System.Buffers.Binary;
using System.Reflection;
using System.Reflection.Emit;

using Hexalith.FrontComposer.Contracts.Attributes;
using Hexalith.FrontComposer.Contracts.Rendering;

using Microsoft.AspNetCore.Components;

using Shouldly;

using Xunit;

namespace Hexalith.FrontComposer.Contracts.UI.Tests.Rendering;

public sealed class ProjectionSlotContractsTests
{
    private static readonly (OpCode[] SingleByte, OpCode[] MultiByte) _opCodeTables = BuildOpCodeTables();

    [Fact]
    public void FieldSlotContext_SuppliedInputs_ExposesThem()
    {
        FieldDescriptor field = new("Priority", typeof(int).FullName!, false);
        RenderContext renderContext = new("tenant-a", "user-b", FcRenderMode.Server, DensityLevel.Compact, true) { IsDevMode = true };
        Projection projection = new(42);
        RenderFragment<FieldSlotContext<Projection, int>> fallback = static _ => static _ => { };

        FieldSlotContext<Projection, int> context = new(
            42, projection, field, renderContext, ProjectionRole.ActionQueue,
            DensityLevel.Compact, true, true, fallback);

        context.Value.ShouldBe(42);
        context.Parent.ShouldBe(projection);
        context.Field.ShouldBeSameAs(field);
        context.Field.UnsupportedTypeName.ShouldBeNull();
        (string name, string typeName, bool isNullable, _, _, _, _, _, _) = context.Field;
        name.ShouldBe("Priority");
        typeName.ShouldBe(typeof(int).FullName);
        isNullable.ShouldBeFalse();
        context.RenderContext.ShouldBeSameAs(renderContext);
        context.ProjectionRole.ShouldBe(ProjectionRole.ActionQueue);
        context.DensityLevel.ShouldBe(DensityLevel.Compact);
        context.IsReadOnly.ShouldBeTrue();
        context.IsDevMode.ShouldBeTrue();
        context.RenderDefault.ShouldBeSameAs(fallback);
    }

    [Fact]
    public void FieldSlotContext_NullRequiredArguments_Throws()
    {
        FieldDescriptor field = new("Priority", typeof(int).FullName!, false);
        RenderContext renderContext = new("tenant-a", "user-b", FcRenderMode.Server, DensityLevel.Comfortable, false);
        Projection projection = new(42);

        ArgumentNullException nullParent = Should.Throw<ArgumentNullException>(() => new FieldSlotContext<Projection, int>(42, null!, field, renderContext, null, DensityLevel.Comfortable, false, false, null));
        nullParent.ParamName.ShouldBe("parent");

        ArgumentNullException nullField = Should.Throw<ArgumentNullException>(() => new FieldSlotContext<Projection, int>(42, projection, null!, renderContext, null, DensityLevel.Comfortable, false, false, null));
        nullField.ParamName.ShouldBe("field");

        ArgumentNullException nullRenderContext = Should.Throw<ArgumentNullException>(() => new FieldSlotContext<Projection, int>(42, projection, field, null!, null, DensityLevel.Comfortable, false, false, null));
        nullRenderContext.ParamName.ShouldBe("renderContext");
    }

    [Fact]
    public void FieldSlotContext_ValueTypeParent_ExposesDefaultAndNonDefaultValues()
    {
        FieldDescriptor field = new("Priority", typeof(int).FullName!, false);
        RenderContext renderContext = new("tenant-a", "user-b", FcRenderMode.Server, DensityLevel.Compact, true) { IsDevMode = true };
        RenderFragment<FieldSlotContext<ValueProjection, int>> fallback = static _ => static _ => { };

        ValueProjection defaultParent = default;
        FieldSlotContext<ValueProjection, int> defaultContext = new(
            0, defaultParent, field, renderContext, null,
            DensityLevel.Comfortable, false, false, null);

        defaultContext.Value.ShouldBe(0);
        defaultContext.Parent.ShouldBe(defaultParent);
        defaultContext.Field.ShouldBeSameAs(field);
        defaultContext.RenderContext.ShouldBeSameAs(renderContext);
        defaultContext.ProjectionRole.ShouldBeNull();
        defaultContext.DensityLevel.ShouldBe(DensityLevel.Comfortable);
        defaultContext.IsReadOnly.ShouldBeFalse();
        defaultContext.IsDevMode.ShouldBeFalse();
        defaultContext.RenderDefault.ShouldBeNull();

        ValueProjection nonDefaultParent = new(42);
        FieldSlotContext<ValueProjection, int> nonDefaultContext = new(
            42, nonDefaultParent, field, renderContext, ProjectionRole.ActionQueue,
            DensityLevel.Compact, true, true, fallback);

        nonDefaultContext.Value.ShouldBe(42);
        nonDefaultContext.Parent.ShouldBe(nonDefaultParent);
        nonDefaultContext.Field.ShouldBeSameAs(field);
        nonDefaultContext.RenderContext.ShouldBeSameAs(renderContext);
        nonDefaultContext.ProjectionRole.ShouldBe(ProjectionRole.ActionQueue);
        nonDefaultContext.DensityLevel.ShouldBe(DensityLevel.Compact);
        nonDefaultContext.IsReadOnly.ShouldBeTrue();
        nonDefaultContext.IsDevMode.ShouldBeTrue();
        nonDefaultContext.RenderDefault.ShouldBeSameAs(fallback);

        ValueProjectionWithReference referenceStructParent = default;
        FieldSlotContext<ValueProjectionWithReference, string> referenceStructContext = new(
            null, referenceStructParent, field, renderContext, null,
            DensityLevel.Comfortable, false, false, null);

        referenceStructContext.Parent.ShouldBe(referenceStructParent);
    }

    [Fact]
    public void FieldSlotContext_NullableValueTypeParent_AcceptsValueAndRejectsNull()
    {
        FieldDescriptor field = new("Priority", typeof(int).FullName!, false);
        RenderContext renderContext = new("tenant-a", "user-b", FcRenderMode.Server, DensityLevel.Comfortable, false);

        ValueProjection? nullParent = null;
        ArgumentNullException nullException = Should.Throw<ArgumentNullException>(() =>
            new FieldSlotContext<ValueProjection?, int>(42, nullParent, field, renderContext, null, DensityLevel.Comfortable, false, false, null));
        nullException.ParamName.ShouldBe("parent");

        ValueProjection? defaultValueParent = default(ValueProjection);
        FieldSlotContext<ValueProjection?, int> defaultValueContext = new(
            0, defaultValueParent, field, renderContext, null, DensityLevel.Comfortable, false, false, null);
        defaultValueContext.Parent.HasValue.ShouldBeTrue();
        defaultValueContext.Parent.ShouldBe(defaultValueParent);

        ValueProjection? populatedParent = new ValueProjection(42);
        FieldSlotContext<ValueProjection?, int> populatedContext = new(
            42, populatedParent, field, renderContext, ProjectionRole.DetailRecord, DensityLevel.Compact, true, false, null);
        populatedContext.Parent.HasValue.ShouldBeTrue();
        populatedContext.Parent.ShouldBe(populatedParent);
    }

    [Fact]
    public void FieldSlotContext_ConstructorIl_ChecksParentNullWithoutEscapingBox()
    {
        Type genericType = typeof(FieldSlotContext<,>);
        ConstructorInfo constructor = genericType.GetConstructors().Single();
        byte[]? ilBytes = constructor.GetMethodBody()?.GetILAsByteArray();
        ilBytes.ShouldNotBeNull();

        List<(OpCode OpCode, int Token)> instructions = ReadInstructions(ilBytes);
        List<int> boxIndices = [];
        for (int i = 0; i < instructions.Count; i++)
        {
            if (instructions[i].OpCode == OpCodes.Box)
            {
                boxIndices.Add(i);
            }
        }

        // Guard against regressions back to ArgumentNullException.ThrowIfNull(parent), where
        // `box !TProjection` escapes into a method call and allocates on every value-type render.
        // An unconstrained generic `parent is null` check compiles to `box !TProjection` followed
        // directly by a null branch (Release) or `ldnull; ceq/cgt.un` (Debug), which RyuJIT
        // folds without heap allocation for structs and non-null Nullable<T>.
        boxIndices.Count.ShouldBe(1);

        int boxIndex = boxIndices[0];
        Type? boxedType = constructor.Module.ResolveType(
            instructions[boxIndex].Token,
            genericType.GetGenericArguments(),
            genericMethodArguments: null);
        boxedType.ShouldBe(genericType.GetGenericArguments()[0]);

        (boxIndex + 1).ShouldBeLessThan(instructions.Count);
        OpCode nextOpCode = instructions[boxIndex + 1].OpCode;
        bool isDirectNullBranch = nextOpCode == OpCodes.Brtrue_S
            || nextOpCode == OpCodes.Brtrue
            || nextOpCode == OpCodes.Brfalse_S
            || nextOpCode == OpCodes.Brfalse;
        bool isNullCompare = nextOpCode == OpCodes.Ldnull
            && (boxIndex + 2) < instructions.Count
            && (instructions[boxIndex + 2].OpCode == OpCodes.Ceq
                || instructions[boxIndex + 2].OpCode == OpCodes.Cgt_Un);

        (isDirectNullBranch || isNullCompare).ShouldBeTrue(
            $"Expected `box !TProjection` to be consumed immediately by a JIT-elided null check, but found `{nextOpCode}`.");
    }

    private static (OpCode[] SingleByte, OpCode[] MultiByte) BuildOpCodeTables()
    {
        OpCode[] singleByte = new OpCode[256];
        OpCode[] multiByte = new OpCode[256];
        foreach (FieldInfo field in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (field.GetValue(null) is not OpCode opCode)
            {
                continue;
            }

            ushort value = unchecked((ushort)opCode.Value);
            if (value < 0x100)
            {
                singleByte[value] = opCode;
            }
            else if ((value & 0xFF00) == 0xFE00)
            {
                multiByte[value & 0xFF] = opCode;
            }
        }

        return (singleByte, multiByte);
    }

    private static List<(OpCode OpCode, int Token)> ReadInstructions(byte[] il)
    {
        List<(OpCode OpCode, int Token)> instructions = [];
        int offset = 0;
        while (offset < il.Length)
        {
            byte code = il[offset++];
            OpCode opCode = code == 0xFE
                ? _opCodeTables.MultiByte[il[offset++]]
                : _opCodeTables.SingleByte[code];

            int token = 0;
            switch (opCode.OperandType)
            {
                case OperandType.InlineNone:
                    break;
                case OperandType.ShortInlineBrTarget:
                case OperandType.ShortInlineI:
                case OperandType.ShortInlineVar:
                    offset += 1;
                    break;
                case OperandType.InlineVar:
                    offset += 2;
                    break;
                case OperandType.InlineBrTarget:
                case OperandType.InlineField:
                case OperandType.InlineI:
                case OperandType.InlineMethod:
                case OperandType.InlineSig:
                case OperandType.InlineString:
                case OperandType.InlineTok:
                case OperandType.InlineType:
                case OperandType.ShortInlineR:
                    token = BinaryPrimitives.ReadInt32LittleEndian(il.AsSpan(offset, 4));
                    offset += 4;
                    break;
                case OperandType.InlineI8:
                case OperandType.InlineR:
                    offset += 8;
                    break;
                case OperandType.InlineSwitch:
                    int count = BinaryPrimitives.ReadInt32LittleEndian(il.AsSpan(offset, 4));
                    offset += 4 + (count * 4);
                    break;
                default:
                    throw new InvalidOperationException($"Unsupported IL operand type '{opCode.OperandType}' for opcode '{opCode}'.");
            }

            instructions.Add((opCode, token));
        }

        return instructions;
    }

    public sealed record Projection(int Priority);

    private readonly record struct ValueProjection(int Priority);

    private readonly record struct ValueProjectionWithReference(string? Label);
}
