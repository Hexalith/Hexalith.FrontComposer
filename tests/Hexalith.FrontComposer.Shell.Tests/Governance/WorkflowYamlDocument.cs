namespace Hexalith.FrontComposer.Shell.Tests.Governance;

/// <summary>
/// Provides structural GitHub Actions workflow queries over a parsed <see cref="WorkflowYamlNode"/>
/// root mapping so governance tests remain invariant to legal YAML reformatting (flow collections,
/// key ordering, comments, quoting, and indentation).
/// </summary>
internal sealed class WorkflowYamlDocument
{
    private WorkflowYamlDocument(WorkflowYamlNode root)
    {
        Root = root;
    }

    /// <summary>
    /// Gets the parsed root mapping node of the workflow document.
    /// </summary>
    public WorkflowYamlNode Root { get; }

    /// <summary>
    /// Parses a GitHub Actions workflow YAML file into a <see cref="WorkflowYamlDocument"/>.
    /// </summary>
    /// <param name="yaml">The raw YAML workflow text.</param>
    /// <returns>The parsed <see cref="WorkflowYamlDocument"/>.</returns>
    /// <exception cref="FormatException">Thrown when the YAML is malformed or its root is not a mapping.</exception>
    public static WorkflowYamlDocument Parse(string yaml)
    {
        WorkflowYamlNode root = WorkflowYamlParser.Parse(yaml);
        if (root.Kind != WorkflowYamlNodeKind.Mapping)
        {
            throw new FormatException($"Expected workflow YAML root to be a mapping, but found {root.Kind}.");
        }

        return new WorkflowYamlDocument(root);
    }

    /// <summary>
    /// Returns the top-level <c>on</c> trigger node, throwing if absent.
    /// </summary>
    /// <returns>The parsed <c>on</c> node.</returns>
    public WorkflowYamlNode GetOnNode()
        => Root.GetRequiredProperty("on");

    /// <summary>
    /// Returns the declared GitHub Actions trigger names from the top-level <c>on</c> node,
    /// supporting scalar (<c>on: push</c>), sequence (<c>on: [push, pull_request]</c>), and
    /// mapping (<c>on: { push: {} }</c> or block mapping) forms.
    /// </summary>
    /// <returns>The declared trigger names in document order.</returns>
    public IReadOnlyList<string> GetTriggerNames()
    {
        if (!Root.TryGetProperty("on", out WorkflowYamlNode onNode))
        {
            return [];
        }

        return onNode.Kind switch
        {
            WorkflowYamlNodeKind.Scalar when onNode.ScalarValue is not null => [onNode.ScalarValue],
            WorkflowYamlNodeKind.Sequence => onNode.GetSequenceScalars(),
            WorkflowYamlNodeKind.Mapping => [.. onNode.MappingEntries.Keys],
            WorkflowYamlNodeKind.Null => [],
            _ => [],
        };
    }

    /// <summary>
    /// Determines whether the workflow declares the specified trigger event name under <c>on</c>.
    /// </summary>
    /// <param name="triggerName">The exact GitHub Actions trigger name (for example, <c>push</c> or <c>workflow_dispatch</c>).</param>
    /// <returns><see langword="true"/> if the trigger is declared; otherwise <see langword="false"/>.</returns>
    public bool HasTrigger(string triggerName)
    {
        ArgumentException.ThrowIfNullOrEmpty(triggerName);
        return GetTriggerNames().Contains(triggerName, StringComparer.Ordinal);
    }

    /// <summary>
    /// Attempts to retrieve the configuration node for a declared trigger under <c>on</c>.
    /// When <c>on</c> is a scalar or sequence containing <paramref name="triggerName"/>, returns
    /// <see langword="true"/> with <see cref="WorkflowYamlNode.Null"/>.
    /// </summary>
    /// <param name="triggerName">The exact GitHub Actions trigger name.</param>
    /// <param name="config">When this method returns, contains the trigger's configuration node if declared.</param>
    /// <returns><see langword="true"/> if the trigger is declared; otherwise <see langword="false"/>.</returns>
    public bool TryGetTriggerConfig(string triggerName, out WorkflowYamlNode config)
    {
        ArgumentException.ThrowIfNullOrEmpty(triggerName);
        if (!Root.TryGetProperty("on", out WorkflowYamlNode onNode))
        {
            config = WorkflowYamlNode.Null();
            return false;
        }

        if (onNode.Kind == WorkflowYamlNodeKind.Mapping)
        {
            return onNode.TryGetProperty(triggerName, out config);
        }

        if (HasTrigger(triggerName))
        {
            config = WorkflowYamlNode.Null();
            return true;
        }

        config = WorkflowYamlNode.Null();
        return false;
    }

