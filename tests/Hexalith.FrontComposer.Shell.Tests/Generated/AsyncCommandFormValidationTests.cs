using System.Reflection;

using Bunit;

using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Shell.Components.Forms;
using Hexalith.FrontComposer.Shell.Services.Authorization;
using Hexalith.FrontComposer.Shell.State.PendingCommands;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Generated;

/// <summary>Exercises the asynchronous validation boundary in actual generated forms.</summary>
public sealed class AsyncCommandFormValidationTests : CommandRendererTestBase {
    [Fact]
    public async Task ServerValidationDetailWithEmptyFieldMessagesAppearsWithoutFieldLinks() {
        const string Detail = "Check that the amount is < 100.";
        ProblemDetailsPayload problem = ProblemDetailsPayload.Empty with {
            Title = "Validation failed",
            Detail = Detail,
            Status = 400,
            ValidationErrors = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal) {
                [nameof(TwoFieldCompactCommand.Name)] = [],
                [nameof(TwoFieldCompactCommand.Amount)] = [],
            },
        };
        ICommandServiceWithLifecycleObservations service = Substitute.For<ICommandServiceWithLifecycleObservations>();
        _ = service.DispatchAsync(Arg.Any<TwoFieldCompactCommand>(), Arg.Any<Action<CommandLifecycleObservation>?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<CommandResult>(new CommandValidationException(problem)));
        Services.Replace(ServiceDescriptor.Scoped<ICommandService>(_ => service));
        await InitializeStoreAsync();
        IRenderedComponent<TwoFieldCompactCommandForm> cut = Render<TwoFieldCompactCommandForm>(parameters => parameters
            .Add(component => component.InitialValue, new TwoFieldCompactCommand { Name = "Existing name", Amount = 7 }));

        cut.Find("form").Submit();

