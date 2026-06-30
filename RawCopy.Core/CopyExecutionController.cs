// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.CopyExecutionController
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

using System;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace RawCopy.Core;

public sealed class CopyExecutionController
{
  private readonly object sync = new object();
  private TaskCompletionSource<bool> resumeTcs = CopyExecutionController.CompletedSource();
  private DateTimeOffset? pausedStartedUtc;
  private TimeSpan accumulatedPaused = TimeSpan.Zero;
  private Func<JobContextChangeRequest, CancellationToken, Task>? jobContextUpdater;

  public bool IsPaused { get; private set; }

  public bool IsStopRequested { get; private set; }

  public bool SupportsLiveJobContext
  {
    get
    {
      lock (this.sync)
        return this.jobContextUpdater != null;
    }
  }

  public void Pause()
  {
    lock (this.sync)
    {
      if (this.IsPaused)
        return;
      this.IsPaused = true;
      this.pausedStartedUtc = new DateTimeOffset?(DateTimeOffset.UtcNow);
      this.resumeTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
    }
  }

  public void Resume()
  {
    lock (this.sync)
    {
      if (!this.IsPaused)
        return;
      this.accumulatedPaused += this.PauseDurationSinceLastTransition(DateTimeOffset.UtcNow);
      this.pausedStartedUtc = new DateTimeOffset?();
      this.IsPaused = false;
      this.resumeTcs.TrySetResult(true);
      this.resumeTcs = CopyExecutionController.CompletedSource();
    }
  }

  public void RequestStop()
  {
    lock (this.sync)
    {
      this.IsStopRequested = true;
      if (!this.IsPaused)
        return;
      this.accumulatedPaused += this.PauseDurationSinceLastTransition(DateTimeOffset.UtcNow);
      this.pausedStartedUtc = new DateTimeOffset?();
      this.IsPaused = false;
      this.resumeTcs.TrySetResult(true);
      this.resumeTcs = CopyExecutionController.CompletedSource();
    }
  }

  public Task WaitIfPausedAsync(CancellationToken cancellationToken)
  {
    Task task;
    lock (this.sync)
    {
      if (!this.IsPaused)
        return Task.CompletedTask;
      task = (Task) this.resumeTcs.Task;
    }
    return task.WaitAsync(cancellationToken);
  }

  public TimeSpan GetPausedElapsed(DateTimeOffset timestampUtc)
  {
    lock (this.sync)
      return this.accumulatedPaused + this.PauseDurationSinceLastTransition(timestampUtc);
  }

  public void SetJobContextUpdater(
    Func<JobContextChangeRequest, CancellationToken, Task>? updater)
  {
    lock (this.sync)
      this.jobContextUpdater = updater;
  }

  public Task ApplyJobContextChangeAsync(
    JobContextChangeRequest request,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    Func<JobContextChangeRequest, CancellationToken, Task> jobContextUpdater;
    lock (this.sync)
      jobContextUpdater = this.jobContextUpdater;
    return jobContextUpdater != null ? jobContextUpdater(request, cancellationToken) : Task.CompletedTask;
  }

  private TimeSpan PauseDurationSinceLastTransition(DateTimeOffset timestampUtc)
  {
    return !this.IsPaused || !this.pausedStartedUtc.HasValue || timestampUtc <= this.pausedStartedUtc.Value ? TimeSpan.Zero : timestampUtc - this.pausedStartedUtc.Value;
  }

  private static TaskCompletionSource<bool> CompletedSource()
  {
    TaskCompletionSource<bool> completionSource = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
    completionSource.TrySetResult(true);
    return completionSource;
  }
}
