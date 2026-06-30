// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.CopyEngine
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace RawCopy.Core;

public sealed class CopyEngine : ICopyEngine
{
  private const int DefaultBlockSize = 1048576 /*0x100000*/;
  private const int RecoveryBlockSize = 4096 /*0x1000*/;
  private readonly IEndpointStreamFactory streamFactory;

  public CopyEngine(IEndpointStreamFactory streamFactory) => this.streamFactory = streamFactory;

  public async Task ExecuteAsync(
    CopyPlan plan,
    IProgress<CopyProgress> progress,
    IProgress<CopyLogEntry>? logProgress = null,
    CopyExecutionController? controller = null,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    if (controller == null)
      controller = new CopyExecutionController();
    CopyEngine.ValidatePlan(plan);
    Stream sourceStream = await this.streamFactory.OpenSourceReadAsync(plan.Source, cancellationToken).ConfigureAwait(false);
    try
    {
      DateTimeOffset startedUtc = DateTimeOffset.UtcNow;
      Stopwatch activeStopwatch = new Stopwatch();
      long sourceLogicalBytes = plan.Source.Identity.SizeBytes;
      if (sourceLogicalBytes <= 0L && sourceStream.CanSeek)
        sourceLogicalBytes = sourceStream.Length;
      if (sourceLogicalBytes < 0L || sourceLogicalBytes == 0L && plan.Source.Kind == EndpointKind.PhysicalDrive)
        throw new InvalidOperationException("Unable to determine the source size.");
      if (plan.SourceOffsetBytes < 0L || plan.TargetOffsetBytes < 0L)
        throw new InvalidOperationException("Copy offsets must be non-negative.");
      if (plan.SourceOffsetBytes > sourceLogicalBytes)
        throw new InvalidOperationException("Source offset is beyond the source size.");
      long bytesRemainingToCopy = sourceLogicalBytes - plan.SourceOffsetBytes;
      ICopyExecutionSession session = await this.streamFactory.PrepareAsync(plan, bytesRemainingToCopy, logProgress, cancellationToken).ConfigureAwait(false);
      await using (session.ConfigureAwait(false))
      {
        byte[] blockBuffer;
        Stream targetStream;
        using (CopyHashingSession hashingSession = new CopyHashingSession(plan.HashAlgorithms))
        {
          session.SetTimingSnapshotProvider((Func<CopyTimingSnapshot>) (() =>
          {
            DateTimeOffset utcNow = DateTimeOffset.UtcNow;
            return new CopyTimingSnapshot(utcNow, activeStopwatch.Elapsed, controller.GetPausedElapsed(utcNow));
          }));
          session.AddLogEntry(new CopyLogEntry(startedUtc, "Copy session started."));
          session.AddLogEntry(new CopyLogEntry(DateTimeOffset.UtcNow, "Source: " + plan.Source.DetailedDisplayName));
          session.AddLogEntry(new CopyLogEntry(DateTimeOffset.UtcNow, "Target: " + plan.Target.DetailedDisplayName));
          if (plan.SourceOffsetBytes > 0L || plan.TargetOffsetBytes > 0L)
            session.AddLogEntry(new CopyLogEntry(DateTimeOffset.UtcNow, $"Offsets: source {plan.SourceOffsetBytes:N0} bytes, target {plan.TargetOffsetBytes:N0} bytes."));
          IReadOnlyList<string> operatorNotes = plan.OperatorNotes;
          if (operatorNotes != null && operatorNotes.Count > 0)
          {
            foreach (string operatorNote in (IEnumerable<string>) plan.OperatorNotes)
              session.AddLogEntry(new CopyLogEntry(DateTimeOffset.UtcNow, operatorNote));
          }
          if (plan.Kind == TransferKind.ReadOnly)
            session.AddLogEntry(new CopyLogEntry(DateTimeOffset.UtcNow, "Read Only mode selected. No output will be written."));
          if (hashingSession.Enabled)
          {
            session.AddLogEntry(new CopyLogEntry(DateTimeOffset.UtcNow, $"Hashing enabled: {CopyHashingSession.FormatAlgorithms(plan.HashAlgorithms)}."));
            session.AddLogEntry(new CopyLogEntry(DateTimeOffset.UtcNow, "Hashes cover committed logical acquisition bytes after recovery and zero-fill handling."));
          }
          else
            session.AddLogEntry(new CopyLogEntry(DateTimeOffset.UtcNow, "Hashing disabled."));
          if (plan.Target.Kind == EndpointKind.PhysicalDrive && plan.Target.Identity.SizeBytes > 0L && bytesRemainingToCopy + plan.TargetOffsetBytes > plan.Target.Identity.SizeBytes)
            throw new InvalidOperationException("Target drive is smaller than the source.");
          blockBuffer = new byte[1048576 /*0x100000*/];
          long bytesCompleted = 0;
          if (hashingSession.Enabled && plan.ExistingTargetMode == ExistingTargetMode.Resume)
          {
            await CopyEngine.ReplayHashStateAsync(this.streamFactory, session, plan, hashingSession, progress, sourceLogicalBytes, cancellationToken).ConfigureAwait(false);
            CopyEngine.ReportProgress(progress, plan.Source, plan.SourceOffsetBytes, sourceLogicalBytes, 0L, TimeSpan.Zero, resetSpeedWindow: true);
          }
          else
            CopyEngine.ReportProgress(progress, plan.Source, plan.SourceOffsetBytes, sourceLogicalBytes, 0L, TimeSpan.Zero, resetSpeedWindow: true);
          targetStream = await session.OpenTargetWriteAsync(cancellationToken).ConfigureAwait(false);
          try
          {
            //int num1;
            //int num2 = num1 - 4;
            try
            {
              session.AttachExecutionController(controller);
              CopyEngine.SeekIfSupported(sourceStream, plan.SourceOffsetBytes, "source");
              if (!CopyEngine.UsesManagedResumePosition(plan.Target))
                CopyEngine.SeekIfSupported(targetStream, plan.TargetOffsetBytes, "target");
              activeStopwatch.Start();
              while (bytesCompleted < bytesRemainingToCopy)
              {
                cancellationToken.ThrowIfCancellationRequested();
                if (controller.IsPaused)
                  activeStopwatch.Stop();
                await controller.WaitIfPausedAsync(cancellationToken).ConfigureAwait(false);
                if (!activeStopwatch.IsRunning)
                  activeStopwatch.Start();
                if (!controller.IsStopRequested)
                {
                  int bytesRead = await CopyEngine.ReadChunkAsync(session, plan.Source, sourceStream, blockBuffer, (int) Math.Min(1048576L /*0x100000*/, bytesRemainingToCopy - bytesCompleted), plan.SourceOffsetBytes + bytesCompleted, cancellationToken).ConfigureAwait(false);
                  if (bytesRead <= 0)
                    throw new EndOfStreamException("Source ended before the expected number of bytes were copied.");
                  if (bytesCompleted + (long) bytesRead > bytesRemainingToCopy)
                    throw new InvalidDataException("Source block exceeds the expected copy length.");
                  await targetStream.WriteAsync((ReadOnlyMemory<byte>) blockBuffer.AsMemory<byte>(0, bytesRead), cancellationToken).ConfigureAwait(false);
                  if (hashingSession.Enabled)
                    hashingSession.AppendCommittedBytes((ReadOnlySpan<byte>) blockBuffer.AsSpan<byte>(0, bytesRead));
                  bytesCompleted += (long) bytesRead;
                  CopyEngine.ReportProgress(progress, plan.Source, plan.SourceOffsetBytes + bytesCompleted, sourceLogicalBytes, bytesCompleted, activeStopwatch.Elapsed);
                }
                else
                  break;
              }
              await targetStream.FlushAsync(cancellationToken).ConfigureAwait(false);
              activeStopwatch.Stop();
              DateTimeOffset utcNow = DateTimeOffset.UtcNow;
              CopyCompletionStatus status = controller.IsStopRequested ? CopyCompletionStatus.Stopped : CopyCompletionStatus.Completed;
              CopyCompletionInfo completionInfo = CopyEngine.CreateCompletionInfo(status, startedUtc, utcNow, bytesCompleted, bytesRemainingToCopy, activeStopwatch.Elapsed, controller.GetPausedElapsed(utcNow), status != CopyCompletionStatus.Completed || !hashingSession.Enabled ? (CopyHashSummary) null : hashingSession.FinalizeHashes());
              if ((object) completionInfo.HashSummary != null)
              {
                foreach (CopyHashResult result in (IEnumerable<CopyHashResult>) completionInfo.HashSummary.Results)
                  session.AddLogEntry(new CopyLogEntry(utcNow, $"{CopyHashingSession.FormatAlgorithms(result.Algorithm)}: {result.HexDigest}"));
              }
              else if (status == CopyCompletionStatus.Stopped && hashingSession.Enabled && plan.Target.Kind != EndpointKind.ReadOnlyTarget)
                session.AddLogEntry(new CopyLogEntry(utcNow, "Hash state will be rebuilt from committed target bytes when this acquisition is resumed."));
              session.AddLogEntry(new CopyLogEntry(utcNow, controller.IsStopRequested ? "Copy stopped for resume later." : "Copy complete."));
              await session.CompleteAsync(completionInfo, cancellationToken).ConfigureAwait(false);
              CopyEngine.ReportProgress(progress, plan.Source, plan.SourceOffsetBytes + bytesCompleted, sourceLogicalBytes, bytesCompleted, activeStopwatch.Elapsed);
            }
            catch (OperationCanceledException ex)
            {
              activeStopwatch.Stop();
              session.AddLogEntry(new CopyLogEntry(DateTimeOffset.UtcNow, "Copy cancelled."));
              throw;
            }
            catch (Exception ex)
            {
              activeStopwatch.Stop();
              session.AddLogEntry(new CopyLogEntry(DateTimeOffset.UtcNow, "Copy failed: " + ex.Message));
              throw;
            }
          }
          finally
          {
            await targetStream.DisposeAsync().ConfigureAwait(false);
          }
        }
        blockBuffer = (byte[]) null;
        targetStream = (Stream) null;
      }
      session = (ICopyExecutionSession) null;
    }
    finally
    {
      await sourceStream.DisposeAsync().ConfigureAwait(false);
    }
  }

