using System.Net;
using System.Text;
using System.Text.Json;

using Hexalith.FrontComposer.Contracts;
using Hexalith.FrontComposer.Contracts.Attributes;
using Hexalith.FrontComposer.Contracts.Communication;
using Hexalith.FrontComposer.Contracts.Lifecycle;
using Hexalith.FrontComposer.Contracts.Rendering;
using Hexalith.FrontComposer.Shell.Infrastructure.EventStore;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using Shouldly;

namespace Hexalith.FrontComposer.Shell.Tests.Infrastructure.EventStore;

public sealed class EventStoreClientTests {
    [Fact]
    public async Task StalledInitialAcceptedBodyUsesOneHeaderAnchoredRecoveryDeadline()
    {
        FakeTimeProvider time = new();
        StallingAcceptedContent body = new();
        RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.Accepted) { Content = body });
        EventStoreCommandClient sut = new(new SingleClientFactory(handler), Options(), new FixedUlidFactory(),
            new TestUserContextAccessor("acme", "alice"), EventStoreTestSupport.CreateClassifier(),
            NullLogger<EventStoreCommandClient>.Instance,
            Microsoft.Extensions.Options.Options.Create(new FcShellOptions { CommandDispatchRetryAttempts = 1 }), time);
        List<CommandLifecycleObservation> observations = [];
        Task<CommandResult> dispatch = ((ICommandServiceWithLifecycleObservations)sut).DispatchAsync(
            new ShipOrderCommand(), observations.Add, TestContext.Current.CancellationToken);
        await body.ReadAttempted.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken).ConfigureAwait(true);
        observations.ShouldHaveSingleItem().State.ShouldBe(CommandLifecycleState.Syncing);
        time.Advance(TimeSpan.FromMilliseconds(1999));
        dispatch.IsCompleted.ShouldBeFalse();
        time.Advance(TimeSpan.FromMilliseconds(1));
        CommandResult accepted = await dispatch.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken).ConfigureAwait(true);
        accepted.Status.ShouldBe(CommandResultStatus.Accepted);
        accepted.MessageId.ShouldBe("01HVTESTULID");
        accepted.CorrelationId.ShouldBeNull();
        handler.Requests.Count.ShouldBe(1);
    }

    [Fact]
    public async Task CommandClient_AcceptedTypedDispatchEmitsExactlyOneSyncingObservationUsingInjectedClock() {
        DateTimeOffset now = new(2026, 8, 13, 12, 0, 0, TimeSpan.Zero);
        RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.Accepted));
        EventStoreCommandClient sut = new(
            new SingleClientFactory(handler),
            Options(),
            new FixedUlidFactory(),
            new TestUserContextAccessor("acme", "alice"),
            EventStoreTestSupport.CreateClassifier(),
            NullLogger<EventStoreCommandClient>.Instance,
            shellOptions: null,
            timeProvider: new FakeTimeProvider(now));
        List<CommandLifecycleObservation> observations = [];

        CommandResult result = await ((ICommandServiceWithLifecycleObservations)sut).DispatchAsync(
            new ShipOrderCommand(),
            observations.Add,
            TestContext.Current.CancellationToken);

        result.Status.ShouldBe(CommandResultStatus.Accepted);
        CommandLifecycleObservation observation = observations.Single();
        observation.State.ShouldBe(CommandLifecycleState.Syncing);
        observation.MessageId.ShouldBe(result.MessageId);
        observation.Materiality.ShouldBe(CommandMateriality.Unknown);
        observation.ObservedAt.ShouldBe(now);
    }

    [Fact]
    public async Task CommandClient_AcceptedTypedDispatchSurvivesThrowingObserver() {
        RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.Accepted));
        EventStoreCommandClient sut = new(
            new SingleClientFactory(handler),
            Options(),
            new FixedUlidFactory(),
            new TestUserContextAccessor("acme", "alice"),
            EventStoreTestSupport.CreateClassifier(),
            NullLogger<EventStoreCommandClient>.Instance);

        CommandResult result = await ((ICommandServiceWithLifecycleObservations)sut).DispatchAsync(
            new ShipOrderCommand(),
            _ => throw new InvalidOperationException("observer unavailable"),
            TestContext.Current.CancellationToken);

        result.Status.ShouldBe(CommandResultStatus.Accepted);
        result.MessageId.ShouldBe("01HVTESTULID");
    }

    [Fact]
    public async Task CommandClient_AcceptedTypedDispatchSurvivesThrowingClock() {
        RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.Accepted));
        EventStoreCommandClient sut = new(
            new SingleClientFactory(handler),
            Options(),
            new FixedUlidFactory(),
            new TestUserContextAccessor("acme", "alice"),
            EventStoreTestSupport.CreateClassifier(),
            NullLogger<EventStoreCommandClient>.Instance,
            shellOptions: null,
            timeProvider: new ThrowingTimeProvider());
        List<CommandLifecycleObservation> observations = [];

        CommandResult result = await ((ICommandServiceWithLifecycleObservations)sut).DispatchAsync(
            new ShipOrderCommand(),
            observations.Add,
            TestContext.Current.CancellationToken);

        result.Status.ShouldBe(CommandResultStatus.Accepted);
        CommandLifecycleObservation observation = observations.Single();
        observation.State.ShouldBe(CommandLifecycleState.Syncing);
        observation.MessageId.ShouldBe(result.MessageId);
        observation.Materiality.ShouldBe(CommandMateriality.Unknown);
        observation.ObservedAt.ShouldBeNull();
    }

    [Fact]
    public async Task CommandClient_AcceptedTypedDispatchPropagatesFatalObserverFailure() {
        EventStoreCommandClient sut = new(
            new SingleClientFactory(new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.Accepted))),
            Options(),
            new FixedUlidFactory(),
            new TestUserContextAccessor("acme", "alice"),
            EventStoreTestSupport.CreateClassifier(),
            NullLogger<EventStoreCommandClient>.Instance);

        _ = await Should.ThrowAsync<OutOfMemoryException>(() =>
            ((ICommandServiceWithLifecycleObservations)sut).DispatchAsync(
                new ShipOrderCommand(),
                _ => ThrowFatal<object?>(),
                TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task CommandClient_AcceptedTypedDispatchPropagatesFatalClockFailure() {
        EventStoreCommandClient sut = new(
            new SingleClientFactory(new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.Accepted))),
            Options(),
            new FixedUlidFactory(),
            new TestUserContextAccessor("acme", "alice"),
            EventStoreTestSupport.CreateClassifier(),
            NullLogger<EventStoreCommandClient>.Instance,
            shellOptions: null,
            timeProvider: new FatalThrowingTimeProvider());

        _ = await Should.ThrowAsync<OutOfMemoryException>(() =>
            ((ICommandServiceWithLifecycleObservations)sut).DispatchAsync(
                new ShipOrderCommand(),
                _ => { },
                TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task CommandClient_PostsCamelCaseAcceptedRequest_ToDefaultCommandPath() {
        RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.Accepted) {
            Content = new StringContent(
                """{"correlationId":"corr-1","resultPayload":null,"messageId":"01HVTESTULID"}""",
                Encoding.UTF8,
                "application/json"),
            Headers = {
                Location = new Uri("https://eventstore.test/api/v1/commands/status/01HVTESTULID"),
                RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(1)),
            },
        });
        EventStoreCommandClient sut = new(
            new SingleClientFactory(handler),
            Options(),
            new FixedUlidFactory(),
            new TestUserContextAccessor("acme", "alice"),
            EventStoreTestSupport.CreateClassifier(),
            NullLogger<EventStoreCommandClient>.Instance);

        CommandResult result = await sut.DispatchAsync(new ShipOrderCommand(), TestContext.Current.CancellationToken);

        result.MessageId.ShouldBe("01HVTESTULID");
        result.Status.ShouldBe("Accepted");
        result.CorrelationId.ShouldBe("corr-1");
        result.RetryAfter.ShouldBe(TimeSpan.FromSeconds(1));
        result.Location!.AbsolutePath.ShouldEndWith("/01HVTESTULID");
        handler.Requests.Single().Method.ShouldBe(HttpMethod.Post);
        handler.Requests.Single().RequestUri!.PathAndQuery.ShouldBe("/api/v1/commands");
        handler.Requests.Single().Headers.Authorization!.Scheme.ShouldBe("Bearer");
        handler.ObservedToken.CanBeCanceled.ShouldBeTrue();
        string body = handler.Bodies.Single();
        using var document = JsonDocument.Parse(body);
        document.RootElement.GetProperty("messageId").GetString().ShouldBe("01HVTESTULID");
        document.RootElement.GetProperty("tenant").GetString().ShouldBe("acme");
        document.RootElement.GetProperty("domain").GetString().ShouldBe("orders");
        document.RootElement.GetProperty("aggregateId").GetString().ShouldBe("order-1");
        document.RootElement.GetProperty("payload").GetProperty("quantity").GetInt32().ShouldBe(3);
    }

    [Fact]
    public async Task CommandClient_EmptyRequiredTokenFailsBeforeSend() {
        RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.Accepted));
        EventStoreOptions options = Options().Value;
        options.AccessTokenProvider = _ => ValueTask.FromResult<string?>(null);
        EventStoreCommandClient sut = new(
            new SingleClientFactory(handler),
            Microsoft.Extensions.Options.Options.Create(options),
            new FixedUlidFactory(),
            new TestUserContextAccessor("acme", "alice"),
            EventStoreTestSupport.CreateClassifier(),
            NullLogger<EventStoreCommandClient>.Instance);

        _ = await Should.ThrowAsync<InvalidOperationException>(
            async () => await sut.DispatchAsync(new ShipOrderCommand(), TestContext.Current.CancellationToken).ConfigureAwait(true)).ConfigureAwait(true);

        handler.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task CommandClient_HonorsConfiguredCommandPath() {
        RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.Accepted) {
            Content = new StringContent("""{"correlationId":"corr-1"}""", Encoding.UTF8, "application/json"),
        });
        EventStoreOptions options = Options().Value;
        options.CommandEndpointPath = "/custom/commands";
        EventStoreCommandClient sut = new(
            new SingleClientFactory(handler),
            Microsoft.Extensions.Options.Options.Create(options),
            new FixedUlidFactory(),
            new TestUserContextAccessor("acme", "alice"),
            EventStoreTestSupport.CreateClassifier(),
            NullLogger<EventStoreCommandClient>.Instance);

        _ = await sut.DispatchAsync(new ShipOrderCommand(), TestContext.Current.CancellationToken);

        handler.Requests.Single().RequestUri!.PathAndQuery.ShouldBe("/custom/commands");
    }

    [Fact]
    public async Task CommandClient_RejectsOversizedBody_BeforeSend() {
        RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.Accepted));
        EventStoreOptions options = Options().Value;
        options.MaxRequestBytes = 1;
        EventStoreCommandClient sut = new(
            new SingleClientFactory(handler),
            Microsoft.Extensions.Options.Options.Create(options),
            new FixedUlidFactory(),
            new TestUserContextAccessor("acme", "alice"),
            EventStoreTestSupport.CreateClassifier(),
            NullLogger<EventStoreCommandClient>.Instance);

        _ = await Should.ThrowAsync<InvalidOperationException>(
            async () => await sut.DispatchAsync(new ShipOrderCommand(), TestContext.Current.CancellationToken).ConfigureAwait(true)).ConfigureAwait(true);

        handler.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task QueryClient_SendsEtags_AndReturnsNotModifiedOn304() {
        RecordingHandler handler = new(request => {
            request.Headers.GetValues("If-None-Match").ShouldBe(["\"etag-1\"", "\"etag-2\""]);
            return new HttpResponseMessage(HttpStatusCode.NotModified) {
                Headers = { ETag = new System.Net.Http.Headers.EntityTagHeaderValue("\"etag-2\"") },
            };
        });
        EventStoreQueryClient sut = new(
            new SingleClientFactory(handler),
            Options(),
            new TestUserContextAccessor("acme", "alice"),
            EventStoreTestSupport.CreateClassifier(),
            new EventStoreTestSupport.NoCache(),
            new EventStoreTestSupport.RecordingAuthRedirector(),
            NullLogger<EventStoreQueryClient>.Instance);

        QueryResult<OrderProjection> result = await sut.QueryAsync<OrderProjection>(
            QueryRequest.Create(
                Criteria: new ProjectionQuery("orders"),
                TenantId: "acme",
                Domain: "orders",
                AggregateId: "order-1",
                QueryType: "GetOrders",
                ETags: ["\"etag-1\"", "\"etag-2\""]),
            TestContext.Current.CancellationToken);

        result.IsNotModified.ShouldBeTrue();
        result.ETag.ShouldBe("\"etag-2\"");
        handler.Requests.Single().RequestUri!.PathAndQuery.ShouldBe("/api/v1/queries");
    }

    [Fact]
    public async Task QueryClient_CanonicalCriteria_MapToUnchangedEventStorePayload() {
        RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.OK) {
            Content = new StringContent("""{"payload":[]}""", Encoding.UTF8, "application/json"),
        });
        EventStoreQueryClient sut = new(
            new SingleClientFactory(handler),
            Options(),
            new TestUserContextAccessor("acme", "alice"),
            EventStoreTestSupport.CreateClassifier(),
            new EventStoreTestSupport.NoCache(),
            new EventStoreTestSupport.RecordingAuthRedirector(),
            NullLogger<EventStoreQueryClient>.Instance);
        QueryRequest request = QueryRequest.Create(
            new ProjectionQuery(
                "orders",
                Skip: 2,
                Take: 25,
                ColumnFilters: new Dictionary<string, string>(StringComparer.Ordinal) { ["Status"] = "Open" },
                StatusFilters: ["Open", "Pending"],
                SearchQuery: "needle",
                SortColumn: "CreatedAt",
                SortDescending: true),
            "acme",
            ETag: "\"caller-etag\"",
            Domain: "orders",
            AggregateId: "order-1",
            QueryType: "GetOrders");

        _ = await sut.QueryAsync<OrderProjection>(request, TestContext.Current.CancellationToken);

        handler.Requests.Single().Headers.GetValues("If-None-Match").ShouldBe(["\"caller-etag\""]);
        using JsonDocument document = JsonDocument.Parse(handler.Bodies.Single());
        JsonElement payload = document.RootElement.GetProperty("payload");
        payload.GetProperty("filter").ValueKind.ShouldBe(JsonValueKind.Null);
        payload.GetProperty("skip").GetInt32().ShouldBe(2);
        payload.GetProperty("take").GetInt32().ShouldBe(25);
        payload.GetProperty("columnFilters").GetProperty("Status").GetString().ShouldBe("Open");
        payload.GetProperty("statusFilters").EnumerateArray().Select(value => value.GetString()).ShouldBe(["Open", "Pending"]);
        payload.GetProperty("searchQuery").GetString().ShouldBe("needle");
        payload.GetProperty("sortColumn").GetString().ShouldBe("CreatedAt");
        payload.GetProperty("sortDescending").GetBoolean().ShouldBeTrue();
    }

    [Fact]
    public async Task QueryClient_DefaultCriteria_OmitsSyntheticPayload() {
        RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.OK) {
            Content = new StringContent(
                """{"correlationId":"corr-query","payload":[],"success":true,"metadata":null}""",
                Encoding.UTF8,
                "application/json"),
        });
        EventStoreQueryClient sut = new(
            new SingleClientFactory(handler),
            Options(),
            new TestUserContextAccessor("acme", "alice"),
            EventStoreTestSupport.CreateClassifier(),
            new EventStoreTestSupport.NoCache(),
            new EventStoreTestSupport.RecordingAuthRedirector(),
            NullLogger<EventStoreQueryClient>.Instance);

        _ = await sut.QueryAsync<OrderProjection>(
            QueryRequest.Create(
                Criteria: new ProjectionQuery("orders"),
                TenantId: "acme",
                Domain: "orders",
                AggregateId: "order-1",
                QueryType: "GetOrders"),
            TestContext.Current.CancellationToken);

        using JsonDocument document = JsonDocument.Parse(handler.Bodies.Single());
        document.RootElement.GetProperty("payload").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task QueryClientPreservesExplicitZeroTakeForCountOnlyQueries()
    {
        RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
                """{"correlationId":"corr-count","payload":[],"success":true,"metadata":{"paging":{"pageSize":0,"totalCount":73}}}""",
                Encoding.UTF8,
                "application/json"),
        });
        EventStoreQueryClient sut = new(
            new SingleClientFactory(handler),
            Options(),
            new TestUserContextAccessor("acme", "alice"),
            EventStoreTestSupport.CreateClassifier(),
            new EventStoreTestSupport.NoCache(),
            new EventStoreTestSupport.RecordingAuthRedirector(),
            NullLogger<EventStoreQueryClient>.Instance);

        QueryResult<OrderProjection> result = await sut.QueryAsync<OrderProjection>(
            QueryRequest.Create(
                Criteria: new ProjectionQuery("orders", Take: 0),
                TenantId: "acme",
                Domain: "orders",
                AggregateId: "order-1",
                QueryType: "GetOrders"),
            TestContext.Current.CancellationToken);

        using JsonDocument document = JsonDocument.Parse(handler.Bodies.ShouldHaveSingleItem());
        JsonElement payload = document.RootElement.GetProperty("payload");
        payload.ValueKind.ShouldBe(JsonValueKind.Object);
        JsonElement take = payload.GetProperty("take");
        take.ValueKind.ShouldBe(JsonValueKind.Number);
        take.GetInt32().ShouldBe(0);
        result.Items.ShouldBeEmpty();
        result.TotalCount.ShouldBe(73);
    }

    [Fact]
    public async Task QueryClient_CanonicalEnvelope_ReadsNestedPagingTotalCount() {
        RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.OK) {
            Content = new StringContent(
                """{"correlationId":"corr-query","payload":[{"id":"order-1"}],"success":true,"errorMessage":null,"metadata":{"paging":{"pageSize":25,"totalCount":73}}}""",
                Encoding.UTF8,
                "application/json"),
        });
        EventStoreQueryClient sut = new(
            new SingleClientFactory(handler),
            Options(),
            new TestUserContextAccessor("acme", "alice"),
            EventStoreTestSupport.CreateClassifier(),
            new EventStoreTestSupport.NoCache(),
            new EventStoreTestSupport.RecordingAuthRedirector(),
            NullLogger<EventStoreQueryClient>.Instance);

        QueryResult<OrderProjection> result = await sut.QueryAsync<OrderProjection>(
            QueryRequest.Create(
                Criteria: new ProjectionQuery("orders"),
                TenantId: "acme",
                Domain: "orders",
                AggregateId: "order-1",
                QueryType: "GetOrders"),
            TestContext.Current.CancellationToken);

        result.Items.Single().Id.ShouldBe("order-1");
        result.TotalCount.ShouldBe(73);
    }

    [Fact]
    public async Task QueryClient_SemanticFailureEnvelope_FollowsBoundedFailurePath() {
        RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.OK) {
            Content = new StringContent(
                """{"correlationId":"corr-query","payload":null,"success":false,"errorMessage":"provider-internal-detail"}""",
                Encoding.UTF8,
                "application/json"),
        });
        EventStoreQueryClient sut = new(
            new SingleClientFactory(handler),
            Options(),
            new TestUserContextAccessor("acme", "alice"),
            EventStoreTestSupport.CreateClassifier(),
            new EventStoreTestSupport.NoCache(),
            new EventStoreTestSupport.RecordingAuthRedirector(),
            NullLogger<EventStoreQueryClient>.Instance);

        HttpRequestException exception = await Should.ThrowAsync<HttpRequestException>(() => sut.QueryAsync<OrderProjection>(
            QueryRequest.Create(
                Criteria: new ProjectionQuery("orders"),
                TenantId: "acme",
                Domain: "orders",
                AggregateId: "order-1",
                QueryType: "GetOrders"),
            TestContext.Current.CancellationToken));

        exception.StatusCode.ShouldBe(HttpStatusCode.OK);
        exception.Message.ShouldNotContain("provider-internal-detail", Case.Sensitive);
    }

    [Fact]
    public async Task QueryClient_HonorsConfiguredQueryPath() {
        RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.OK) {
            Content = new StringContent("""{"payload":[{"id":"order-1"}]}""", Encoding.UTF8, "application/json"),
        });
        EventStoreOptions options = Options().Value;
        options.QueryEndpointPath = "/custom/queries";
        EventStoreQueryClient sut = new(
            new SingleClientFactory(handler),
            Microsoft.Extensions.Options.Options.Create(options),
            new TestUserContextAccessor("acme", "alice"),
            EventStoreTestSupport.CreateClassifier(),
            new EventStoreTestSupport.NoCache(),
            new EventStoreTestSupport.RecordingAuthRedirector(),
            NullLogger<EventStoreQueryClient>.Instance);

        QueryResult<OrderProjection> result = await sut.QueryAsync<OrderProjection>(
            QueryRequest.Create(
                Criteria: new ProjectionQuery("orders"),
                TenantId: "acme",
                Domain: "orders",
                AggregateId: "order-1",
                QueryType: "GetOrders"),
            TestContext.Current.CancellationToken);

        result.Items.Single().Id.ShouldBe("order-1");
        handler.Requests.Single().RequestUri!.PathAndQuery.ShouldBe("/custom/queries");
    }

    [Fact]
    public async Task QueryClient_RejectsOversizedResponseBody_BeforeParsing() {
        RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.OK) {
            Content = new StringContent("""{"payload":[{"id":"order-1"}]}""", Encoding.UTF8, "application/json"),
        });
        EventStoreOptions options = Options().Value;
        options.MaxResponseBytes = 8;
        EventStoreQueryClient sut = new(
            new SingleClientFactory(handler),
            Microsoft.Extensions.Options.Options.Create(options),
            new TestUserContextAccessor("acme", "alice"),
            EventStoreTestSupport.CreateClassifier(),
            new EventStoreTestSupport.NoCache(),
            new EventStoreTestSupport.RecordingAuthRedirector(),
            NullLogger<EventStoreQueryClient>.Instance);

        InvalidOperationException ex = await Should.ThrowAsync<InvalidOperationException>(
            async () => await sut.QueryAsync<OrderProjection>(
                QueryRequest.Create(
                    Criteria: new ProjectionQuery("orders"),
                    TenantId: "acme",
                    Domain: "orders",
                    AggregateId: "order-1",
                    QueryType: "GetOrders"),
                TestContext.Current.CancellationToken).ConfigureAwait(true)).ConfigureAwait(true);

        ex.Message.ShouldContain("MaxResponseBytes");
        handler.Requests.Count.ShouldBe(1);
    }

    [Fact]
    public async Task QueryClient_RejectsMoreThanTenEtags_BeforeSend() {
        RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.OK));
        EventStoreQueryClient sut = new(
            new SingleClientFactory(handler),
            Options(),
            new TestUserContextAccessor("acme", "alice"),
            EventStoreTestSupport.CreateClassifier(),
            new EventStoreTestSupport.NoCache(),
            new EventStoreTestSupport.RecordingAuthRedirector(),
            NullLogger<EventStoreQueryClient>.Instance);

        QueryRequest request = QueryRequest.Create(
            Criteria: new ProjectionQuery("orders"),
            TenantId: "acme",
            Domain: "orders",
            AggregateId: "order-1",
            QueryType: "GetOrders",
            ETags: Enumerable.Range(0, 11).Select(i => $"\"etag-{i}\"").ToArray());

        _ = await Should.ThrowAsync<ArgumentException>(
            async () => await sut.QueryAsync<OrderProjection>(request, TestContext.Current.CancellationToken).ConfigureAwait(true)).ConfigureAwait(true);
        handler.Requests.ShouldBeEmpty();
    }

    [Fact]
    public void RequestContent_AcceptsExactByteLimit_AndRejectsOneByteOver() {
        var request = new { value = new string('a', 16) };
        int exactBytes = JsonSerializer.SerializeToUtf8Bytes(request, EventStoreRequestContent.JsonOptions).Length;

        using ByteArrayContent content = EventStoreRequestContent.Create(request, exactBytes);

        content.Headers.ContentType!.MediaType.ShouldBe("application/json");
        _ = Should.Throw<InvalidOperationException>(() => EventStoreRequestContent.Create(request, exactBytes - 1));
    }

    [Fact]
    public async Task RequestContent_PreservesExactPlainWebJsonBytes() {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        var request = new { DisplayName = (string?)null, Enabled = false, Count = 0 };

        using ByteArrayContent content = EventStoreRequestContent.Create(request, maxBytes: 1_024);
        byte[] body = await content.ReadAsByteArrayAsync(cancellationToken);

        body.ShouldBe(Encoding.UTF8.GetBytes("{\"displayName\":null,\"enabled\":false,\"count\":0}"));
        content.Headers.ContentType!.MediaType.ShouldBe("application/json");
    }

    [Fact]
    public async Task CommandClient_RejectsTenantMismatch_BeforeSend() {
        // DN1: command body declares one tenant; authenticated user belongs to another.
        // Authenticated tenant must always win — mismatched override is a privilege-escalation hazard.
        RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.Accepted));
        EventStoreCommandClient sut = new(
            new SingleClientFactory(handler),
            Options(),
            new FixedUlidFactory(),
            new TestUserContextAccessor("acme", "alice"),
            EventStoreTestSupport.CreateClassifier(),
            NullLogger<EventStoreCommandClient>.Instance);

        ShipOrderCommand command = new() { TenantId = "victim" };
        _ = await Should.ThrowAsync<InvalidOperationException>(
            async () => await sut.DispatchAsync(command, TestContext.Current.CancellationToken).ConfigureAwait(true)).ConfigureAwait(true);

        handler.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task CommandClient_FailsClosed_WhenAuthenticatedTenantIsMissing() {
        RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.Accepted));
        EventStoreCommandClient sut = new(
            new SingleClientFactory(handler),
            Options(),
            new FixedUlidFactory(),
            new TestUserContextAccessor(tenantId: null, userId: "alice"),
            EventStoreTestSupport.CreateClassifier(),
            NullLogger<EventStoreCommandClient>.Instance);

        _ = await Should.ThrowAsync<InvalidOperationException>(
            async () => await sut.DispatchAsync(new ShipOrderCommand(), TestContext.Current.CancellationToken).ConfigureAwait(true)).ConfigureAwait(true);

        handler.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task CommandClient_PreservesAuthenticatedTenantCasing_VerbatimOnTheWire() {
        // DN2: tenant comes from auth stack and must round-trip exactly — no slug normalization.
        RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.Accepted) {
            Content = new StringContent("""{"correlationId":"corr-1"}""", Encoding.UTF8, "application/json"),
        });
        EventStoreCommandClient sut = new(
            new SingleClientFactory(handler),
            Options(),
            new FixedUlidFactory(),
            new TestUserContextAccessor("Acme_Corp", "alice"),
            EventStoreTestSupport.CreateClassifier(),
            NullLogger<EventStoreCommandClient>.Instance);

        _ = await sut.DispatchAsync(new ShipOrderCommand { TenantId = "Acme_Corp" }, TestContext.Current.CancellationToken);

        using var document = JsonDocument.Parse(handler.Bodies.Single());
        document.RootElement.GetProperty("tenant").GetString().ShouldBe("Acme_Corp");
    }

    [Fact]
    public async Task CommandClient_FallsBackToRetryAfterDate_WhenDeltaIsAbsent() {
        // P5: server may send Retry-After as an HTTP-date instead of seconds-delta.
        DateTimeOffset future = DateTimeOffset.UtcNow.AddSeconds(30);
        RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.Accepted) {
            Headers = {
                RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(future),
            },
        });
        EventStoreCommandClient sut = new(
            new SingleClientFactory(handler),
            Options(),
            new FixedUlidFactory(),
            new TestUserContextAccessor("acme", "alice"),
            EventStoreTestSupport.CreateClassifier(),
            NullLogger<EventStoreCommandClient>.Instance);

        CommandResult result = await sut.DispatchAsync(new ShipOrderCommand(), TestContext.Current.CancellationToken);

        result.RetryAfter.ShouldNotBeNull();
        result.RetryAfter!.Value.TotalSeconds.ShouldBeInRange(20, 35);
    }

    [Theory]
    [InlineData(HttpStatusCode.RequestTimeout)]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.GatewayTimeout)]
    public async Task CommandClient_RetryablePreAcceptStatus_DoesNotRetry(HttpStatusCode status) {
        int attempt = 0;
        RecordingHandler handler = new(_ => ++attempt == 1
            ? new HttpResponseMessage(status)
            : new HttpResponseMessage(HttpStatusCode.Accepted) {
                Content = new StringContent("""{"correlationId":"corr-1"}""", Encoding.UTF8, "application/json"),
            });
        // Distinct-per-call factory so a regression that regenerates the MessageId per attempt
        // would produce divergent request bodies — a FixedUlidFactory would mask that bug (AC #2 / Task 3).
        CountingUlidFactory ulidFactory = new();
        EventStoreCommandClient sut = new(
            new SingleClientFactory(handler),
            Options(),
            ulidFactory,
            new TestUserContextAccessor("acme", "alice"),
            EventStoreTestSupport.CreateClassifier(),
            NullLogger<EventStoreCommandClient>.Instance,
            Microsoft.Extensions.Options.Options.Create(new FcShellOptions {
                CommandDispatchRetryAttempts = 1,
                CommandDispatchRetryDelayMs = 1,
            }));

        CommandWarningException warning = await Should.ThrowAsync<CommandWarningException>(
            () => sut.DispatchAsync(new ShipOrderCommand(), TestContext.Current.CancellationToken));

        warning.Kind.ShouldBe(CommandWarningKind.RetryableDispatchFailed);
        handler.Bodies.Count.ShouldBe(1);
        List<string?> messageIds = [.. handler.Bodies
            .Select(body => JsonElement.Parse(body).GetProperty("messageId").GetString())];
        ulidFactory.Count.ShouldBe(1);
        messageIds.Distinct().Count().ShouldBe(1);
        messageIds[0].ShouldBe("01HVTESTULID00000000000001");
    }

    [Fact]
    public async Task CommandClient_TransportExceptionBeforeAcceptance_IsOutcomeUnknownWithoutSyncing()
    {
        ThrowingSendHandler handler = new();
        EventStoreCommandClient sut = new(
            new SingleClientFactory(handler),
            Options(),
            new FixedUlidFactory(),
            new TestUserContextAccessor("acme", "alice"),
            EventStoreTestSupport.CreateClassifier(),
            NullLogger<EventStoreCommandClient>.Instance,
            Microsoft.Extensions.Options.Options.Create(new FcShellOptions {
                CommandDispatchRetryAttempts = 1,
                CommandDispatchRetryDelayMs = 1,
            }));
        List<CommandLifecycleObservation> observations = [];

        CommandWarningException warning = await Should.ThrowAsync<CommandWarningException>(() =>
            ((ICommandServiceWithLifecycleObservations)sut).DispatchAsync(
                new ShipOrderCommand(), observations.Add, TestContext.Current.CancellationToken));

        warning.Kind.ShouldBe(CommandWarningKind.RetryableDispatchFailed);
        warning.RetryAfter.ShouldBeNull();
        warning.Problem.Title.ShouldBe("Command outcome unknown");
        handler.Sends.ShouldBe(1);
        observations.ShouldBeEmpty();
    }

    [Fact]
    public async Task CommandClient_PostAcceptReadFailure_RetriesOnceAfter250MillisecondsWithSameMessageId() {
        TimerTrackingFakeTimeProvider time = new();
        FailingReadStream failingBody = new();
        int attempts = 0;
        RecordingHandler handler = new(_ => ++attempts == 1
            ? new HttpResponseMessage(HttpStatusCode.Accepted) { Content = new StreamContent(failingBody) }
            : new HttpResponseMessage(HttpStatusCode.Accepted) {
                Content = new StringContent("""{"correlationId":"corr-recovered"}""", Encoding.UTF8, "application/json"),
            });
        CountingUlidFactory ids = new();
        EventStoreCommandClient sut = new(
            new SingleClientFactory(handler),
            Options(),
            ids,
            new TestUserContextAccessor("acme", "alice"),
            EventStoreTestSupport.CreateClassifier(),
            NullLogger<EventStoreCommandClient>.Instance,
            Microsoft.Extensions.Options.Options.Create(new FcShellOptions {
                CommandDispatchRetryAttempts = 1,
                CommandDispatchRetryDelayMs = 250,
            }),
            time);

        Task<CommandResult> dispatch = sut.DispatchAsync(new ShipOrderCommand(), TestContext.Current.CancellationToken);
        await failingBody.ReadAttempted.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        await time.WaitForTimerAsync(TimeSpan.FromMilliseconds(250), TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        handler.Bodies.Count.ShouldBe(1);
        time.Advance(TimeSpan.FromMilliseconds(249));
        handler.Bodies.Count.ShouldBe(1);
        time.Advance(TimeSpan.FromMilliseconds(1));

        CommandResult result = await dispatch.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        result.Status.ShouldBe(CommandResultStatus.Accepted);
        result.CorrelationId.ShouldBe("corr-recovered");
        ids.Count.ShouldBe(1);
        handler.Bodies.Count.ShouldBe(2);
        using JsonDocument first = JsonDocument.Parse(handler.Bodies[0]);
        using JsonDocument second = JsonDocument.Parse(handler.Bodies[1]);
        second.RootElement.GetProperty("messageId").GetString()
            .ShouldBe(first.RootElement.GetProperty("messageId").GetString());
    }

    [Fact]
    public async Task CommandClient_StalledAcceptedBodyStartsPendingWithOriginalHeaderTime() {
        StallingAcceptedContent body = new();
        RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.Accepted) {
            Content = body,
        });
        EventStoreCommandClient sut = new(
            new SingleClientFactory(handler), Options(), new FixedUlidFactory(),
            new TestUserContextAccessor("acme", "alice"), EventStoreTestSupport.CreateClassifier(),
            NullLogger<EventStoreCommandClient>.Instance,
            Microsoft.Extensions.Options.Options.Create(new FcShellOptions { CommandDispatchRetryAttempts = 0 }), TimeProvider.System);
        List<CommandLifecycleObservation> observations = [];

        Task<CommandResult> dispatch = ((ICommandServiceWithLifecycleObservations)sut).DispatchAsync(
            new ShipOrderCommand(), observations.Add, TestContext.Current.CancellationToken);
        await body.ReadAttempted.Task.WaitAsync(TestContext.Current.CancellationToken);
        CommandResult result = await dispatch.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        result.Status.ShouldBe(CommandResultStatus.Accepted);
        result.CorrelationId.ShouldBeNull();
        result.MessageId.ShouldBe("01HVTESTULID");
        (TimeProvider.System.GetUtcNow() - observations.Single().ObservedAt!.Value)
            .ShouldBeGreaterThan(TimeSpan.FromMilliseconds(1_500));
        observations.Single().MessageId.ShouldBe(result.MessageId);
        handler.Bodies.Count.ShouldBe(1);
    }

    [Fact]
    public async Task CommandClient_MalformedAcceptedBody_RetriesOnceWithSameMessageId() {
        TimerTrackingFakeTimeProvider time = new();
        int attempts = 0;
        RecordingHandler handler = new(_ => ++attempts == 1
            ? new HttpResponseMessage(HttpStatusCode.Accepted) {
                Content = new StringContent("{\"correlationId\":", Encoding.UTF8, "application/json"),
            }
            : new HttpResponseMessage(HttpStatusCode.Accepted) {
                Content = new StringContent("""{"correlationId":"corr-recovered"}""", Encoding.UTF8, "application/json"),
            });
        CountingUlidFactory ids = new();
        EventStoreCommandClient sut = new(
            new SingleClientFactory(handler), Options(), ids,
            new TestUserContextAccessor("acme", "alice"),
            EventStoreTestSupport.CreateClassifier(), NullLogger<EventStoreCommandClient>.Instance,
            Microsoft.Extensions.Options.Options.Create(new FcShellOptions {
                CommandDispatchRetryAttempts = 1, CommandDispatchRetryDelayMs = 250,
            }), time);

        Task<CommandResult> dispatch = sut.DispatchAsync(new ShipOrderCommand(), TestContext.Current.CancellationToken);
        await time.WaitForTimerAsync(TimeSpan.FromMilliseconds(250), TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        handler.Bodies.Count.ShouldBe(1);
        time.Advance(TimeSpan.FromMilliseconds(249));
        handler.Bodies.Count.ShouldBe(1);
        time.Advance(TimeSpan.FromMilliseconds(1));

        CommandResult result = await dispatch.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        result.CorrelationId.ShouldBe("corr-recovered");
        ids.Count.ShouldBe(1);
        handler.Bodies.Count.ShouldBe(2);
        using JsonDocument first = JsonDocument.Parse(handler.Bodies[0]);
        using JsonDocument second = JsonDocument.Parse(handler.Bodies[1]);
        second.RootElement.GetProperty("messageId").GetString()
            .ShouldBe(first.RootElement.GetProperty("messageId").GetString());
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("{\"correlationId\":42}")]
    public async Task CommandClient_MalformedAcceptedShapeKeepsAcceptedUnknownCorrelation(string body) {
        RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.Accepted) {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        });
        EventStoreCommandClient sut = new(
            new SingleClientFactory(handler), Options(), new FixedUlidFactory(),
            new TestUserContextAccessor("acme", "alice"), EventStoreTestSupport.CreateClassifier(),
            NullLogger<EventStoreCommandClient>.Instance,
            Microsoft.Extensions.Options.Options.Create(new FcShellOptions { CommandDispatchRetryAttempts = 0 }));
        List<CommandLifecycleObservation> observations = [];

        CommandResult result = await ((ICommandServiceWithLifecycleObservations)sut).DispatchAsync(
            new ShipOrderCommand(), observations.Add, TestContext.Current.CancellationToken);

        result.Status.ShouldBe(CommandResultStatus.Accepted);
        result.MessageId.ShouldBe("01HVTESTULID");
        result.CorrelationId.ShouldBeNull();
        observations.Single().MessageId.ShouldBe(result.MessageId);
        handler.Bodies.Count.ShouldBe(1);
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, false)]
    [InlineData(0, true)]
    [InlineData(257, false)]
    public async Task AcceptedCorrelationRecoveryBoundsStreamedBytes(int bytesBeyondLimit, bool withBom)
    {
        int responseLength = EventStoreOptions.DefaultMaxResponseBytes + bytesBeyondLimit;
        using ObservedAcceptedBodyStream stream = new(AcceptedCorrelationBody(responseLength, withBom));
        using StreamContent content = new(stream);
        content.Headers.ContentLength.ShouldBeNull();
        // Command correlation is parsed as UTF-8 despite any media type's charset.
        content.Headers.ContentType = new("application/json") { CharSet = "utf-16" };
        using RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.Accepted) { Content = content });
        EventStoreCommandClient sut = AcceptedBodyClient(handler);
        List<CommandLifecycleObservation> observations = [];

        CommandResult result = await ((ICommandServiceWithLifecycleObservations)sut).DispatchAsync(
            new ShipOrderCommand(), observations.Add, TestContext.Current.CancellationToken);

        result.Status.ShouldBe(CommandResultStatus.Accepted);
        result.MessageId.ShouldBe("01HVTESTULID");
        result.CorrelationId.ShouldBe(bytesBeyondLimit > 0 ? null : "fixture-é");
        if (bytesBeyondLimit <= 0)
        {
            stream.BytesRead.ShouldBe(responseLength);
        }
        CommandLifecycleObservation observation = observations.ShouldHaveSingleItem();
        observation.State.ShouldBe(CommandLifecycleState.Syncing);
        observation.MessageId.ShouldBe(result.MessageId);
        handler.Bodies.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task OversizeDeclaredAcceptedBodyIsNeverRead()
    {
        using ObservedAcceptedBodyStream stream = new(AcceptedCorrelationBody(64));
        using StreamContent content = new(stream);
        content.Headers.ContentLength = EventStoreOptions.DefaultMaxResponseBytes + 1;
        using RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.Accepted) { Content = content });
        EventStoreCommandClient sut = AcceptedBodyClient(handler);

        CommandResult result = await sut.DispatchAsync(new ShipOrderCommand(), TestContext.Current.CancellationToken);

        result.Status.ShouldBe(CommandResultStatus.Accepted);
        result.MessageId.ShouldBe("01HVTESTULID");
        result.CorrelationId.ShouldBeNull();
        stream.BytesRead.ShouldBe(0);
        handler.Bodies.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task AcceptedCorrelationHeaderBypassesOptionalBody()
    {
        using ObservedAcceptedBodyStream stream = new(AcceptedCorrelationBody(64));
        using StreamContent content = new(stream);
        using RecordingHandler handler = new(_ =>
        {
            HttpResponseMessage response = new(HttpStatusCode.Accepted) { Content = content };
            response.Headers.Add("X-Correlation-ID", "fixture-header");
            return response;
        });
        EventStoreCommandClient sut = AcceptedBodyClient(handler);

        CommandResult result = await sut.DispatchAsync(new ShipOrderCommand(), TestContext.Current.CancellationToken);

        result.Status.ShouldBe(CommandResultStatus.Accepted);
        result.CorrelationId.ShouldBe("fixture-header");
        stream.BytesRead.ShouldBe(0);
        handler.Bodies.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task SerializationOnlyAcceptedBodyCannotBufferPastLimit()
    {
        int limit = EventStoreOptions.DefaultMaxResponseBytes;
        using SerializationOnlyAcceptedBodyContent content = new(AcceptedCorrelationBody(limit + 257));
        content.Headers.ContentLength.ShouldBeNull();
        using RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.Accepted) { Content = content });
        EventStoreCommandClient sut = AcceptedBodyClient(handler);

        CommandResult result = await sut.DispatchAsync(new ShipOrderCommand(), TestContext.Current.CancellationToken);

        result.Status.ShouldBe(CommandResultStatus.Accepted);
        result.MessageId.ShouldBe("01HVTESTULID");
        result.CorrelationId.ShouldBeNull();
        content.BytesWritten.ShouldBe(limit);
        handler.Bodies.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task PreviouslyBufferedAcceptedBodyCannotBypassLimit()
    {
        int limit = EventStoreOptions.DefaultMaxResponseBytes;
        using SerializationOnlyAcceptedBodyContent content = new(AcceptedCorrelationBody(limit + 257));
        await content.LoadIntoBufferAsync(limit + 257, TestContext.Current.CancellationToken);
        content.Headers.ContentLength = 64;
        using RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.Accepted) { Content = content });
        EventStoreCommandClient sut = AcceptedBodyClient(handler);

        CommandResult result = await sut.DispatchAsync(new ShipOrderCommand(), TestContext.Current.CancellationToken);

        result.Status.ShouldBe(CommandResultStatus.Accepted);
        result.CorrelationId.ShouldBeNull();
        handler.Bodies.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task OversizeAcceptedBodyRecoveryRetriesWithOriginalMessageId()
    {
        int limit = EventStoreOptions.DefaultMaxResponseBytes;
        using SerializationOnlyAcceptedBodyContent first = new(AcceptedCorrelationBody(limit + 257));
        using ObservedAcceptedBodyStream second = new(AcceptedCorrelationBody(limit));
        int sends = 0;
        using RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.Accepted)
        {
            Content = ++sends == 1 ? first : new StreamContent(second),
        });
        EventStoreCommandClient sut = AcceptedBodyClient(handler, retryAttempts: 1);
        List<CommandLifecycleObservation> observations = [];

        CommandResult result = await ((ICommandServiceWithLifecycleObservations)sut).DispatchAsync(
            new ShipOrderCommand(), observations.Add, TestContext.Current.CancellationToken);

        result.Status.ShouldBe(CommandResultStatus.Accepted);
        result.CorrelationId.ShouldBe("fixture-é");
        first.BytesWritten.ShouldBe(limit);
        second.BytesRead.ShouldBe(limit);
        observations.ShouldHaveSingleItem().MessageId.ShouldBe(result.MessageId);
        handler.Bodies.Count.ShouldBe(2);
        foreach (string request in handler.Bodies)
        {
            using JsonDocument payload = JsonDocument.Parse(request);
            payload.RootElement.GetProperty("messageId").GetString().ShouldBe(result.MessageId);
        }
    }

    private static byte[] AcceptedCorrelationBody(int size, bool withBom = false)
    {
        byte[] body = new byte[size];
        body.AsSpan().Fill((byte)' ');
        "\uFEFF"u8[..(withBom ? 3 : 0)].CopyTo(body);
        """{"correlationId":"fixture-é"}"""u8.CopyTo(body.AsSpan(withBom ? 3 : 0));
        return body;
    }

    private static EventStoreCommandClient AcceptedBodyClient(RecordingHandler handler, int retryAttempts = 0)
    {
        EventStoreOptions options = Options().Value;
        options.MaxResponseBytes = EventStoreOptions.MinAllowedResponseBytes;
        return new EventStoreCommandClient(
            new SingleClientFactory(handler), Microsoft.Extensions.Options.Options.Create(options), new FixedUlidFactory(),
            new TestUserContextAccessor("acme", "alice"), EventStoreTestSupport.CreateClassifier(),
            NullLogger<EventStoreCommandClient>.Instance,
            Microsoft.Extensions.Options.Options.Create(new FcShellOptions
            {
                CommandDispatchRetryAttempts = retryAttempts,
                CommandDispatchRetryDelayMs = 1,
            }));
    }

    [Fact]
    public async Task DisposedOptionalAcceptedBodyKeepsOriginalAcceptedMessageId()
    {
        MemoryStream disposedBody = new(Encoding.UTF8.GetBytes("{}"));
        disposedBody.Dispose();
        RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.Accepted) {
            Content = new StreamContent(disposedBody),
        });
        EventStoreCommandClient sut = new(
            new SingleClientFactory(handler), Options(), new FixedUlidFactory(),
            new TestUserContextAccessor("acme", "alice"), EventStoreTestSupport.CreateClassifier(),
            NullLogger<EventStoreCommandClient>.Instance,
            Microsoft.Extensions.Options.Options.Create(new FcShellOptions { CommandDispatchRetryAttempts = 0 }));
        List<CommandLifecycleObservation> observations = [];

        CommandResult result = await ((ICommandServiceWithLifecycleObservations)sut).DispatchAsync(
            new ShipOrderCommand(), observations.Add, TestContext.Current.CancellationToken);
        result.Status.ShouldBe(CommandResultStatus.Accepted);
        result.MessageId.ShouldBe("01HVTESTULID");
        result.CorrelationId.ShouldBeNull();
        observations.Single().MessageId.ShouldBe(result.MessageId);
        handler.Bodies.Count.ShouldBe(1);
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("{\"correlationId\":42}")]
    public async Task CommandClient_MalformedAcceptedShapeRetriesOnceWithOriginalMessageId(string body) {
        TimerTrackingFakeTimeProvider time = new();
        int attempts = 0;
        RecordingHandler handler = new(_ => ++attempts == 1
            ? new HttpResponseMessage(HttpStatusCode.Accepted) {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            }
            : new HttpResponseMessage(HttpStatusCode.Accepted) {
                Content = new StringContent("{\"correlationId\":\"recovered\"}", Encoding.UTF8, "application/json"),
            });
        CountingUlidFactory ids = new();
        EventStoreCommandClient sut = new(
            new SingleClientFactory(handler), Options(), ids,
            new TestUserContextAccessor("acme", "alice"), EventStoreTestSupport.CreateClassifier(),
            NullLogger<EventStoreCommandClient>.Instance,
            Microsoft.Extensions.Options.Options.Create(new FcShellOptions {
                CommandDispatchRetryAttempts = 1, CommandDispatchRetryDelayMs = 250,
            }), time);

        Task<CommandResult> dispatch = sut.DispatchAsync(new ShipOrderCommand(), TestContext.Current.CancellationToken);
        await time.WaitForTimerAsync(TimeSpan.FromMilliseconds(250), TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        handler.Bodies.Count.ShouldBe(1);
        time.Advance(TimeSpan.FromMilliseconds(250));
        CommandResult result = await dispatch.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        result.Status.ShouldBe(CommandResultStatus.Accepted);
        result.CorrelationId.ShouldBe("recovered");
        ids.Count.ShouldBe(1);
        handler.Bodies.Count.ShouldBe(2);
        using JsonDocument first = JsonDocument.Parse(handler.Bodies[0]);
        using JsonDocument second = JsonDocument.Parse(handler.Bodies[1]);
        second.RootElement.GetProperty("messageId").GetString()
            .ShouldBe(first.RootElement.GetProperty("messageId").GetString());
    }

    [Fact]
    public async Task CommandClient_RetryablePreAcceptStatus_WhenBudgetExhaustedThrowsRetryableWarning() {
        RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        EventStoreCommandClient sut = new(
            new SingleClientFactory(handler),
            Options(),
            new FixedUlidFactory(),
            new TestUserContextAccessor("acme", "alice"),
            EventStoreTestSupport.CreateClassifier(),
            NullLogger<EventStoreCommandClient>.Instance,
            Microsoft.Extensions.Options.Options.Create(new FcShellOptions {
                CommandDispatchRetryAttempts = 1,
                CommandDispatchRetryDelayMs = 1,
            }));

        CommandWarningException ex = await Should.ThrowAsync<CommandWarningException>(
            async () => await sut.DispatchAsync(new ShipOrderCommand(), TestContext.Current.CancellationToken).ConfigureAwait(true))
            .ConfigureAwait(true);

        ex.Kind.ShouldBe(CommandWarningKind.RetryableDispatchFailed);
        ex.RetryAfter.ShouldBeNull();
        ex.Problem.Detail.ShouldNotBeNull().ShouldContain("Check its status before submitting again");
        handler.Bodies.Count.ShouldBe(1);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Conflict)]
    [InlineData((HttpStatusCode)429)]
    public async Task CommandClient_NonRetryableStatuses_DoNotRetry(HttpStatusCode status) {
        RecordingHandler handler = new(_ => new HttpResponseMessage(status) {
            Content = new StringContent("""{"title":"non retry"}""", Encoding.UTF8, "application/problem+json"),
        });
        EventStoreCommandClient sut = new(
            new SingleClientFactory(handler),
            Options(),
            new FixedUlidFactory(),
            new TestUserContextAccessor("acme", "alice"),
            EventStoreTestSupport.CreateClassifier(),
            NullLogger<EventStoreCommandClient>.Instance,
            Microsoft.Extensions.Options.Options.Create(new FcShellOptions {
                CommandDispatchRetryAttempts = 1,
                CommandDispatchRetryDelayMs = 1,
            }));

        _ = await Should.ThrowAsync<Exception>(
            async () => await sut.DispatchAsync(new ShipOrderCommand(), TestContext.Current.CancellationToken).ConfigureAwait(true))
            .ConfigureAwait(true);

        handler.Requests.Count.ShouldBe(1);
    }

    [Fact]
    public async Task CommandClient_CancellationDuringSend_DoesNotRetry() {
        using CancellationTokenSource cts = new();
        RecordingHandler handler = new(_ => {
            cts.Cancel();
            return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
        });
        EventStoreCommandClient sut = new(
            new SingleClientFactory(handler),
            Options(),
            new FixedUlidFactory(),
            new TestUserContextAccessor("acme", "alice"),
            EventStoreTestSupport.CreateClassifier(),
            NullLogger<EventStoreCommandClient>.Instance,
            Microsoft.Extensions.Options.Options.Create(new FcShellOptions {
                CommandDispatchRetryAttempts = 1,
                CommandDispatchRetryDelayMs = 1,
            }));

        _ = await Should.ThrowAsync<OperationCanceledException>(
            async () => await sut.DispatchAsync(new ShipOrderCommand(), cts.Token).ConfigureAwait(true))
            .ConfigureAwait(true);

        handler.Requests.Count.ShouldBe(1);
    }

    [Fact]
    public async Task QueryClient_RejectsEtagsContainingControlCharacters_BeforeSend() {
        // P4: TryAddWithoutValidation skips CRLF detection — must guard explicitly.
        RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.OK));
        EventStoreQueryClient sut = new(
            new SingleClientFactory(handler),
            Options(),
            new TestUserContextAccessor("acme", "alice"),
            EventStoreTestSupport.CreateClassifier(),
            new EventStoreTestSupport.NoCache(),
            new EventStoreTestSupport.RecordingAuthRedirector(),
            NullLogger<EventStoreQueryClient>.Instance);

        QueryRequest request = QueryRequest.Create(
            Criteria: new ProjectionQuery("orders"),
            TenantId: "acme",
            Domain: "orders",
            AggregateId: "order-1",
            QueryType: "GetOrders",
            ETags: ["\"etag-1\"\r\nInjected-Header: value"]);

        _ = await Should.ThrowAsync<ArgumentException>(
            async () => await sut.QueryAsync<OrderProjection>(request, TestContext.Current.CancellationToken).ConfigureAwait(true)).ConfigureAwait(true);
        handler.Requests.ShouldBeEmpty();
    }

    [Fact]
    public void EventStoreValidation_InterpolatesConfiguredMaxCount_InErrorMessage() {
        // P6: hardcoded "10" misled operators who lowered MaxETagCount.
        ArgumentException ex = Should.Throw<ArgumentException>(
            () => EventStoreValidation.ValidateETagCount(["\"a\"", "\"b\"", "\"c\""], maxCount: 2));
        ex.Message.ShouldContain("At most 2");
    }

    private static IOptions<EventStoreOptions> Options()
        => Microsoft.Extensions.Options.Options.Create(new EventStoreOptions {
            BaseAddress = new Uri("https://eventstore.test"),
            AccessTokenProvider = _ => ValueTask.FromResult<string?>("token"),
        });

    [BoundedContext("Orders")]
    private sealed class ShipOrderCommand {
        public string TenantId { get; set; } = "acme";
        public string AggregateId { get; set; } = "order-1";
        public int Quantity { get; set; } = 3;
    }

    private sealed record OrderProjection(string Id);

    private sealed class FixedUlidFactory : IUlidFactory {
        public string NewUlid() => "01HVTESTULID";
    }

    private sealed class CountingUlidFactory : IUlidFactory {
        public int Count { get; private set; }

        public string NewUlid() => $"01HVTESTULID{++Count:D14}";
    }

    private sealed class TestUserContextAccessor(string? tenantId, string? userId) : IUserContextAccessor {
        public string? TenantId { get; } = tenantId;
        public string? UserId { get; } = userId;
    }

    private sealed class SingleClientFactory(HttpMessageHandler handler) : IHttpClientFactory {
        public HttpClient CreateClient(string name)
            => new(handler, disposeHandler: false) { BaseAddress = new Uri("https://eventstore.test") };
    }

    private sealed class TimerTrackingFakeTimeProvider : FakeTimeProvider {
        private readonly Lock _gate = new();
        private readonly List<(TimeSpan DueTime, TaskCompletionSource Signal)> _waiters = [];
        private readonly List<TimeSpan> _observed = [];

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) {
            ITimer timer = base.CreateTimer(callback, state, dueTime, period);
            lock (_gate) {
                bool matched = false;
                for (int i = 0; i < _waiters.Count; i++) {
                    if (_waiters[i].DueTime == dueTime) {
                        _waiters[i].Signal.TrySetResult();
                        _waiters.RemoveAt(i);
                        matched = true;
                        break;
                    }
                }

                if (!matched) {
                    _observed.Add(dueTime);
                }
            }

            return timer;
        }

        public Task WaitForTimerAsync(TimeSpan dueTime, TimeSpan timeout, CancellationToken cancellationToken) {
            TaskCompletionSource signal;
            lock (_gate) {
                int index = _observed.IndexOf(dueTime);
                if (index >= 0) {
                    _observed.RemoveAt(index);
                    return Task.CompletedTask;
                }

                signal = new(TaskCreationOptions.RunContinuationsAsynchronously);
                _waiters.Add((dueTime, signal));
            }

            return signal.Task.WaitAsync(timeout, cancellationToken);
        }
    }

    private sealed class ThrowingTimeProvider : TimeProvider {
        public override DateTimeOffset GetUtcNow() => throw new InvalidOperationException("clock unavailable");
    }

    private sealed class FatalThrowingTimeProvider : TimeProvider {
        public override DateTimeOffset GetUtcNow() => ThrowFatal<DateTimeOffset>();
    }

    private static T ThrowFatal<T>() {
        System.Runtime.ExceptionServices.ExceptionDispatchInfo
            .Capture((Exception)Activator.CreateInstance(
                typeof(OutOfMemoryException),
                "fatal test exception")!)
            .Throw();
        return default!;
    }

    private sealed class ThrowingSendHandler : HttpMessageHandler {
        public int Sends { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) {
            Sends++;
            throw new HttpRequestException("transport failed before a response");
        }
    }

    private sealed class RecordingHandler(Func<HttpRequestMessage, HttpResponseMessage> responseFactory) : HttpMessageHandler {
        public List<HttpRequestMessage> Requests { get; } = [];
        public List<string> Bodies { get; } = [];
        public CancellationToken ObservedToken { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) {
            ObservedToken = cancellationToken;
            Requests.Add(request);
            if (request.Content is not null) {
                Bodies.Add(await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false));
            }

            return responseFactory(request);
        }
    }

    private sealed class FailingReadStream : MemoryStream {
        public FailingReadStream() : base(Encoding.UTF8.GetBytes("{}")) { }

        public TaskCompletionSource<object> ReadAttempted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override Task CopyToAsync(Stream destination, int bufferSize, CancellationToken cancellationToken)
        {
            ReadAttempted.TrySetResult(new object());
            return Task.FromException(new IOException("post-accept body read failed"));
        }

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) {
            ReadAttempted.TrySetResult(new object());
            return ValueTask.FromException<int>(new IOException("post-accept body read failed"));
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) {
            ReadAttempted.TrySetResult(new object());
            return Task.FromException<int>(new IOException("post-accept body read failed"));
        }
    }
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task AcceptedBlankCorrelationIsUnknownWithoutAnotherPost(string correlation)
    {
        RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.Accepted) {
            Content = new StringContent(JsonSerializer.Serialize(new { correlationId = correlation }), Encoding.UTF8, "application/json"),
        });
        EventStoreCommandClient sut = new(new SingleClientFactory(handler), Options(), new FixedUlidFactory(),
            new TestUserContextAccessor("acme", "alice"), EventStoreTestSupport.CreateClassifier(), NullLogger<EventStoreCommandClient>.Instance);
        CommandResult result = await sut.DispatchAsync(new ShipOrderCommand(), TestContext.Current.CancellationToken);
        result.Status.ShouldBe(CommandResultStatus.Accepted);
        result.CorrelationId.ShouldBeNull();
        handler.Bodies.Count.ShouldBe(1);
    }

    [Fact]
    public async Task ClassificationFailureDisposesTheResponseContent()
    {
        using FailingReadStream stream = new();
        HttpResponseMessage response = new(HttpStatusCode.BadRequest) { Content = new StreamContent(stream) };
        RecordingHandler handler = new(_ => response);
        EventStoreCommandClient sut = new(new SingleClientFactory(handler), Options(), new FixedUlidFactory(),
            new TestUserContextAccessor("acme", "alice"), EventStoreTestSupport.CreateClassifier(), NullLogger<EventStoreCommandClient>.Instance);
        await Should.ThrowAsync<IOException>(() => sut.DispatchAsync(new ShipOrderCommand(), TestContext.Current.CancellationToken));
        await Should.ThrowAsync<ObjectDisposedException>(() => response.Content.ReadAsStreamAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CancellationAfterAcceptedHeadersKeepsAcceptanceAndStopsOptionalWork(bool duringRetry)
    {
        FakeTimeProvider time = new();
        DateTimeOffset headersAt = time.GetUtcNow();
        using CancellationTokenSource cancellation = new();
        using FailingReadStream failed = new();
        using StallingAcceptedContent stalled = new();
        RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.Accepted)
        {
            Content = duringRetry ? new StreamContent(failed) : stalled,
        });
        EventStoreCommandClient sut = new(new SingleClientFactory(handler), Options(), new FixedUlidFactory(),
            new TestUserContextAccessor("acme", "alice"), EventStoreTestSupport.CreateClassifier(),
            NullLogger<EventStoreCommandClient>.Instance,
            Microsoft.Extensions.Options.Options.Create(new FcShellOptions { CommandDispatchRetryAttempts = 1 }), time);
        List<CommandLifecycleObservation> observations = [];
        Task<CommandResult> dispatch = ((ICommandServiceWithLifecycleObservations)sut).DispatchAsync(
            new ShipOrderCommand(), observations.Add, cancellation.Token);
        await (duringRetry ? failed.ReadAttempted.Task : stalled.ReadAttempted.Task).WaitAsync(TestContext.Current.CancellationToken);
        if (duringRetry)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
            dispatch.IsCompleted.ShouldBeFalse();
        }
        await cancellation.CancelAsync();
        CommandResult accepted = await dispatch.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        accepted.Status.ShouldBe(CommandResultStatus.Accepted);
        accepted.CorrelationId.ShouldBeNull();
        accepted.MessageId.ShouldBe("01HVTESTULID");
        observations.ShouldHaveSingleItem().ObservedAt.ShouldBe(headersAt);
        time.Advance(TimeSpan.FromSeconds(1));
        handler.Requests.Count.ShouldBe(1);
    }

    [Fact]
    public async Task CancellationBeforeAdmissionPropagatesWithoutSendingOrObservingAcceptance()
    {
        using CancellationTokenSource cancellation = new();
        await cancellation.CancelAsync();
        RecordingHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.Accepted));
        EventStoreCommandClient sut = new(new SingleClientFactory(handler), Options(), new FixedUlidFactory(),
            new TestUserContextAccessor("acme", "alice"), EventStoreTestSupport.CreateClassifier(), NullLogger<EventStoreCommandClient>.Instance);
        List<CommandLifecycleObservation> observations = [];
        await Should.ThrowAsync<OperationCanceledException>(() => ((ICommandServiceWithLifecycleObservations)sut)
            .DispatchAsync(new ShipOrderCommand(), observations.Add, cancellation.Token));
        observations.ShouldBeEmpty();
        handler.Requests.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ProvenAcceptanceIsObservedBeforeStalledRetryAndEntireRecoveryIsBounded(bool stalledSend)
    {
        FakeTimeProvider time = new();
        DateTimeOffset headersAt = time.GetUtcNow();
        using StalledPostAcknowledgementHandler handler = new(stalledSend);
        EventStoreCommandClient sut = new(new SingleClientFactory(handler), Options(), new FixedUlidFactory(),
            new TestUserContextAccessor("acme", "alice"), EventStoreTestSupport.CreateClassifier(),
            NullLogger<EventStoreCommandClient>.Instance,
            Microsoft.Extensions.Options.Options.Create(new FcShellOptions { CommandDispatchRetryAttempts = 1 }), time);
        List<CommandLifecycleObservation> observations = [];
        Task<CommandResult> dispatch = ((ICommandServiceWithLifecycleObservations)sut).DispatchAsync(
            new ShipOrderCommand(), observations.Add, TestContext.Current.CancellationToken);
        observations.ShouldHaveSingleItem().State.ShouldBe(CommandLifecycleState.Syncing);
        observations.Single().ObservedAt.ShouldBe(headersAt);
        dispatch.IsCompleted.ShouldBeFalse();
        time.Advance(TimeSpan.FromMilliseconds(249));
        handler.Bodies.Count.ShouldBe(1);
        time.Advance(TimeSpan.FromMilliseconds(1));
        await handler.RetryEntered.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        if (!stalledSend) { await handler.StalledBody.ReadAttempted.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken); }
        time.Advance(TimeSpan.FromMilliseconds(1749));
        dispatch.IsCompleted.ShouldBeFalse();
        time.Advance(TimeSpan.FromMilliseconds(1));
        CommandResult accepted = await dispatch.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        accepted.Status.ShouldBe(CommandResultStatus.Accepted);
        accepted.MessageId.ShouldBe("01HVTESTULID");
        accepted.CorrelationId.ShouldBeNull();
        observations.Count.ShouldBe(1);
        CancellationToken abandonedToken = stalledSend ? handler.RetryToken : handler.StalledBody.ObservedToken;
        TaskCompletionSource cancellationObserved = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using CancellationTokenRegistration cancellationRegistration = abandonedToken.Register(() => cancellationObserved.TrySetResult());
        await cancellationObserved.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        abandonedToken.IsCancellationRequested.ShouldBeTrue();
        handler.Bodies.Count.ShouldBe(2);
        using JsonDocument original = JsonDocument.Parse(handler.Bodies[0]);
        using JsonDocument retry = JsonDocument.Parse(handler.Bodies[1]);
        retry.RootElement.GetProperty("messageId").GetString().ShouldBe(original.RootElement.GetProperty("messageId").GetString());
        handler.ReleaseRetry.TrySetResult(new(HttpStatusCode.Accepted));
        time.Advance(TimeSpan.FromSeconds(10));
        handler.Bodies.Count.ShouldBe(2);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OptionalRetryDelayAndAuthorizationShareTheRecoveryBudget(bool stalledAuthorization)
    {
        FakeTimeProvider time = new();
        TaskCompletionSource<string?> token = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource<object> authorizing = new(TaskCreationOptions.RunContinuationsAsynchronously);
        int authorizationCalls = 0;
        EventStoreOptions options = Options().Value;
        options.AccessTokenProvider = _ => ++authorizationCalls == 1
            ? ValueTask.FromResult<string?>("token")
            : AwaitToken();
        ValueTask<string?> AwaitToken()
        {
            authorizing.TrySetResult(new object());
            return new(token.Task);
        }
        RecordingHandler handler = new(_ => new(HttpStatusCode.Accepted) { Content = new StringContent("{", Encoding.UTF8, "application/json") });
        EventStoreCommandClient sut = new(new SingleClientFactory(handler), Microsoft.Extensions.Options.Options.Create(options), new FixedUlidFactory(),
            new TestUserContextAccessor("acme", "alice"), EventStoreTestSupport.CreateClassifier(), NullLogger<EventStoreCommandClient>.Instance,
            Microsoft.Extensions.Options.Options.Create(new FcShellOptions {
                CommandDispatchRetryAttempts = 1, CommandDispatchRetryDelayMs = stalledAuthorization ? 250 : 3000,
            }), time);
        List<CommandLifecycleObservation> observations = [];
        Task<CommandResult> dispatch = ((ICommandServiceWithLifecycleObservations)sut).DispatchAsync(
            new ShipOrderCommand(), observations.Add, TestContext.Current.CancellationToken);
        observations.ShouldHaveSingleItem().ObservedAt.ShouldBe(time.GetUtcNow());
        if (stalledAuthorization)
        {
            time.Advance(TimeSpan.FromMilliseconds(250));
            await authorizing.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        }
        time.Advance(TimeSpan.FromMilliseconds(stalledAuthorization ? 1750 : 2000));
        CommandResult accepted = await dispatch.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        accepted.Status.ShouldBe(CommandResultStatus.Accepted);
        accepted.CorrelationId.ShouldBeNull();
        token.TrySetResult("late token");
        time.Advance(TimeSpan.FromSeconds(10));
        handler.Bodies.Count.ShouldBe(1);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task AcceptedRecoveryReturnsAtItsBoundWhileCancellationCleanupBlocksOrThrows(bool duringRetry, bool throwingCallback)
    {
        FakeTimeProvider time = new();
        using BlockingAcceptedCancellationContent content = new(throwingCallback);
        int sends = 0;
        RecordingHandler handler = new(_ => new(HttpStatusCode.Accepted)
        {
            Content = duringRetry && ++sends == 1
                ? new StringContent("{", Encoding.UTF8, "application/json") : content,
        });
        EventStoreCommandClient sut = new(new SingleClientFactory(handler), Options(), new FixedUlidFactory(),
            new TestUserContextAccessor("acme", "alice"), EventStoreTestSupport.CreateClassifier(),
            NullLogger<EventStoreCommandClient>.Instance,
            Microsoft.Extensions.Options.Options.Create(new FcShellOptions { CommandDispatchRetryAttempts = duringRetry ? 1 : 0 }), time);
        List<CommandLifecycleObservation> observations = [];
        DateTimeOffset headersAt = time.GetUtcNow();
        Task<CommandResult> dispatch = ((ICommandServiceWithLifecycleObservations)sut).DispatchAsync(
            new ShipOrderCommand(), observations.Add, TestContext.Current.CancellationToken);
        try
        {
            if (duringRetry) { time.Advance(TimeSpan.FromMilliseconds(250)); }
            await content.ReadAttempted.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            time.Advance(TimeSpan.FromMilliseconds(duringRetry ? 1749 : 1999));
            dispatch.IsCompleted.ShouldBeFalse();
            time.Advance(TimeSpan.FromMilliseconds(1));
            await content.CancellationEntered.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            content.CancellationCompleted.Task.IsCompleted.ShouldBeFalse();
            CommandResult accepted = await dispatch.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            accepted.Status.ShouldBe(CommandResultStatus.Accepted);
            accepted.MessageId.ShouldBe("01HVTESTULID");
            accepted.CorrelationId.ShouldBeNull();
            observations.ShouldHaveSingleItem().ObservedAt.ShouldBe(headersAt);
            handler.Bodies.Count.ShouldBe(duringRetry ? 2 : 1);
            if (duringRetry)
            {
                using JsonDocument first = JsonDocument.Parse(handler.Bodies[0]);
                using JsonDocument second = JsonDocument.Parse(handler.Bodies[1]);
                first.RootElement.GetProperty("messageId").GetString()
                    .ShouldBe(second.RootElement.GetProperty("messageId").GetString());
            }
        }
        finally
        {
            content.ReleaseCancellation();
            await content.CancellationCompleted.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            await content.ReadCompleted.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        }
        // Cleanup includes the callback fault and abandoned read before releasing the source.
        SpinWait.SpinUntil(() =>
        {
            try { _ = content.ObservedToken.WaitHandle; return false; }
            catch (ObjectDisposedException) { return true; }
        }, TimeSpan.FromSeconds(5)).ShouldBeTrue();
        (await dispatch.ConfigureAwait(true)).Status.ShouldBe(CommandResultStatus.Accepted);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task UncooperativeAcceptedRecoveryReleasesCleanupAfterFiniteBoundAndIgnoresLateEvidence(bool duringRetry, bool lateFault)
    {
        FakeTimeProvider time = new();
        using UncooperativeAcceptedContent content = new();
        int sends = 0;
        RecordingHandler handler = new(_ => new(HttpStatusCode.Accepted)
        {
            Content = duringRetry && ++sends == 1
                ? new StringContent("{", Encoding.UTF8, "application/json") : content,
        });
        EventStoreCommandClient sut = new(new SingleClientFactory(handler), Options(), new FixedUlidFactory(),
            new TestUserContextAccessor("acme", "alice"), EventStoreTestSupport.CreateClassifier(),
            NullLogger<EventStoreCommandClient>.Instance,
            Microsoft.Extensions.Options.Options.Create(new FcShellOptions { CommandDispatchRetryAttempts = duringRetry ? 1 : 0 }), time);

        Task<CommandResult> dispatch = sut.DispatchAsync(new ShipOrderCommand(), TestContext.Current.CancellationToken);
        if (duringRetry)
        {
            time.Advance(TimeSpan.FromMilliseconds(250));
        }
        await content.ReadAttempted.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        TaskCompletionSource cancellationObserved = new(TaskCreationOptions.RunContinuationsAsynchronously);
        using CancellationTokenRegistration cancellationRegistration = content.ObservedToken.Register(() => cancellationObserved.TrySetResult());
        time.Advance(TimeSpan.FromMilliseconds(duringRetry ? 1750 : 2000));
        CommandResult accepted = await dispatch.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        await cancellationObserved.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        accepted.Status.ShouldBe(CommandResultStatus.Accepted);
        accepted.MessageId.ShouldBe("01HVTESTULID");
        accepted.CorrelationId.ShouldBeNull();
        content.ObservedToken.IsCancellationRequested.ShouldBeTrue();
        content.ReadCompleted.Task.IsCompleted.ShouldBeFalse();
        handler.Bodies.Count.ShouldBe(duringRetry ? 2 : 1);

        time.Advance(TimeSpan.FromSeconds(1));
        SpinWait.SpinUntil(() =>
        {
            try { _ = content.ObservedToken.WaitHandle; return false; }
            catch (ObjectDisposedException) { return true; }
        }, TimeSpan.FromSeconds(5)).ShouldBeTrue();
        content.ReadCompleted.Task.IsCompleted.ShouldBeFalse();

        if (lateFault)
        {
            content.FailLate();
        }
        else
        {
            content.CompleteSuccessfully();
        }
        await content.ReadCompleted.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        (await dispatch.ConfigureAwait(true)).ShouldBe(accepted);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public async Task AcceptedCleanupDoesNotIsolateCallbackOrDirectOrNestedFatalFaults(int faultSource)
    {
        using CancellationTokenSource cancellation = new();
        OutOfMemoryException fatal = (OutOfMemoryException)Activator.CreateInstance(typeof(OutOfMemoryException), "fatal cleanup")!;
        using CancellationTokenRegistration registration = cancellation.Token.Register(() =>
        {
            if (faultSource == 0) { System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(fatal).Throw(); }
        });
        Task recovery = faultSource switch
        {
            1 => Task.FromException(fatal),
            2 => Task.FromException(new AggregateException(fatal)),
            _ => Task.CompletedTask,
        };
        Task cleanup = (Task)typeof(EventStoreCommandClient)
            .GetMethod("CompleteAcceptedCleanupAsync", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!
            .Invoke(null, [cancellation, recovery, TimeProvider.System])!;
        if (faultSource == 1)
        {
            (await Should.ThrowAsync<OutOfMemoryException>(() => cleanup)).ShouldBeSameAs(fatal);
        }
        else
        {
            AggregateException failure = await Should.ThrowAsync<AggregateException>(() => cleanup);
            failure.Flatten().InnerExceptions.ShouldContain(fatal);
        }
    }

    [Fact]
    public async Task AcceptedCleanupDisposalDoesNotBlockCallerWhileParentCallbackIsHeld()
    {
        // Linked-source disposal waits for the parent's propagation callback; a provider callback
        // held there must not block the thread that started cleanup.
        using CancellationTokenSource parent = new();
        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(parent.Token);
        using ManualResetEventSlim callbackHeld = new();
        using ManualResetEventSlim release = new();
        using CancellationTokenRegistration registration = linked.Token.Register(() =>
        {
            callbackHeld.Set();
            _ = release.Wait(TimeSpan.FromSeconds(30));
        });
        Task cancelParent = Task.Factory.StartNew(parent.Cancel, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        Task? cleanup = null;
        try
        {
            callbackHeld.Wait(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken).ShouldBeTrue();

            Task<Task> start = Task.Factory.StartNew(
                () => (Task)typeof(EventStoreCommandClient)
                    .GetMethod("CompleteAcceptedCleanupAsync", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!
                    .Invoke(null, [linked, Task.CompletedTask, TimeProvider.System])!,
                CancellationToken.None,
                TaskCreationOptions.LongRunning,
                TaskScheduler.Default);
            cleanup = await start.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            cleanup.IsCompleted.ShouldBeFalse();
        }
        finally
        {
            release.Set();
        }

        await cancelParent.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        await cleanup!.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
    }

}
