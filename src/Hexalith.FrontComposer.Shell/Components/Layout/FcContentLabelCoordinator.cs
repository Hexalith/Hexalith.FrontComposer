namespace Hexalith.FrontComposer.Shell.Components.Layout;

/// <summary>
/// Coordinates the accessible name of the shell's single content <c>main</c> landmark
/// (<c>#fc-main-content</c>) between a page's <see cref="FcContentLabel"/> declaration (which lives
/// inside <c>@ChildContent</c>, below the shell) and the shell that renders the landmark element
/// (handoff <c>frontcomposer-2026-06-19-page-header-landmarks-and-contract-hardening</c>, Requested
/// outcome 1/2).
/// </summary>
/// <remarks>
/// <para>
/// Instance-per-shell field cascaded as a fixed value, mirroring <see cref="FcPageLayoutCoordinator"/>
/// (the repo's established child→shell signalling pattern). A page drops
/// <c>&lt;FcContentLabel LabelledBy="@HeadingId" /&gt;</c> into its content to name the shell main
/// landmark by its visible route heading <b>without</b> an orphaned page-level <c>aria-labelledby</c>
/// on a non-landmark wrapper. The shell subscribes to <see cref="Changed"/> to re-render the
/// landmark's <c>aria-label</c> / <c>aria-labelledby</c>.
/// </para>
/// <para>
/// One explicit <see cref="FcContentLabel"/> declaration per page is supported. That declaration
/// wins over the automatic page label. The automatic slot has an owner so disposing the previous
/// page cannot clear a successor's name. Shell parameters are the fallback when neither slot is set.
/// </para>
/// </remarks>
internal sealed class FcContentLabelCoordinator {
    private (string? Label, string? LabelledBy) _explicit;
    private (string? Label, string? LabelledBy) _automatic;
    private FcPageContentLabel? _automaticOwner;

    /// <summary>
    /// Raised when <see cref="Label"/> or <see cref="LabelledBy"/> changes so the shell can re-render
    /// the content landmark's accessible name. The shell subscribes on init and unsubscribes on dispose.
    /// </summary>
    internal event Action? Changed;

    /// <summary>The effective page <c>aria-label</c> for the content landmark.</summary>
    internal string? Label => Effective.Label;

    /// <summary>The effective page <c>aria-labelledby</c> id reference for the content landmark.</summary>
    internal string? LabelledBy => Effective.LabelledBy;

    /// <summary>Whether a page has declared an accessible name for the content landmark.</summary>
    internal bool HasDeclaration => Effective is not (null, null);

    private (string? Label, string? LabelledBy) Effective => _explicit is (null, null) ? _automatic : _explicit;

    /// <summary>Sets the explicit accessible name from <see cref="FcContentLabel"/>.</summary>
    internal void Set(string? label, string? labelledBy) => Set(ref _explicit, label, labelledBy);

    /// <summary>Clears the explicit accessible name, retaining any automatic label.</summary>
    internal void Reset() => Set(null, null);

    /// <summary>Sets the automatic page label without overriding an explicit declaration.</summary>
    internal void SetAutomatic(FcPageContentLabel owner, string? label, string? labelledBy) {
        _automaticOwner = owner;
        Set(ref _automatic, label, labelledBy);
    }

    /// <summary>Clears the automatic label only if the disposing page still owns it.</summary>
    internal void ResetAutomatic(FcPageContentLabel owner) {
        if (ReferenceEquals(owner, _automaticOwner)) {
            _automaticOwner = null;
            Set(ref _automatic, null, null);
        }
    }

    private void Set(ref (string? Label, string? LabelledBy) declaration, string? label, string? labelledBy) {
        var before = Effective;
        declaration = (string.IsNullOrWhiteSpace(label) ? null : label,
            string.IsNullOrWhiteSpace(labelledBy) ? null : labelledBy);
        if (before != Effective) {
            Changed?.Invoke();
        }
    }
}