  public Task ExecuteAsync(
    CopyPlan plan,
    IProgress<CopyProgress> progress,
    CancellationToken cancellationToken)
  {
    return this.ExecuteAsync(plan, progress, (IProgress<CopyLogEntry>) null, (CopyExecutionController) null, cancellationToken);
  }

  private static void ValidatePlan(CopyPlan plan)
  {
    if (plan.SourceOffsetBytes < 0L || plan.TargetOffsetBytes < 0L)
      throw new InvalidOperationException("Copy offsets must be non-negative.");
    if (plan.Source.Kind == EndpointKind.ImageFile && plan.Target.Kind == EndpointKind.ImageFile && string.Equals(Path.GetFullPath(plan.Source.Path), Path.GetFullPath(plan.Target.Path), StringComparison.OrdinalIgnoreCase))
      throw new InvalidOperationException("Source and target image files must be different.");
    if (plan.Source.Kind == EndpointKind.PhysicalDrive && plan.Target.Kind == EndpointKind.PhysicalDrive && string.Equals(plan.Source.Path, plan.Target.Path, StringComparison.OrdinalIgnoreCase))
      throw new InvalidOperationException("Source and target physical drives must be different.");
    if (plan.Target.Kind == EndpointKind.ReadOnlyTarget && plan.TargetOffsetBytes != 0L)
      throw new InvalidOperationException("Read Only mode does not support a target offset.");
  }

