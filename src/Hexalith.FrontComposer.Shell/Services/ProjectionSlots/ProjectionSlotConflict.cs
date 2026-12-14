using Hexalith.FrontComposer.Contracts.Attributes;

namespace Hexalith.FrontComposer.Shell.Services.ProjectionSlots;

/// <summary>Identifies a Level 3 slot with competing registrations.</summary>
/// <param name="ProjectionType">The projection CLR type.</param>
/// <param name="Role">The registration role, or <see langword="null"/> for any role.</param>
/// <param name="FieldName">The field name.</param>
internal readonly record struct ProjectionSlotConflict(Type ProjectionType, ProjectionRole? Role, string FieldName);