    /// <summary>
    /// Determines whether the declared trigger runs for the specified branch (either because no
    /// branch filter restricts it or because its <c>branches</c> list includes <paramref name="branch"/>
    /// and <c>branches-ignore</c> does not exclude it).
    /// </summary>
    /// <param name="triggerName">The exact GitHub Actions trigger name (for example, <c>push</c> or <c>pull_request</c>).</param>
    /// <param name="branch">The branch name that must be covered (for example, <c>main</c>).</param>
    /// <returns><see langword="true"/> if the trigger covers <paramref name="branch"/>; otherwise <see langword="false"/>.</returns>
    public bool TriggerCoversBranch(string triggerName, string branch)
    {
        ArgumentException.ThrowIfNullOrEmpty(triggerName);
        ArgumentException.ThrowIfNullOrEmpty(branch);

        if (!TryGetTriggerConfig(triggerName, out WorkflowYamlNode config))
        {
            return false;
        }

        if (config.Kind == WorkflowYamlNodeKind.Null)
        {
            return true;
        }

        if (config.Kind != WorkflowYamlNodeKind.Mapping)
        {
            return false;
        }

        if (config.TryGetProperty("branches-ignore", out WorkflowYamlNode ignoredNode))
        {
            if (ignoredNode.Kind != WorkflowYamlNodeKind.Sequence)
            {
                return false;
            }

            IReadOnlyList<string> ignored = ignoredNode.GetSequenceScalars();
            if (ignored.Contains(branch, StringComparer.Ordinal)
                || ignored.Contains("*", StringComparer.Ordinal)
                || ignored.Contains("**", StringComparer.Ordinal))
            {
                return false;
            }
        }

        if (config.TryGetProperty("branches", out WorkflowYamlNode branchesNode))
        {
            if (branchesNode.Kind != WorkflowYamlNodeKind.Sequence)
            {
                return false;
            }

            IReadOnlyList<string> branches = branchesNode.GetSequenceScalars();
            return branches.Contains(branch, StringComparer.Ordinal)
                && !branches.Contains($"!{branch}", StringComparer.Ordinal);
        }

        // Tag-only filters on push do not trigger on branch pushes.
        if (config.TryGetProperty("tags", out _) || config.TryGetProperty("tags-ignore", out _))
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Determines whether any mapping anywhere inside the top-level <c>on</c> block declares the
    /// specified exact key (for example, <c>paths</c> or <c>paths-ignore</c>).
    /// </summary>
    /// <param name="key">The exact YAML mapping key to search for inside <c>on</c>.</param>
    /// <returns><see langword="true"/> if <c>on</c> contains <paramref name="key"/> anywhere in its subtree; otherwise <see langword="false"/>.</returns>
    public bool HasOnMappingKey(string key)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        return Root.TryGetProperty("on", out WorkflowYamlNode onNode)
            && onNode.ContainsMappingKeyRecursive(key);
    }

    /// <summary>
    /// Attempts to retrieve a job mapping from the top-level <c>jobs</c> mapping.
    /// </summary>
    /// <param name="jobId">The exact job identifier.</param>
    /// <param name="job">When this method returns, contains the job mapping node if found.</param>
    /// <returns><see langword="true"/> if <c>jobs.<paramref name="jobId"/></c> exists and is a mapping; otherwise <see langword="false"/>.</returns>
    public bool TryGetJob(string jobId, out WorkflowYamlNode job)
    {
        ArgumentException.ThrowIfNullOrEmpty(jobId);
        if (Root.TryGetProperty("jobs", out WorkflowYamlNode jobsNode)
            && jobsNode.TryGetProperty(jobId, out WorkflowYamlNode jobNode)
            && jobNode.Kind == WorkflowYamlNodeKind.Mapping)
        {
            job = jobNode;
            return true;
        }

        job = WorkflowYamlNode.Null();
        return false;
    }

    /// <summary>
    /// Retrieves a required job mapping from the top-level <c>jobs</c> mapping.
    /// </summary>
    /// <param name="jobId">The exact job identifier.</param>
    /// <returns>The job mapping node.</returns>
    public WorkflowYamlNode GetRequiredJob(string jobId)
    {
        ArgumentException.ThrowIfNullOrEmpty(jobId);
        if (TryGetJob(jobId, out WorkflowYamlNode job))
        {
            return job;
        }

        throw new KeyNotFoundException($"Workflow does not define job '{jobId}'.");
    }

    /// <summary>
    /// Returns all job mappings declared under the top-level <c>jobs</c> key.
    /// </summary>
    /// <returns>A dictionary of job identifier to job mapping node.</returns>
    public IReadOnlyDictionary<string, WorkflowYamlNode> GetAllJobs()
    {
        if (!Root.TryGetProperty("jobs", out WorkflowYamlNode jobsNode)
            || jobsNode.Kind != WorkflowYamlNodeKind.Mapping)
        {
            return new Dictionary<string, WorkflowYamlNode>(StringComparer.Ordinal);
        }

        return jobsNode.MappingEntries;
    }