  private static void SeekIfSupported(Stream stream, long offset, string role)
  {
    if (offset <= 0L)
      return;
    if (!stream.CanSeek)
      throw new InvalidOperationException($"The {role} stream does not support resume or offset seeks.");
    stream.Seek(offset, SeekOrigin.Begin);
  }

  private static bool UsesManagedResumePosition(CopyEndpoint endpoint)
  {
    return endpoint.Kind == EndpointKind.ImageFile && endpoint.IsCompressedImage;
  }

  private static async Task ReplayHashStateAsync(
    IEndpointStreamFactory streamFactory,
    ICopyExecutionSession session,
    CopyPlan plan,
    CopyHashingSession hashingSession,
    IProgress<CopyProgress> progress,
    long totalBytes,
    CancellationToken cancellationToken)
  {
    if (plan.Target.Kind != EndpointKind.ImageFile || plan.SourceOffsetBytes <= 0L)
      return;
    Stream replayStream = await streamFactory.OpenHashReplayAsync(plan, cancellationToken).ConfigureAwait(false);
    if (replayStream == null)
      return;
    try
    {
      session.AddLogEntry(new CopyLogEntry(DateTimeOffset.UtcNow, $"Replaying {plan.SourceOffsetBytes:N0} committed target bytes into hash state..."));
      long replayedBytes = 0;
      Stopwatch replayStopwatch = Stopwatch.StartNew();
      byte[] buffer = new byte[1048576 /*0x100000*/];
      CopyEngine.ReportReplayProgress(progress, plan.Source, 0L, plan.SourceOffsetBytes, totalBytes, TimeSpan.Zero, true);
      while (replayedBytes < plan.SourceOffsetBytes)
      {
        int length = await replayStream.ReadAsync(buffer.AsMemory<byte>(0, (int) Math.Min((long) buffer.Length, plan.SourceOffsetBytes - replayedBytes)), cancellationToken).ConfigureAwait(false);
        if (length == 0)
          throw new EndOfStreamException("Committed target data ended before hash replay completed.");
        hashingSession.AppendReplayedCommittedBytes((ReadOnlySpan<byte>) buffer.AsSpan<byte>(0, length));
        replayedBytes += (long) length;
        CopyEngine.ReportReplayProgress(progress, plan.Source, replayedBytes, plan.SourceOffsetBytes, totalBytes, replayStopwatch.Elapsed);
      }
      session.AddLogEntry(new CopyLogEntry(DateTimeOffset.UtcNow, "Hash replay complete."));
      replayStopwatch = (Stopwatch) null;
      buffer = (byte[]) null;
    }
    finally
    {
      await replayStream.DisposeAsync().ConfigureAwait(false);
    }
  }

