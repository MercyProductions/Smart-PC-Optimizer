using Aegis.Shared.Ecosystem;
using Aegis.Shared.Storage;

namespace Aegis.Core.Scheduler;

public sealed class InternalTaskScheduler
{
    private readonly AegisPaths _paths;
    private readonly JsonFileStore _store;

    public InternalTaskScheduler(AegisPaths paths, JsonFileStore store)
    {
        _paths = paths;
        _store = store;
    }

    private string TasksFile => Path.Combine(_paths.Scheduler, "tasks.json");
    private string ExecutionsFile => Path.Combine(_paths.Scheduler, "executions.json");

    public async Task<IReadOnlyList<AegisTaskDefinition>> LoadTasksAsync(CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var tasks = await _store.ReadAsync<List<AegisTaskDefinition>>(TasksFile, cancellationToken);
        if (tasks is { Count: > 0 })
        {
            return tasks;
        }

        tasks =
        [
            new AegisTaskDefinition("task.weekly-standard-scan", "Weekly Standard Scan", "smart-pc-optimizer", "standard-scan", AegisTaskPriority.Normal, [], true, false, "Weekly"),
            new AegisTaskDefinition("task.low-disk-cleanup", "Low Disk Cleanup Reminder", "smart-pc-optimizer", "cleanup-preview", AegisTaskPriority.High, [new AegisTaskCondition("DiskFreePercent", "<", 15)], true, true, "Conditional"),
            new AegisTaskDefinition("task.stability-repair", "Stability Repair Workflow", "smart-pc-optimizer", "stability-workflow", AegisTaskPriority.Critical, [new AegisTaskCondition("CriticalServiceCrashes", ">=", 3)], true, true, "Conditional")
        ];

        await _store.WriteAsync(TasksFile, tasks, cancellationToken);
        return tasks;
    }

    public async Task<IReadOnlyList<AegisTaskDefinition>> QueueEligibleTasksAsync(IReadOnlyDictionary<string, double> signals, CancellationToken cancellationToken = default)
    {
        var tasks = await LoadTasksAsync(cancellationToken);
        return tasks
            .Where(task => task.Conditions.Count == 0 || task.Conditions.All(condition => Matches(condition, signals)))
            .OrderByDescending(task => task.Priority)
            .ToList();
    }

    public async Task AddExecutionAsync(AegisTaskExecution execution, CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var executions = await _store.ReadAsync<List<AegisTaskExecution>>(ExecutionsFile, cancellationToken) ?? [];
        executions.Insert(0, execution);
        await _store.WriteAsync(ExecutionsFile, executions.Take(1000).ToList(), cancellationToken);
    }

    public async Task<IReadOnlyList<AegisTaskExecution>> LoadExecutionsAsync(int count = 100, CancellationToken cancellationToken = default)
    {
        _paths.Ensure();
        var executions = await _store.ReadAsync<List<AegisTaskExecution>>(ExecutionsFile, cancellationToken) ?? [];
        return executions.Take(count).ToList();
    }

    private static bool Matches(AegisTaskCondition condition, IReadOnlyDictionary<string, double> signals)
    {
        signals.TryGetValue(condition.Signal, out var value);
        return condition.Operator switch
        {
            ">" => value > condition.Threshold,
            ">=" => value >= condition.Threshold,
            "<" => value > 0 && value < condition.Threshold,
            "<=" => value > 0 && value <= condition.Threshold,
            "==" => Math.Abs(value - condition.Threshold) < 0.001,
            _ => false
        };
    }
}