        cut.WaitForAssertion(() => {
            AngleSharp.Dom.IElement summary = cut.Find("[data-testid='fc-validation-summary']");
            summary.GetAttribute("data-fc-validation-kind").ShouldBe("client-validation");
            AngleSharp.Dom.IElement entry = summary.QuerySelectorAll("li").ShouldHaveSingleItem();
            entry.TextContent.Trim().ShouldBe(Detail);
            summary.QuerySelectorAll("a").ShouldBeEmpty();
        });
    }

    [Fact]
    public async Task EditContextReady_AsynchronousFailure_IsObservedByRenderer() {
        await InitializeStoreAsync();
        TwoFieldCompactCommand model = new() { Name = "Existing name", Amount = 7 };
        TaskCompletionSource release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        InvalidOperationException failure = new("EditContext-ready callback failed.");
        List<EditContext> receivedContexts = [];

        async Task OnEditContextReadyAsync(EditContext context) {
            receivedContexts.Add(context);
            context.NotifyFieldChanged(context.Field(nameof(TwoFieldCompactCommand.Name)));
            await release.Task.ConfigureAwait(true);
            throw failure;
        }

        try {
            IRenderedComponent<TwoFieldCompactCommandForm> cut = Render<TwoFieldCompactCommandForm>(parameters => parameters
                .Add(component => component.InitialValue, model)
                .Add(component => component.OnEditContextReady,
                    EventCallback.Factory.Create<EditContext>(this, OnEditContextReadyAsync)));

            EditContext context = receivedContexts.ShouldHaveSingleItem();
            context.Model.ShouldBeSameAs(model);
            cut.Instance.IsDirty.ShouldBeTrue();
            cut.FindComponent<EditForm>().Instance.EditContext.ShouldBeSameAs(context);
            Renderer.UnhandledException.IsCompleted.ShouldBeFalse();
        }
        finally {
            release.TrySetResult();
        }

        Exception observed = await Renderer.UnhandledException.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        observed.ShouldBeSameAs(failure);
        receivedContexts.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task EditContextReady_DisposedProtectedForm_DoesNotStartAuthorization() {
        ICommandAuthorizationEvaluator authorization = Substitute.For<ICommandAuthorizationEvaluator>();
        _ = authorization.EvaluateAsync(Arg.Any<CommandAuthorizationRequest>(), Arg.Any<CancellationToken>())
            .Returns(CommandAuthorizationDecision.Allowed("current-attempt"));
        Services.Replace(ServiceDescriptor.Scoped(_ => authorization));
        await InitializeStoreAsync();
        // Releasing on the renderer dispatcher schedules the lifecycle continuation before verification.
        TaskCompletionSource release = new();

        try {
            IRenderedComponent<ProtectedTwoFieldCompactCommandForm> cut = Render<ProtectedTwoFieldCompactCommandForm>(parameters => parameters
                .Add(component => component.InitialValue, new ProtectedTwoFieldCompactCommand { Name = "Existing name", Amount = 7 })
                .Add(component => component.OnEditContextReady,
                    EventCallback.Factory.Create<EditContext>(this, _ => release.Task)));
            _ = authorization.DidNotReceive().EvaluateAsync(Arg.Any<CommandAuthorizationRequest>(), Arg.Any<CancellationToken>());
            await cut.InvokeAsync(cut.Instance.Dispose);
        }
        finally {
            await Renderer.Dispatcher.InvokeAsync(() => { release.TrySetResult(); });
        }

        await Renderer.Dispatcher.InvokeAsync(() => {
            _ = authorization.DidNotReceive().EvaluateAsync(Arg.Any<CommandAuthorizationRequest>(), Arg.Any<CancellationToken>());
            Renderer.UnhandledException.IsCompleted.ShouldBeFalse();
        });
    }

    [Theory]
    [InlineData("valid", true)]
    [InlineData("invalid", false)]
    [InlineData("cancel-token", false)]
    [InlineData("dispose", false)]
    [InlineData("throw-cancellation", false)]
    [InlineData("replace-context", false)]
    public async Task PendingValidationOnlyCurrentValidAttemptDispatches(string outcome, bool shouldDispatch) {
        ICommandServiceWithLifecycleObservations service = Substitute.For<ICommandServiceWithLifecycleObservations>();
        _ = service.DispatchAsync(Arg.Any<TwoFieldCompactCommand>(), Arg.Any<Action<CommandLifecycleObservation>?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<CommandResult>(new CommandWarningException(
                CommandWarningKind.RateLimited, ProblemDetailsPayload.Empty, TimeSpan.FromSeconds(1))));
        Services.Replace(ServiceDescriptor.Scoped<ICommandService>(_ => service));
        await InitializeStoreAsync();
        EditContext? editContext = null;
        int beforeSubmitCalls = 0;
        IRenderedComponent<TwoFieldCompactCommandForm> cut = Render<TwoFieldCompactCommandForm>(parameters => parameters
            .Add(component => component.InitialValue, new TwoFieldCompactCommand { Name = "Valid name", Amount = 7 })
            .Add(component => component.BeforeSubmit, () => { beforeSubmitCalls++; return Task.CompletedTask; })
            .Add(component => component.OnEditContextReady,
                EventCallback.Factory.Create<EditContext>(this, readyContext => editContext = readyContext)));
        EditContext context = editContext.ShouldNotBeNull();
        ValidationMessageStore messages = new(context);
        TaskCompletionSource entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken validationToken = default;
        context.OnValidationRequested += (_, args) => args.AddAsyncValidator(async token => {
            validationToken = token;
            entered.TrySetResult();
            // Deliberately ignore cancellation: the form must still reject late completion.
            await release.Task.ConfigureAwait(false);
            if (outcome == "invalid") {
                messages.Add(new FieldIdentifier(context.Model, "Name"), "Async validation rejected the name.");
            }
            if (outcome == "throw-cancellation") {
                throw new OperationCanceledException(token);
            }
        });
        MethodInfo submitMethod = typeof(TwoFieldCompactCommandForm)
            .GetMethod("SubmitAsync", BindingFlags.Instance | BindingFlags.NonPublic).ShouldNotBeNull();
        Task submit = cut.InvokeAsync(() => (Task)submitMethod.Invoke(cut.Instance, [true])!);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        beforeSubmitCalls.ShouldBe(0);
        _ = service.DidNotReceive().DispatchAsync(Arg.Any<TwoFieldCompactCommand>(), Arg.Any<Action<CommandLifecycleObservation>?>(), Arg.Any<CancellationToken>());
        try {
            if (outcome == "dispose") {
                await cut.InvokeAsync(cut.Instance.Dispose);
                validationToken.IsCancellationRequested.ShouldBeTrue();
            }
            else if (outcome == "cancel-token") {
                var cts = (CancellationTokenSource)typeof(TwoFieldCompactCommandForm)
                    .GetField("_cts", BindingFlags.Instance | BindingFlags.NonPublic).ShouldNotBeNull().GetValue(cut.Instance)!;
                await cut.InvokeAsync(cts.Cancel);
                validationToken.IsCancellationRequested.ShouldBeTrue();
            }
            else if (outcome == "replace-context") {
                await cut.InvokeAsync(() => typeof(TwoFieldCompactCommandForm)
                    .GetField("_editContext", BindingFlags.Instance | BindingFlags.NonPublic).ShouldNotBeNull()
                    .SetValue(cut.Instance, new EditContext(new TwoFieldCompactCommand())));
            }
        }
        finally {
            release.TrySetResult();
        }
        await submit.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        beforeSubmitCalls.ShouldBe(shouldDispatch ? 1 : 0);
        _ = service.Received(shouldDispatch ? 1 : 0).DispatchAsync(Arg.Any<TwoFieldCompactCommand>(), Arg.Any<Action<CommandLifecycleObservation>?>(), Arg.Any<CancellationToken>());
        using CommandExecutionAdmission admission = Services.GetRequiredService<ICommandExecutionAdmissionGate>()
            .TryAcquire(new CommandExecutionAdmissionRequest("next-command", "Next command"));
        admission.IsAdmitted.ShouldBeTrue("every completed validation path must release its admission lease");
    }
    [Theory]
    [InlineData("hidden")]
    [InlineData("blocked")]
    public async Task AsynchronousHostCallbackKeepsSubmitOnRenderer(string callback) {
        ICommandServiceWithLifecycleObservations service = RegisterWarningService();
        await InitializeStoreAsync();
        TaskCompletionSource hostEntered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource hostRelease = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource validationEntered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource validationRelease = new(TaskCreationOptions.RunContinuationsAsynchronously);
        EditContext? editContext = null;
        async Task HostCallbackAsync() {
            hostEntered.TrySetResult();
            await hostRelease.Task.ConfigureAwait(false);
        }
        IRenderedComponent<TwoFieldCompactCommandForm> cut = Render<TwoFieldCompactCommandForm>(parameters => {
            parameters.Add(component => component.InitialValue, new TwoFieldCompactCommand { Name = "Valid name", Amount = 7 })
                .Add(component => component.OnEditContextReady,
                    EventCallback.Factory.Create<EditContext>(this, readyContext => editContext = readyContext));
            if (callback == "hidden") {
                parameters.Add(component => component.OnHiddenOutcome,
                    EventCallback.Factory.Create<string?>(this, _ => HostCallbackAsync()));
            }
            else {
                parameters.Add(component => component.OnBlockedSubmission,
                    EventCallback.Factory.Create<bool>(this, _ => HostCallbackAsync()));
            }
        });
        if (callback == "blocked") {
            typeof(TwoFieldCompactCommandForm).GetField("_hostBlockedOutcomePresented", BindingFlags.Instance | BindingFlags.NonPublic)!
                .SetValue(cut.Instance, true);
        }
        editContext.ShouldNotBeNull().OnValidationRequested += (_, args) => args.AddAsyncValidator(async _ => {
            validationEntered.TrySetResult();
            await validationRelease.Task.ConfigureAwait(false);
        });
        Task submit = InvokeSubmitAsync(cut);
        await hostEntered.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        validationEntered.Task.IsCompleted.ShouldBeFalse();
        hostRelease.TrySetResult();
        await validationEntered.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        _ = service.DidNotReceive().DispatchAsync(Arg.Any<TwoFieldCompactCommand>(), Arg.Any<Action<CommandLifecycleObservation>?>(), Arg.Any<CancellationToken>());
        validationRelease.TrySetResult();
        await submit.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        _ = service.Received(1).DispatchAsync(Arg.Any<TwoFieldCompactCommand>(), Arg.Any<Action<CommandLifecycleObservation>?>(), Arg.Any<CancellationToken>());
        Renderer.UnhandledException.IsCompleted.ShouldBeFalse();
    }

    [Fact]
    public async Task FieldChangeInvalidatesPendingValidationAndFreshRetryDispatchesValidatedValues() {
        ICommandServiceWithLifecycleObservations service = RegisterWarningService();
        await InitializeStoreAsync();
        TwoFieldCompactCommand model = new() { Name = "Original valid name", Amount = 7 };
        EditContext? editContext = null;
        IRenderedComponent<TwoFieldCompactCommandForm> cut = Render<TwoFieldCompactCommandForm>(parameters => parameters
            .Add(component => component.InitialValue, model)
            .Add(component => component.OnEditContextReady,
                EventCallback.Factory.Create<EditContext>(this, readyContext => editContext = readyContext)));
        EditContext context = editContext.ShouldNotBeNull();
        TaskCompletionSource entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        List<string?> validatedNames = [];
        context.OnValidationRequested += (_, args) => args.AddAsyncValidator(async _ => {
            validatedNames.Add(model.Name);
            if (validatedNames.Count == 1) {
                entered.TrySetResult();
                await release.Task.ConfigureAwait(false);
            }
        });
        Task first = InvokeSubmitAsync(cut);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        await cut.InvokeAsync(() => {
            model.Name = "Changed valid name";
            context.NotifyFieldChanged(new FieldIdentifier(model, nameof(model.Name)));
        });
        release.TrySetResult();
        await first.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        _ = service.DidNotReceive().DispatchAsync(Arg.Any<TwoFieldCompactCommand>(), Arg.Any<Action<CommandLifecycleObservation>?>(), Arg.Any<CancellationToken>());
        using (CommandExecutionAdmission admission = Services.GetRequiredService<ICommandExecutionAdmissionGate>()
            .TryAcquire(new CommandExecutionAdmissionRequest("next-command", "Next command"))) {
            admission.IsAdmitted.ShouldBeTrue();
        }
        await InvokeSubmitAsync(cut).WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        validatedNames.ShouldBe(["Original valid name", "Changed valid name"]);
        _ = service.Received(1).DispatchAsync(Arg.Is<TwoFieldCompactCommand>(command => command.Name == "Changed valid name"),
            Arg.Any<Action<CommandLifecycleObservation>?>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("first-authorization")]
    [InlineData("before-submit")]
    [InlineData("second-authorization")]
    public async Task FieldChangeAfterValidationRequiresFreshRetry(string boundary) {
        ICommandServiceWithLifecycleObservations service = Substitute.For<ICommandServiceWithLifecycleObservations>();
        _ = service.DispatchAsync(Arg.Any<ProtectedTwoFieldCompactCommand>(), Arg.Any<Action<CommandLifecycleObservation>?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<CommandResult>(new CommandWarningException(
                CommandWarningKind.RateLimited, ProblemDetailsPayload.Empty, TimeSpan.FromSeconds(1))));
        Services.Replace(ServiceDescriptor.Scoped<ICommandService>(_ => service));
        TaskCompletionSource entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource release = new(TaskCreationOptions.RunContinuationsAsynchronously);
        bool submitting = false;
        int authorizationCalls = 0;
        int beforeSubmitCalls = 0;
        ICommandAuthorizationEvaluator authorization = Substitute.For<ICommandAuthorizationEvaluator>();
        _ = authorization.EvaluateAsync(Arg.Any<CommandAuthorizationRequest>(), Arg.Any<CancellationToken>())
            .Returns(async _ => {
                if (submitting) {
                    authorizationCalls++;
                    if (boundary == "first-authorization" && authorizationCalls == 1
                        || boundary == "second-authorization" && authorizationCalls == 2) {
                        entered.TrySetResult();
                        await release.Task.ConfigureAwait(false);
                    }
                }
                return CommandAuthorizationDecision.Allowed("current-attempt");
            });
        Services.Replace(ServiceDescriptor.Scoped(_ => authorization));
        await InitializeStoreAsync();
        ProtectedTwoFieldCompactCommand model = new() { Name = "Original valid name", Amount = 7 };
        EditContext? editContext = null;
        IRenderedComponent<ProtectedTwoFieldCompactCommandForm> cut = Render<ProtectedTwoFieldCompactCommandForm>(parameters => parameters
            .Add(component => component.InitialValue, model)
            .Add(component => component.OnEditContextReady,
                EventCallback.Factory.Create<EditContext>(this, readyContext => editContext = readyContext))
            .Add(component => component.BeforeSubmit, async () => {
                beforeSubmitCalls++;
                if (boundary == "before-submit" && beforeSubmitCalls == 1) {
                    entered.TrySetResult();
                    await release.Task.ConfigureAwait(false);
                }
            }));
        EditContext context = editContext.ShouldNotBeNull();
        List<string?> validatedNames = [];
        context.OnValidationRequested += (_, args) => args.AddAsyncValidator(_ => {
            validatedNames.Add(model.Name);
            return Task.CompletedTask;
        });
        MethodInfo submitMethod = typeof(ProtectedTwoFieldCompactCommandForm)
            .GetMethod("SubmitAsync", BindingFlags.Instance | BindingFlags.NonPublic).ShouldNotBeNull();
        submitting = true;
        Task first = cut.InvokeAsync(() => (Task)submitMethod.Invoke(cut.Instance, [true])!);
        try {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
            validatedNames.ShouldBe(["Original valid name"]);
            await cut.InvokeAsync(() => {
                model.Name = "Changed valid name";
                context.NotifyFieldChanged(new FieldIdentifier(model, nameof(model.Name)));
            });
        }
        finally {
            release.TrySetResult();
        }
        await first.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        _ = service.DidNotReceive().DispatchAsync(Arg.Any<ProtectedTwoFieldCompactCommand>(), Arg.Any<Action<CommandLifecycleObservation>?>(), Arg.Any<CancellationToken>());
        using (CommandExecutionAdmission admission = Services.GetRequiredService<ICommandExecutionAdmissionGate>()
            .TryAcquire(new CommandExecutionAdmissionRequest("next-command", "Next command"))) {
            admission.IsAdmitted.ShouldBeTrue("a superseded validation must release admission for a fresh attempt");
        }
        await cut.InvokeAsync(() => (Task)submitMethod.Invoke(cut.Instance, [true])!)
            .WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        validatedNames.ShouldBe(["Original valid name", "Changed valid name"]);
        _ = service.Received(1).DispatchAsync(Arg.Is<ProtectedTwoFieldCompactCommand>(command => command.Name == "Changed valid name"),
            Arg.Any<Action<CommandLifecycleObservation>?>(), Arg.Any<CancellationToken>());
    }

    private ICommandServiceWithLifecycleObservations RegisterWarningService() {
        ICommandServiceWithLifecycleObservations service = Substitute.For<ICommandServiceWithLifecycleObservations>();
        _ = service.DispatchAsync(Arg.Any<TwoFieldCompactCommand>(), Arg.Any<Action<CommandLifecycleObservation>?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<CommandResult>(new CommandWarningException(
                CommandWarningKind.RateLimited, ProblemDetailsPayload.Empty, TimeSpan.FromSeconds(1))));
        Services.Replace(ServiceDescriptor.Scoped<ICommandService>(_ => service));
        return service;
    }

    private static Task InvokeSubmitAsync(IRenderedComponent<TwoFieldCompactCommandForm> cut)
        => cut.InvokeAsync(() => (Task)typeof(TwoFieldCompactCommandForm)
            .GetMethod("SubmitAsync", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(cut.Instance, [true])!);

    [Fact]
    public async Task ExternalEditContextSynchronizesModelResetAndArmsAbandonmentGuard() {
        FakeTimeProvider time = new(new DateTimeOffset(2026, 6, 4, 12, 0, 0, TimeSpan.Zero));
        Services.Replace(ServiceDescriptor.Singleton<TimeProvider>(time));
        await InitializeStoreAsync();

        TwoFieldCompactCommand firstModel = new() { Name = "First", Amount = 1 };
        EditContext firstContext = new(firstModel);
        List<EditContext> readyContexts = [];
        IRenderedComponent<FcFormAbandonmentGuard> guardCut = Render<FcFormAbandonmentGuard>(parameters => parameters
            .Add(component => component.EditContext, firstContext)
            .AddChildContent<TwoFieldCompactCommandForm>(child => child
                .Add(form => form.InitialValue, firstModel)
                .Add(form => form.EditContext, firstContext)
                .Add(form => form.OnEditContextReady,
                    EventCallback.Factory.Create<EditContext>(this, readyContexts.Add))));

        IRenderedComponent<TwoFieldCompactCommandForm> formCut = guardCut.FindComponent<TwoFieldCompactCommandForm>();
        guardCut.Instance.EditContext.ShouldBeSameAs(firstContext);
        formCut.FindComponent<EditForm>().Instance.EditContext.ShouldBeSameAs(firstContext);
        readyContexts.ShouldHaveSingleItem().ShouldBeSameAs(firstContext);

        // Introduce an invalid numeric text buffer and dirty state before resetting the form.
        formCut.Find("fluent-text-input[name='Amount']").Change("not-a-number");
        formCut.Instance.IsDirty.ShouldBeTrue();

        TwoFieldCompactCommand secondModel = new() { Name = "Second", Amount = 42 };
        EditContext secondContext = new(secondModel);
        guardCut.Render(parameters => parameters
            .Add(component => component.EditContext, secondContext)
            .AddChildContent<TwoFieldCompactCommandForm>(child => child
                .Add(form => form.InitialValue, secondModel)
                .Add(form => form.EditContext, secondContext)));

        guardCut.Instance.EditContext.ShouldBeSameAs(secondContext);
        formCut.FindComponent<EditForm>().Instance.EditContext.ShouldBeSameAs(secondContext);
        formCut.Instance.IsDirty.ShouldBeFalse();
        formCut.Find("fluent-text-input[name='Name']").GetAttribute("value").ShouldBe("Second");
        formCut.Find("fluent-text-input[name='Amount']").GetAttribute("value").ShouldBe("42");

        // Editing the fresh model must dirty the new context and arm the guard cleanly.
        formCut.Find("fluent-text-input[name='Name']").Change("Second edited");
        secondModel.Name.ShouldBe("Second edited");
        secondContext.IsModified().ShouldBeTrue();
        formCut.Instance.IsDirty.ShouldBeTrue();
        firstContext.IsModified().ShouldBeTrue();
        firstModel.Name.ShouldBe("First");
    }

    [Fact]
    public async Task ExternalEditContextRejectsMismatchedModelTypeOrInitialValue() {
        await InitializeStoreAsync();

        EditContext wrongTypeContext = new(new OneFieldInlineCommand());
        _ = Should.Throw<InvalidOperationException>(() => Render<TwoFieldCompactCommandForm>(parameters => parameters
            .Add(form => form.EditContext, wrongTypeContext)));

        TwoFieldCompactCommand modelA = new() { Name = "A" };
        TwoFieldCompactCommand modelB = new() { Name = "B" };
        _ = Should.Throw<InvalidOperationException>(() => Render<TwoFieldCompactCommandForm>(parameters => parameters
            .Add(form => form.InitialValue, modelA)
            .Add(form => form.EditContext, new EditContext(modelB))));
    }

}
