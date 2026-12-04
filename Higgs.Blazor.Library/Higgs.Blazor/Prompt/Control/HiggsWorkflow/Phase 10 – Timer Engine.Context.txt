HIGGS WORKFLOW ENGINE – PHASE 10: TIMER ENGINE BLUEPRINT
=========================================================

1. PURPOSE OF TIMER ENGINE
---------------------------
The Timer Engine executes OnTimer rules defined in WorkflowJson:

"OnTimer": [
  {
    "AfterMinutes": 5,
    "Action": "ShowMessage",
    "Message": "You have been editing for too long!"
  }
]

It schedules delayed actions while the page is active.

2. TIMER MODEL (ALREADY DEFINED)
---------------------------------
public sealed class TimerRuleDef
{
    public int AfterMinutes { get; set; }
    public HiggsActionDef Action { get; set; } = new();
}

3. TIMER ENGINE INTERFACE
--------------------------
public interface ITimerEngine
{
    Task ScheduleTimersAsync(
        HiggsEventContext context,
        HiggsWorkflowDefinition workflow);

    void CancelTimersForPage(int featurePageId);
}

4. IMPLEMENTATION (IN-MEMORY, ESSENTIAL VERSION)
-------------------------------------------------
public sealed class TimerEngine : ITimerEngine, IDisposable
{
    private readonly IHiggsActionEngine _actionEngine;
    private readonly Dictionary<string, System.Threading.CancellationTokenSource> _timers
        = new(StringComparer.OrdinalIgnoreCase);

    public TimerEngine(IHiggsActionEngine actionEngine)
    {
        _actionEngine = actionEngine;
    }

    public Task ScheduleTimersAsync(
        HiggsEventContext context,
        HiggsWorkflowDefinition workflow)
    {
        if (workflow.OnTimer == null || workflow.OnTimer.Count == 0)
            return Task.CompletedTask;

        foreach (var timerRule in workflow.OnTimer)
        {
            var key = BuildTimerKey(context.FeaturePageId, timerRule);

            // Cancel any existing timer for this rule
            if (_timers.TryGetValue(key, out var existingCts))
            {
                existingCts.Cancel();
                existingCts.Dispose();
            }

            var cts = new System.Threading.CancellationTokenSource();
            _timers[key] = cts;

            _ = RunTimerAsync(
                timerRule,
                context,
                cts.Token);
        }

        return Task.CompletedTask;
    }

    private async Task RunTimerAsync(
        TimerRuleDef rule,
        HiggsEventContext context,
        System.Threading.CancellationToken cancellationToken)
    {
        try
        {
            var delay = TimeSpan.FromMinutes(rule.AfterMinutes);
            await Task.Delay(delay, cancellationToken);

            if (cancellationToken.IsCancellationRequested)
                return;

            Console.WriteLine($"[TIMER] Firing timer after {rule.AfterMinutes} minutes");

            var actions = new List<HiggsActionDef> { rule.Action };
            var dummyWorkflow = new HiggsWorkflowDefinition(); // not needed here

            await _actionEngine.ExecuteAsync(actions, context, dummyWorkflow);
        }
        catch (TaskCanceledException)
        {
            // Timer cancelled, ignore
        }
    }

    private static string BuildTimerKey(int featurePageId, TimerRuleDef rule)
    {
        return $"{featurePageId}:{rule.AfterMinutes}:{rule.Action.Action}";
    }

    public void CancelTimersForPage(int featurePageId)
    {
        var prefix = featurePageId + ":";
        var keys = _timers.Keys.Where(k => k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).ToList();

        foreach (var key in keys)
        {
            if (_timers.TryGetValue(key, out var cts))
            {
                cts.Cancel();
                cts.Dispose();
            }
            _timers.Remove(key);
        }
    }

    public void Dispose()
    {
        foreach (var kv in _timers)
        {
            kv.Value.Cancel();
            kv.Value.Dispose();
        }
        _timers.Clear();
    }
}

5. DI REGISTRATION
-------------------
services.AddSingleton<ITimerEngine, TimerEngine>();

6. TYPICAL USAGE
-----------------
- After page OnLoad or OnVisible, schedule timers:

await _timerEngine.ScheduleTimersAsync(context, pageWorkflow);

- On page close or navigation away, cancel timers:

_timerEngine.CancelTimersForPage(context.FeaturePageId);

7. BEHAVIOR NOTES
------------------
- This is an in-memory, per-process timer engine.
- For Blazor Server / single-node it works fine.
- For fully distributed/multi-node, a distributed scheduler (e.g., Hangfire) can be used instead.
- Timers are meant for UX nudges, not for critical backend SLAs.

END OF PHASE 10 BLUEPRINT