  private static async Task<int> ReadChunkAsync(
    ICopyExecutionSession session,
    CopyEndpoint source,
    Stream stream,
    byte[] buffer,
    int requestedLength,
    long absoluteOffset,
    CancellationToken cancellationToken)
  {
    int totalRead;
    int read;
    for (totalRead = 0; totalRead < requestedLength; totalRead += read)
    {
      try
      {
        read = await stream.ReadAsync(buffer.AsMemory<byte>(totalRead, requestedLength - totalRead), cancellationToken).ConfigureAwait(false);
      }
      catch (IOException ex) when (source.Kind == EndpointKind.PhysicalDrive && !CopyEngine.IsDeviceRemoved(ex))
      {
        return await CopyEngine.RecoverPhysicalBlockAsync(session, stream, buffer, requestedLength, absoluteOffset, cancellationToken).ConfigureAwait(false);
      }
      if (read == 0)
      {
        if (source.Kind == EndpointKind.PhysicalDrive)
          return await CopyEngine.RecoverPhysicalBlockAsync(session, stream, buffer, requestedLength, absoluteOffset, cancellationToken).ConfigureAwait(false);
        break;
      }
    }
    return totalRead;
  }

  private static async Task<int> RecoverPhysicalBlockAsync(
    ICopyExecutionSession session,
    Stream stream,
    byte[] buffer,
    int requestedLength,
    long blockStartOffset,
    CancellationToken cancellationToken)
  {
    if (!stream.CanSeek)
    {
      Array.Clear((Array) buffer, 0, requestedLength);
      session.AddLogEntry(new CopyLogEntry(DateTimeOffset.UtcNow, $"Error: bad block at {blockStartOffset:N0}, switching to 4K block size..."));
      session.AddLogEntry(new CopyLogEntry(DateTimeOffset.UtcNow, "    Unable to seek for 4K recovery; zero-filled the entire block."));
      return requestedLength;
    }
    session.AddLogEntry(new CopyLogEntry(DateTimeOffset.UtcNow, $"Error: bad block at {blockStartOffset:N0}, switching to 4K block size..."));
    Array.Clear((Array) buffer, 0, requestedLength);
    List<long> failedOffsets = new List<long>();
    for (int offset = 0; offset < requestedLength; offset += 4096 /*0x1000*/)
    {
      cancellationToken.ThrowIfCancellationRequested();
      int chunkLength = Math.Min(4096 /*0x1000*/, requestedLength - offset);
      long subBlockOffset = blockStartOffset + (long) offset;
      stream.Seek(subBlockOffset, SeekOrigin.Begin);
      if (!await CopyEngine.TryReadExactlyAsync(stream, buffer.AsMemory<byte>(offset, chunkLength), cancellationToken).ConfigureAwait(false))
      {
        Array.Clear((Array) buffer, offset, chunkLength);
        failedOffsets.Add(subBlockOffset);
      }
    }
    stream.Seek(blockStartOffset + (long) requestedLength, SeekOrigin.Begin);
    foreach (long num in failedOffsets)
      session.AddLogEntry(new CopyLogEntry(DateTimeOffset.UtcNow, $"    Bad 4K block at {num:N0}"));
    return requestedLength;
  }

  private static async Task<bool> TryReadExactlyAsync(
    Stream stream,
    Memory<byte> destination,
    CancellationToken cancellationToken)
  {
    int totalRead = 0;
    while (totalRead < destination.Length)
    {
      try
      {
        Stream stream1 = stream;
        ref Memory<byte> local = ref destination;
        int start = totalRead;
        Memory<byte> buffer = local.Slice(start, local.Length - start);
        CancellationToken cancellationToken1 = cancellationToken;
        int num = await stream1.ReadAsync(buffer, cancellationToken1).ConfigureAwait(false);
        if (num == 0)
          return false;
        totalRead += num;
      }
      catch (IOException ex)
      {
        return false;
      }
    }
    return true;
  }