    /// <summary>
    /// Returns the ordered step mapping nodes for the specified job.
    /// </summary>
    /// <param name="jobId">The exact job identifier.</param>
    /// <returns>The ordered step nodes, or an empty list if the job defines no <c>steps</c>.</returns>
    public IReadOnlyList<WorkflowYamlNode> GetJobSteps(string jobId)
    {
        WorkflowYamlNode job = GetRequiredJob(jobId);
        if (!job.TryGetProperty("steps", out WorkflowYamlNode stepsNode)
            || stepsNode.Kind != WorkflowYamlNodeKind.Sequence)
        {
            return [];
        }

        return stepsNode.SequenceItems;
    }

    /// <summary>
    /// Finds all step mapping nodes in the specified job whose <c>name</c> scalar equals
    /// <paramref name="stepName"/>.
    /// </summary>
    /// <param name="jobId">The exact job identifier.</param>
    /// <param name="stepName">The exact step <c>name</c> scalar.</param>
    /// <returns>All matching step nodes in order.</returns>
    public IReadOnlyList<WorkflowYamlNode> FindNamedSteps(string jobId, string stepName)
    {
        ArgumentException.ThrowIfNullOrEmpty(stepName);
        List<WorkflowYamlNode> matches = [];
        foreach (WorkflowYamlNode step in GetJobSteps(jobId))
        {
            if (step.TryGetScalar("name", out string? name)
                && string.Equals(name, stepName, StringComparison.Ordinal))
            {
                matches.Add(step);
            }
        }

        return matches;
    }

    /// <summary>
    /// Finds all step mapping nodes across every job in the workflow whose <c>name</c> scalar
    /// equals <paramref name="stepName"/>.
    /// </summary>
    /// <param name="stepName">The exact step <c>name</c> scalar.</param>
    /// <returns>All matching step nodes across all jobs.</returns>
    public IReadOnlyList<WorkflowYamlNode> FindNamedStepsAcrossWorkflow(string stepName)
    {
        ArgumentException.ThrowIfNullOrEmpty(stepName);
        List<WorkflowYamlNode> matches = [];
        foreach (string jobId in GetAllJobs().Keys)
        {
            matches.AddRange(FindNamedSteps(jobId, stepName));
        }

        return matches;
    }

    /// <summary>
    /// Attempts to retrieve the <c>strategy</c> mapping of the specified job.
    /// </summary>
    /// <param name="jobId">The exact job identifier.</param>
    /// <param name="strategy">When this method returns, contains the strategy mapping if present.</param>
    /// <returns><see langword="true"/> if the job defines a <c>strategy</c> mapping; otherwise <see langword="false"/>.</returns>
    public bool TryGetJobStrategy(string jobId, out WorkflowYamlNode strategy)
    {
        if (TryGetJob(jobId, out WorkflowYamlNode job)
            && job.TryGetProperty("strategy", out WorkflowYamlNode strategyNode)
            && strategyNode.Kind == WorkflowYamlNodeKind.Mapping)
        {
            strategy = strategyNode;
            return true;
        }

        strategy = WorkflowYamlNode.Null();
        return false;
    }

    /// <summary>
    /// Attempts to retrieve the <c>permissions</c> node of the specified job.
    /// </summary>
    /// <param name="jobId">The exact job identifier.</param>
    /// <param name="permissions">When this method returns, contains the permissions node if present.</param>
    /// <returns><see langword="true"/> if the job defines <c>permissions</c>; otherwise <see langword="false"/>.</returns>
    public bool TryGetJobPermissions(string jobId, out WorkflowYamlNode permissions)
    {
        if (TryGetJob(jobId, out WorkflowYamlNode job)
            && job.TryGetProperty("permissions", out WorkflowYamlNode permissionsNode))
        {
            permissions = permissionsNode;
            return true;
        }

        permissions = WorkflowYamlNode.Null();
        return false;
    }

    /// <summary>
    /// Fail-closed check determining whether a job or step mapping declares a <c>continue-on-error</c>
    /// property whose value is anything other than an explicit unquoted <c>false</c>.
    /// </summary>
    /// <param name="mappingNode">The job or step mapping node to inspect.</param>
    /// <returns>
    /// <see langword="true"/> if <c>continue-on-error</c> is present and not an explicit plain
    /// <c>false</c>; otherwise <see langword="false"/>.
    /// </returns>
    public static bool MayContinueOnError(WorkflowYamlNode mappingNode)
    {
        ArgumentNullException.ThrowIfNull(mappingNode);
        if (!mappingNode.TryGetProperty("continue-on-error", out WorkflowYamlNode directive))
        {
            return false;
        }

        return !(directive.Kind == WorkflowYamlNodeKind.Scalar
            && directive.IsPlainScalar
            && string.Equals(directive.ScalarValue, "false", StringComparison.OrdinalIgnoreCase));
    }
}