  private static bool IsDeviceRemoved(IOException exception)
  {
    bool flag;
    switch (exception.HResult & (int) ushort.MaxValue)
    {
      case 2:
      case 55:
        flag = true;
        break;
      default:
        flag = false;
        break;
    }
    return flag;
  }

  private static CopyCompletionInfo CreateCompletionInfo(
    CopyCompletionStatus status,
    DateTimeOffset startedUtc,
    DateTimeOffset stoppedUtc,
    long bytesCompleted,
    long totalBytes,
    TimeSpan activeElapsed,
    TimeSpan pausedElapsed,
    CopyHashSummary? hashSummary)
  {
    TimeSpan WallClockElapsed = stoppedUtc - startedUtc;
    TimeSpan PausedElapsed = pausedElapsed < TimeSpan.Zero ? TimeSpan.Zero : pausedElapsed;
    double AverageBytesPerSecond = activeElapsed.TotalSeconds > 0.0 ? (double) bytesCompleted / activeElapsed.TotalSeconds : 0.0;
    double EffectiveBytesPerSecond = WallClockElapsed.TotalSeconds > 0.0 ? (double) bytesCompleted / WallClockElapsed.TotalSeconds : 0.0;
    return new CopyCompletionInfo(status, startedUtc, stoppedUtc, WallClockElapsed, activeElapsed, PausedElapsed, bytesCompleted, totalBytes, AverageBytesPerSecond, EffectiveBytesPerSecond, hashSummary);
  }

  private static void ReportProgress(
    IProgress<CopyProgress> progress,
    CopyEndpoint source,
    long overallBytesCompleted,
    long totalBytes,
    long phaseBytesCompleted,
    TimeSpan elapsed,
    string? statusTextOverride = null,
    bool resetSpeedWindow = false,
    bool isHashReplay = false,
    TimeSpan? estimatedRemainingOverride = null)
  {
    double BytesPerSecond = elapsed.TotalSeconds > 0.0 ? (double) phaseBytesCompleted / elapsed.TotalSeconds : 0.0;
    long num = Math.Max(0L, totalBytes - overallBytesCompleted);
    TimeSpan? EstimatedRemaining = estimatedRemainingOverride;
    if (!EstimatedRemaining.HasValue && BytesPerSecond > 0.0 && num > 0L)
      EstimatedRemaining = new TimeSpan?(TimeSpan.FromSeconds((double) num / BytesPerSecond));
    long? CurrentSector = new long?();
    if (source.Identity.SectorSize > 0)
      CurrentSector = new long?(overallBytesCompleted / (long) source.Identity.SectorSize);
    progress.Report(new CopyProgress(overallBytesCompleted, totalBytes, BytesPerSecond, statusTextOverride ?? $"Copied {CopyEngine.FormatSize(overallBytesCompleted)} of {CopyEngine.FormatSize(totalBytes)}", elapsed, EstimatedRemaining, CurrentSector, phaseBytesCompleted, resetSpeedWindow, isHashReplay));
  }

  private static void ReportReplayProgress(
    IProgress<CopyProgress> progress,
    CopyEndpoint source,
    long replayedBytes,
    long replayTargetBytes,
    long totalBytes,
    TimeSpan elapsed,
    bool resetSpeedWindow = false)
  {
    double num = elapsed.TotalSeconds > 0.0 ? (double) replayedBytes / elapsed.TotalSeconds : 0.0;
    TimeSpan? estimatedRemainingOverride = new TimeSpan?();
    if (num > 0.0 && replayedBytes < replayTargetBytes)
      estimatedRemainingOverride = new TimeSpan?(TimeSpan.FromSeconds((double) (replayTargetBytes - replayedBytes) / num));
    CopyEngine.ReportProgress(progress, source, replayedBytes, totalBytes, replayedBytes, elapsed, $"Replaying hashes: {CopyEngine.FormatSize(replayedBytes)} of {CopyEngine.FormatSize(replayTargetBytes)}", resetSpeedWindow, true, estimatedRemainingOverride);
  }

  private static string FormatSize(long bytes)
  {
    string[] strArray = new string[5]
    {
      "B",
      "KB",
      "MB",
      "GB",
      "TB"
    };
    double num = (double) bytes;
    int index;
    for (index = 0; num >= 1024.0 && index < strArray.Length - 1; ++index)
      num /= 1024.0;
    return $"{num:0.0} {strArray[index]}";
  }
}
