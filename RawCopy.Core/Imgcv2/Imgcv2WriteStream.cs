// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.Imgcv2.Imgcv2WriteStream
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

using K4os.Compression.LZ4;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace RawCopy.Core.Imgcv2;

public sealed class Imgcv2WriteStream : Stream
{
  private const string FormatName = "imgcv2";
  private readonly Stream baseStream;
  private readonly CopyPlan plan;
  private readonly long totalBytes;
  private readonly DateTimeOffset startedUtc;
  private readonly Guid sessionId;
  private readonly Guid acquisitionId;
  private readonly SemaphoreSlim appendGate = new SemaphoreSlim(1, 1);
  private readonly object logSync = new object();
  private readonly List<string> allLogLines = new List<string>();
  private readonly List<string> pendingLogLines = new List<string>();
  private readonly byte[] blockBuffer;
  private readonly JsonSerializerOptions jsonOptions = new JsonSerializerOptions()
  {
    WriteIndented = false
  };
  private int bufferedBytes;
  private long logicalBlockIndex;
  private long nextRecordSequenceNumber;
  private bool completed;
  private bool disposed;
  private long storedPayloadBytes;
  private long zeroBlockCount;
  private long fillFFBlockCount;
  private long rawBlockCount;
  private long lz4BlockCount;
  private long headerMetadataLength;
  private long firstAppendRecordOffset;
  private long latestCheckpointRecordOffset;
  private long latestCommittedSourceOffsetBytes;
  private long latestCommittedTargetLogicalOffsetBytes;
  private long latestCommittedLogicalBlockIndex;
  private long latestCommittedFileAppendOffset;
  private long latestCheckpointLogicalBlockIndex;
  private readonly long sourceStartOffsetBytes;
  private readonly long targetStartOffsetBytes;
  private long persistedActiveElapsedMilliseconds;
  private Func<CopyTimingSnapshot>? timingSnapshotProvider;
  private Imgcv2ContainerState currentState;
  private string currentJobTag = string.Empty;
  private string currentJobNotes = string.Empty;
  private long latestJobContextRecordOffset;
  private long latestJobContextRevision;
  private bool annotationAmendmentsPresent;

  private Imgcv2WriteStream(
    Stream baseStream,
    CopyPlan plan,
    long totalBytes,
    DateTimeOffset startedUtc,
    Guid sessionId,
    Guid acquisitionId,
    long sourceStartOffsetBytes,
    long targetStartOffsetBytes)
  {
    this.baseStream = baseStream;
    this.plan = plan;
    this.totalBytes = totalBytes;
    this.startedUtc = startedUtc;
    this.sessionId = sessionId;
    this.acquisitionId = acquisitionId;
    this.sourceStartOffsetBytes = sourceStartOffsetBytes;
    this.targetStartOffsetBytes = targetStartOffsetBytes;
    this.currentState = Imgcv2ContainerState.Writing;
    this.blockBuffer = GC.AllocateUninitializedArray<byte>(16777216 /*0x01000000*/);
  }

  public override bool CanRead => false;

  public override bool CanSeek => false;

  public override bool CanWrite => true;

  public override long Length => throw new NotSupportedException();

  public override long Position
  {
    get => throw new NotSupportedException();
    set => throw new NotSupportedException();
  }

  public static async Task<Imgcv2WriteStream> CreateAsync(
    Stream baseStream,
    CopyPlan plan,
    long totalBytes,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    Imgcv2WriteStream writer = new Imgcv2WriteStream(baseStream, plan, totalBytes, DateTimeOffset.UtcNow, Guid.NewGuid(), Guid.NewGuid(), plan.SourceOffsetBytes, plan.TargetOffsetBytes);
    await writer.InitializeAsync(cancellationToken).ConfigureAwait(false);
    Imgcv2WriteStream async = writer;
    writer = (Imgcv2WriteStream) null;
    return async;
  }

  public static async Task<Imgcv2WriteStream> ResumeAsync(
    Stream baseStream,
    CopyPlan plan,
    long totalBytes,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    Imgcv2ResumableFixedHeader header = await Imgcv2Serializer.ReadResumableFixedHeaderAsync(baseStream, cancellationToken).ConfigureAwait(false);
    if (header.CurrentState == Imgcv2ContainerState.Completed)
      throw new InvalidOperationException("Completed imgcv2 images cannot be resumed.");
    if (header.LatestCheckpointRecordOffset <= 0L)
      throw new InvalidOperationException("imgcv2 image does not contain a resumable checkpoint.");
    baseStream.Seek(header.LatestCheckpointRecordOffset, SeekOrigin.Begin);
    if ((await Imgcv2Serializer.ReadCommonRecordHeaderAsync(baseStream, cancellationToken).ConfigureAwait(false)).RecordType != Imgcv2RecordType.Checkpoint)
      throw new InvalidDataException("imgcv2 latest checkpoint pointer is invalid.");
    Imgcv2CheckpointRecord checkpoint = await Imgcv2Serializer.ReadCheckpointRecordAsync(baseStream, cancellationToken).ConfigureAwait(false);
    Imgcv2WriteStream.ScanState scanState = await Imgcv2WriteStream.ScanCommittedStateAsync(baseStream, header, checkpoint.NextAppendFileOffsetBytes, cancellationToken).ConfigureAwait(false);
    baseStream.SetLength(checkpoint.NextAppendFileOffsetBytes);
    baseStream.Seek(checkpoint.NextAppendFileOffsetBytes, SeekOrigin.Begin);
    Imgcv2WriteStream writer = new Imgcv2WriteStream(baseStream, plan, totalBytes, DateTimeOffset.FromUnixTimeMilliseconds(header.SessionStartUnixMilliseconds), header.SessionId, header.AcquisitionId, header.SourceStartOffsetBytes, header.TargetStartOffsetBytes)
    {
      headerMetadataLength = header.HeaderMetadataLength,
      firstAppendRecordOffset = header.FirstAppendRecordOffset,
      latestCheckpointRecordOffset = header.LatestCheckpointRecordOffset,
      latestCommittedSourceOffsetBytes = checkpoint.CommittedSourceOffsetBytes,
      latestCommittedTargetLogicalOffsetBytes = checkpoint.CommittedTargetLogicalOffsetBytes,
      latestCommittedLogicalBlockIndex = checkpoint.NextLogicalBlockIndex,
      latestCommittedFileAppendOffset = checkpoint.NextAppendFileOffsetBytes,
      latestCheckpointLogicalBlockIndex = checkpoint.NextLogicalBlockIndex,
      logicalBlockIndex = checkpoint.NextLogicalBlockIndex,
      nextRecordSequenceNumber = scanState.NextSequenceNumber,
      zeroBlockCount = scanState.ZeroBlockCount,
      fillFFBlockCount = scanState.FillFFBlockCount,
      rawBlockCount = scanState.RawBlockCount,
      lz4BlockCount = scanState.Lz4BlockCount,
      storedPayloadBytes = scanState.StoredPayloadBytes,
      persistedActiveElapsedMilliseconds = checkpoint.ActiveCopyElapsedMilliseconds,
      currentJobTag = scanState.CurrentJobTag,
      currentJobNotes = scanState.CurrentJobNotes,
      latestJobContextRecordOffset = scanState.LatestJobContextRecordOffset,
      latestJobContextRevision = scanState.LatestJobContextRevision,
      annotationAmendmentsPresent = scanState.AnnotationAmendmentsPresent
    };
    writer.allLogLines.AddRange((IEnumerable<string>) scanState.LogLines);
    await writer.AppendSessionEventAsync(Imgcv2SessionEventType.Resumed, Imgcv2ContainerState.Writing, checkpoint.CommittedSourceOffsetBytes, checkpoint.CommittedTargetLogicalOffsetBytes, (CopyCompletionInfo) null, new DateTimeOffset?(DateTimeOffset.UtcNow), cancellationToken).ConfigureAwait(false);
    await writer.ApplyStagedJobContextChangesAsync(cancellationToken).ConfigureAwait(false);
    await writer.PatchHeaderAsync(Imgcv2ContainerState.Writing, 0L, cancellationToken).ConfigureAwait(false);
    Imgcv2WriteStream imgcv2WriteStream = writer;
    header = (Imgcv2ResumableFixedHeader) null;
    checkpoint = (Imgcv2CheckpointRecord) null;
    writer = (Imgcv2WriteStream) null;
    return imgcv2WriteStream;
  }

  public void SetTimingSnapshotProvider(Func<CopyTimingSnapshot> provider)
  {
    this.timingSnapshotProvider = provider;
  }

  public void AddLogEntry(CopyLogEntry entry)
  {
    string str = $"{entry.TimestampUtc:yyyy-MM-dd HH:mm:ss zzz}   {entry.Message}";
    lock (this.logSync)
    {
      this.pendingLogLines.Add(str);
      this.allLogLines.Add(str);
    }
  }

  public async Task ApplyJobContextChangeAsync(
    JobContextChangeRequest request,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    this.ThrowIfDisposed();
    if (this.completed)
      throw new InvalidOperationException("Completed imgcv2 sessions cannot accept live job-context updates.");
    await this.appendGate.WaitAsync(cancellationToken).ConfigureAwait(false);
    try
    {
      Imgcv2ContainerState stateAtCommit = request.StateAtCommit == Imgcv2ContainerState.Unknown ? this.currentState : request.StateAtCommit;
      await this.AppendJobContextRecordAsync(request.TimestampUtc, request.Tag ?? string.Empty, request.Notes ?? string.Empty, request.ImportedFromPreStart, request.IsPostCompletionAnnotation, stateAtCommit, this.latestCommittedSourceOffsetBytes, this.latestCommittedTargetLogicalOffsetBytes, cancellationToken).ConfigureAwait(false);
    }
    finally
    {
      this.appendGate.Release();
    }
  }

  public async Task RecordExternalSessionEventAsync(
    DateTimeOffset timestampUtc,
    Imgcv2SessionEventType eventType,
    long sourceOffsetBytes,
    long targetLogicalOffsetBytes,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    this.ThrowIfDisposed();
    if (this.completed)
      return;
    await this.appendGate.WaitAsync(cancellationToken).ConfigureAwait(false);
    try
    {
      await this.AppendSessionEventAsync(eventType, this.currentState, sourceOffsetBytes, targetLogicalOffsetBytes, (CopyCompletionInfo) null, new DateTimeOffset?(timestampUtc), cancellationToken).ConfigureAwait(false);
    }
    finally
    {
      this.appendGate.Release();
    }
  }

  public async Task FinalizeAsync(
    CopyCompletionInfo completion,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    this.ThrowIfDisposed();
    if (this.completed)
      return;
    await this.appendGate.WaitAsync(cancellationToken).ConfigureAwait(false);
    try
    {
      ConfiguredTaskAwaitable configuredTaskAwaitable = this.FlushPendingBlockAsync(cancellationToken).ConfigureAwait(false);
      await configuredTaskAwaitable;
      configuredTaskAwaitable = this.AppendPendingLogChunkAsync(cancellationToken).ConfigureAwait(false);
      await configuredTaskAwaitable;
      if (completion.Status == CopyCompletionStatus.Stopped)
      {
        this.currentState = Imgcv2ContainerState.StoppedResumable;
        configuredTaskAwaitable = this.AppendCheckpointAsync(Imgcv2ContainerState.StoppedResumable, completion, cancellationToken).ConfigureAwait(false);
        await configuredTaskAwaitable;
        configuredTaskAwaitable = this.AppendSessionEventAsync(Imgcv2SessionEventType.StoppedResumable, Imgcv2ContainerState.StoppedResumable, this.latestCommittedSourceOffsetBytes, this.latestCommittedTargetLogicalOffsetBytes, completion, new DateTimeOffset?(completion.StoppedUtc), cancellationToken).ConfigureAwait(false);
        await configuredTaskAwaitable;
        configuredTaskAwaitable = this.baseStream.FlushAsync(cancellationToken).ConfigureAwait(false);
        await configuredTaskAwaitable;
        configuredTaskAwaitable = this.PatchHeaderAsync(Imgcv2ContainerState.StoppedResumable, 0L, cancellationToken).ConfigureAwait(false);
        await configuredTaskAwaitable;
        this.completed = true;
      }
      else
      {
        this.currentState = Imgcv2ContainerState.Completed;
        configuredTaskAwaitable = this.AppendSessionEventAsync(Imgcv2SessionEventType.Completed, Imgcv2ContainerState.Completed, this.latestCommittedSourceOffsetBytes, this.latestCommittedTargetLogicalOffsetBytes, completion, new DateTimeOffset?(completion.StoppedUtc), cancellationToken).ConfigureAwait(false);
        await configuredTaskAwaitable;
        long footerMetadataOffset = this.baseStream.Position;
        long FooterMetadataLength = await Imgcv2Serializer.WriteMetadataContainerAsync(this.baseStream, this.BuildFooterMetadata(completion), cancellationToken).ConfigureAwait(false);
        Imgcv2FooterFlags Flags = Imgcv2FooterFlags.FooterMetadataPresent | Imgcv2FooterFlags.LogPresent;
        if (this.latestJobContextRecordOffset > 0L)
          Flags |= Imgcv2FooterFlags.JobContextCurrentPresent;
        if ((object) completion.HashSummary != null)
          Flags |= Imgcv2FooterFlags.HashSummaryPresent;
        if (this.annotationAmendmentsPresent)
          Flags |= Imgcv2FooterFlags.AnnotationAmendmentsPresent;
        Imgcv2CompletionFooterTrailer trailer = new Imgcv2CompletionFooterTrailer(Imgcv2ContainerState.Completed, Flags, completion.StoppedUtc.ToUnixTimeMilliseconds(), this.GetTotalWallClockElapsedMilliseconds(completion.StoppedUtc), this.GetTotalActiveElapsedMilliseconds(completion), this.GetTotalPausedElapsedMilliseconds(completion), checked ((long) Math.Round(this.GetAverageBytesPerSecond(completion))), checked ((long) Math.Round(this.GetEffectiveBytesPerSecond(completion))), footerMetadataOffset, FooterMetadataLength, this.latestCommittedLogicalBlockIndex, this.zeroBlockCount, this.fillFFBlockCount, this.rawBlockCount, this.lz4BlockCount);
        long completionFooterOffset = this.baseStream.Position;
        configuredTaskAwaitable = Imgcv2Serializer.WriteCompletionFooterTrailerAsync(this.baseStream, trailer, cancellationToken).ConfigureAwait(false);
        await configuredTaskAwaitable;
        configuredTaskAwaitable = this.baseStream.FlushAsync(cancellationToken).ConfigureAwait(false);
        await configuredTaskAwaitable;
        this.completed = true;
        this.latestCommittedFileAppendOffset = footerMetadataOffset;
        configuredTaskAwaitable = this.PatchHeaderAsync(Imgcv2ContainerState.Completed, completionFooterOffset, cancellationToken).ConfigureAwait(false);
        await configuredTaskAwaitable;
      }
    }
    finally
    {
      this.appendGate.Release();
    }
  }

  public override async ValueTask DisposeAsync()
  {
    if (this.disposed)
      return;
    this.disposed = true;
    ValueTask valueTask = this.baseStream.DisposeAsync();
    await valueTask.ConfigureAwait(false);
    valueTask = base.DisposeAsync();
    await valueTask.ConfigureAwait(false);
  }

  public override void Flush()
  {
    this.ThrowIfDisposed();
    this.baseStream.Flush();
  }

  public override Task FlushAsync(CancellationToken cancellationToken)
  {
    this.ThrowIfDisposed();
    return this.baseStream.FlushAsync(cancellationToken);
  }

  public override int Read(byte[] buffer, int offset, int count)
  {
    throw new NotSupportedException();
  }

  public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

  public override void SetLength(long value) => throw new NotSupportedException();

  public override void Write(byte[] buffer, int offset, int count)
  {
    this.ThrowIfDisposed();
    this.Write((ReadOnlySpan<byte>) buffer.AsSpan<byte>(offset, count));
  }

  public override void Write(ReadOnlySpan<byte> buffer)
  {
    this.ThrowIfDisposed();
    ReadOnlySpan<byte> readOnlySpan = buffer;
    while (!readOnlySpan.IsEmpty)
    {
      int length = Math.Min(this.blockBuffer.Length - this.bufferedBytes, readOnlySpan.Length);
      readOnlySpan.Slice(0, length).CopyTo(this.blockBuffer.AsSpan<byte>(this.bufferedBytes, length));
      this.bufferedBytes += length;
      ref ReadOnlySpan<byte> local = ref readOnlySpan;
      int start = length;
      readOnlySpan = local.Slice(start, local.Length - start);
      if (this.bufferedBytes == this.blockBuffer.Length)
      {
        this.WriteCommittedBlockAsync((ReadOnlyMemory<byte>) this.blockBuffer.AsMemory<byte>(0, this.bufferedBytes), CancellationToken.None).GetAwaiter().GetResult();
        this.bufferedBytes = 0;
      }
    }
  }

  public override async ValueTask WriteAsync(
    ReadOnlyMemory<byte> buffer,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    this.ThrowIfDisposed();
    ReadOnlyMemory<byte> remaining = buffer;
    while (!remaining.IsEmpty)
    {
      int length = Math.Min(this.blockBuffer.Length - this.bufferedBytes, remaining.Length);
      remaining.Slice(0, length).Span.CopyTo(this.blockBuffer.AsSpan<byte>(this.bufferedBytes, length));
      this.bufferedBytes += length;
      ref ReadOnlyMemory<byte> local = ref remaining;
      int start = length;
      remaining = local.Slice(start, local.Length - start);
      if (this.bufferedBytes == this.blockBuffer.Length)
      {
        await this.WriteCommittedBlockAsync((ReadOnlyMemory<byte>) this.blockBuffer.AsMemory<byte>(0, this.bufferedBytes), cancellationToken).ConfigureAwait(false);
        this.bufferedBytes = 0;
      }
    }
    remaining = new ReadOnlyMemory<byte>();
  }

  private async Task InitializeAsync(CancellationToken cancellationToken)
  {
    int headerMetadataOffset = 208 /*0xD0*/;
    Imgcv2MetadataContainer headerMetadata = this.BuildHeaderMetadata();
    this.headerMetadataLength = await Imgcv2Serializer.WriteMetadataContainerAsync(Stream.Null, headerMetadata, cancellationToken).ConfigureAwait(false);
    this.firstAppendRecordOffset = (long) headerMetadataOffset + this.headerMetadataLength;
    this.latestCommittedFileAppendOffset = this.firstAppendRecordOffset;
    this.baseStream.Seek(0L, SeekOrigin.Begin);
    await Imgcv2Serializer.WriteResumableFixedHeaderAsync(this.baseStream, this.BuildHeader(Imgcv2ContainerState.Writing, 0L), cancellationToken).ConfigureAwait(false);
    long num = await Imgcv2Serializer.WriteMetadataContainerAsync(this.baseStream, headerMetadata, cancellationToken).ConfigureAwait(false);
    this.latestCommittedFileAppendOffset = this.baseStream.Position;
    await this.AppendSessionEventAsync(Imgcv2SessionEventType.SessionStarted, Imgcv2ContainerState.Writing, this.sourceStartOffsetBytes, this.targetStartOffsetBytes, (CopyCompletionInfo) null, new DateTimeOffset?(this.startedUtc), cancellationToken).ConfigureAwait(false);
    await this.ApplyStagedJobContextChangesAsync(cancellationToken).ConfigureAwait(false);
    ConfiguredTaskAwaitable configuredTaskAwaitable = this.baseStream.FlushAsync(cancellationToken).ConfigureAwait(false);
    await configuredTaskAwaitable;
    configuredTaskAwaitable = this.PatchHeaderAsync(Imgcv2ContainerState.Writing, 0L, cancellationToken).ConfigureAwait(false);
    await configuredTaskAwaitable;
    headerMetadata = (Imgcv2MetadataContainer) null;
  }

  private Imgcv2ResumableFixedHeader BuildHeader(
    Imgcv2ContainerState state,
    long completionFooterOffset)
  {
    return new Imgcv2ResumableFixedHeader(this.BuildEndpointFlags(), state, 16777216 /*0x01000000*/, Imgcv2CompressionAlgorithm.Lz4, (ushort) 128 /*0x80*/, (ushort) 128 /*0x80*/, (ushort) 100, (ushort) 5, this.totalBytes, (this.totalBytes + 16777216L /*0x01000000*/ - 1L) / 16777216L /*0x01000000*/, this.startedUtc.ToUnixTimeMilliseconds(), this.sessionId, 208L /*0xD0*/, this.headerMetadataLength, this.firstAppendRecordOffset, this.latestCheckpointRecordOffset, this.latestCommittedSourceOffsetBytes, this.latestCommittedTargetLogicalOffsetBytes, this.latestCommittedLogicalBlockIndex, this.latestCommittedFileAppendOffset, completionFooterOffset, this.plan.Source.Identity.SectorSize > 0 ? checked ((uint) this.plan.Source.Identity.SectorSize) : 0U, this.plan.Target.Identity.SectorSize > 0 ? checked ((uint) this.plan.Target.Identity.SectorSize) : 0U, this.sourceStartOffsetBytes, this.targetStartOffsetBytes, this.acquisitionId, this.latestJobContextRecordOffset, this.latestJobContextRevision)
    {
      FormatMajorVersion = 2,
      FormatMinorVersion = 2
    };
  }

  private Imgcv2HeaderFlags BuildEndpointFlags()
  {
    Imgcv2HeaderFlags imgcv2HeaderFlags = Imgcv2HeaderFlags.Resumable | Imgcv2HeaderFlags.HeaderPatched | Imgcv2HeaderFlags.JobContextSupported | Imgcv2HeaderFlags.AnnotationAmendmentsSupported | Imgcv2HeaderFlags.HashReady;
    if (this.plan.Source.Kind == EndpointKind.PhysicalDrive)
      imgcv2HeaderFlags |= Imgcv2HeaderFlags.SourceWasPhysicalDrive;
    if (this.plan.Target.Kind == EndpointKind.PhysicalDrive)
      imgcv2HeaderFlags |= Imgcv2HeaderFlags.TargetWasPhysicalDrive;
    return imgcv2HeaderFlags;
  }

  private Imgcv2MetadataContainer BuildHeaderMetadata()
  {
    List<Imgcv2MetadataSection> Sections = new List<Imgcv2MetadataSection>()
    {
      Imgcv2Serializer.CreateJsonSection(Imgcv2SectionType.SourceInfo, JsonSerializer.Serialize<object>(this.BuildEndpointMetadata(this.plan.Source), this.jsonOptions)),
      Imgcv2Serializer.CreateJsonSection(Imgcv2SectionType.IntendedTargetInfo, JsonSerializer.Serialize<object>(this.BuildEndpointMetadata(this.plan.Target), this.jsonOptions)),
      Imgcv2Serializer.CreateJsonSection(Imgcv2SectionType.WriterInfo, JsonSerializer.Serialize<object>(this.BuildWriterInfo(), this.jsonOptions)),
      Imgcv2Serializer.CreateJsonSection(Imgcv2SectionType.SessionInfo, JsonSerializer.Serialize(new
      {
        sessionGuid = this.sessionId,
        acquisitionGuid = this.acquisitionId,
        startedUtc = this.startedUtc,
        startedUnixMs = this.startedUtc.ToUnixTimeMilliseconds(),
        state = Imgcv2ContainerState.Writing.ToString(),
        sourceStartOffsetBytes = this.sourceStartOffsetBytes,
        targetStartOffsetBytes = this.targetStartOffsetBytes
      }, this.jsonOptions)),
      Imgcv2Serializer.CreateJsonSection(Imgcv2SectionType.CompatibilityInfo, JsonSerializer.Serialize<object>(this.BuildCompatibilityInfo(), this.jsonOptions)),
      Imgcv2Serializer.CreateJsonSection(Imgcv2SectionType.HashPolicy, JsonSerializer.Serialize<object>(this.BuildHashPolicy(), this.jsonOptions))
    };
    if (this.latestJobContextRecordOffset > 0L || !string.IsNullOrWhiteSpace(this.currentJobTag) || !string.IsNullOrWhiteSpace(this.currentJobNotes))
      Sections.Add(Imgcv2Serializer.CreateJsonSection(Imgcv2SectionType.JobContextCurrent, JsonSerializer.Serialize<object>(this.BuildCurrentJobContextSummary(), this.jsonOptions)));
    return new Imgcv2MetadataContainer((IReadOnlyList<Imgcv2MetadataSection>) Sections);
  }

  private Imgcv2MetadataContainer BuildFooterMetadata(CopyCompletionInfo completion)
  {
    string text;
    lock (this.logSync)
      text = string.Join(Environment.NewLine, (IEnumerable<string>) this.allLogLines);
    double num = this.storedPayloadBytes > 0L ? (double) this.totalBytes / (double) this.storedPayloadBytes : 0.0;
    List<Imgcv2MetadataSection> Sections = new List<Imgcv2MetadataSection>()
    {
      Imgcv2Serializer.CreateJsonSection(Imgcv2SectionType.SourceInfo, JsonSerializer.Serialize<object>(this.BuildEndpointMetadata(this.plan.Source), this.jsonOptions)),
      Imgcv2Serializer.CreateJsonSection(Imgcv2SectionType.IntendedTargetInfo, JsonSerializer.Serialize<object>(this.BuildEndpointMetadata(this.plan.Target), this.jsonOptions)),
      Imgcv2Serializer.CreateJsonSection(Imgcv2SectionType.FinalTargetInfo, JsonSerializer.Serialize<object>(this.BuildEndpointMetadata(this.plan.Target), this.jsonOptions)),
      Imgcv2Serializer.CreateJsonSection(Imgcv2SectionType.WriterInfo, JsonSerializer.Serialize<object>(this.BuildWriterInfo(), this.jsonOptions)),
      Imgcv2Serializer.CreateJsonSection(Imgcv2SectionType.SessionSummary, JsonSerializer.Serialize(new
      {
        sessionGuid = this.sessionId,
        acquisitionGuid = this.acquisitionId,
        startedUtc = this.startedUtc,
        stoppedUtc = completion.StoppedUtc,
        wallClockElapsedMs = this.GetTotalWallClockElapsedMilliseconds(completion.StoppedUtc),
        activeCopyElapsedMs = this.GetTotalActiveElapsedMilliseconds(completion),
        pausedElapsedMs = this.GetTotalPausedElapsedMilliseconds(completion),
        averageBytesPerSecond = this.GetAverageBytesPerSecond(completion),
        effectiveBytesPerSecond = this.GetEffectiveBytesPerSecond(completion),
        finalStatus = completion.Status.ToString(),
        sourceStartOffsetBytes = this.sourceStartOffsetBytes,
        targetStartOffsetBytes = this.targetStartOffsetBytes
      }, this.jsonOptions)),
      Imgcv2Serializer.CreateJsonSection(Imgcv2SectionType.Statistics, JsonSerializer.Serialize(new
      {
        logicalImageSizeBytes = this.totalBytes,
        logicalBlockCount = this.latestCommittedLogicalBlockIndex,
        zeroBlockCount = this.zeroBlockCount,
        fillFFBlockCount = this.fillFFBlockCount,
        rawBlockCount = this.rawBlockCount,
        lz4BlockCount = this.lz4BlockCount,
        storedPayloadBytes = this.storedPayloadBytes,
        rawPayloadBytes = this.totalBytes,
        compressionRatio = num
      }, this.jsonOptions)),
      Imgcv2Serializer.CreateJsonSection(Imgcv2SectionType.CompatibilityInfo, JsonSerializer.Serialize<object>(this.BuildCompatibilityInfo(), this.jsonOptions)),
      Imgcv2Serializer.CreateTextSection(Imgcv2SectionType.LogText, text),
      Imgcv2Serializer.CreateJsonSection(Imgcv2SectionType.HashPolicy, JsonSerializer.Serialize<object>(this.BuildHashPolicy(), this.jsonOptions))
    };
    if ((object) completion.HashSummary != null)
      Sections.Add(Imgcv2Serializer.CreateJsonSection(Imgcv2SectionType.HashSummary, JsonSerializer.Serialize<object>(Imgcv2WriteStream.BuildHashSummary(completion.HashSummary), this.jsonOptions)));
    if (this.latestJobContextRecordOffset > 0L)
    {
      Sections.Add(Imgcv2Serializer.CreateJsonSection(Imgcv2SectionType.JobContextCurrent, JsonSerializer.Serialize<object>(this.BuildCurrentJobContextSummary(), this.jsonOptions)));
      Sections.Add(Imgcv2Serializer.CreateJsonSection(Imgcv2SectionType.JobContextSummary, JsonSerializer.Serialize(new
      {
        latestRevision = this.latestJobContextRevision,
        latestRecordOffset = this.latestJobContextRecordOffset,
        annotationAmendmentsPresent = this.annotationAmendmentsPresent
      }, this.jsonOptions)));
    }
    return new Imgcv2MetadataContainer((IReadOnlyList<Imgcv2MetadataSection>) Sections);
  }

  private object BuildEndpointMetadata(CopyEndpoint endpoint)
  {
    return (object) new
    {
      kind = endpoint.Kind.ToString(),
      path = endpoint.Path,
      displayName = endpoint.DetailedDisplayName,
      model = endpoint.Identity.Model,
      firmware = endpoint.Identity.Firmware,
      serialNumber = endpoint.Identity.SerialNumber,
      sizeBytes = endpoint.Identity.SizeBytes,
      sectorSize = endpoint.Identity.SectorSize,
      busType = endpoint.Identity.BusType,
      maximumTransferBytes = endpoint.Identity.MaximumTransferBytes,
      removable = endpoint.Identity.Removable,
      associatedVolumes = endpoint.AssociatedVolumes,
      storedFileSizeBytes = (endpoint.Kind == EndpointKind.ImageFile ? new long?(this.totalBytes) : new long?())
    };
  }

  private object BuildWriterInfo()
  {
    string productDisplayName = AppIdentity.ProductDisplayName;
    string productVersionShort = AppIdentity.ProductVersionShort;
    string str = $"{(ushort) 2}.{(ushort) 2}";
    return (object) new
    {
      applicationName = productDisplayName,
      applicationVersion = productVersionShort,
      formatName = "imgcv2",
      formatVersion = str,
      compressionAlgorithm = "LZ4",
      blockSizeBytes = 16777216 /*0x01000000*/,
      zeroPrecheckBytes = (ushort) 128 /*0x80*/,
      sampleSizeBytes = (ushort) 128 /*0x80*/,
      sampleCompressedThresholdBytes = (ushort) 100,
      compressionFallbackThresholdPercent = (ushort) 5
    };
  }

  private object BuildCurrentJobContextSummary()
  {
    return (object) new
    {
      latestRevision = this.latestJobContextRevision,
      latestRecordOffset = this.latestJobContextRecordOffset,
      currentTag = this.currentJobTag,
      currentNotes = this.currentJobNotes,
      annotationAmendmentsPresent = this.annotationAmendmentsPresent
    };
  }

  private object BuildCompatibilityInfo()
  {
    Imgcv2OptionalWorkflowFeatures workflowFeatures = Imgcv2OptionalWorkflowFeatures.JobContext | Imgcv2OptionalWorkflowFeatures.CompletedAnnotations;
    if (this.plan.HashAlgorithms != CopyHashAlgorithm.None)
      workflowFeatures |= Imgcv2OptionalWorkflowFeatures.Hashing;
    return (object) new
    {
      formatMajorVersion = (ushort) 2,
      formatMinorVersion = (ushort) 2,
      profileName = "2.2",
      requiredDecodeFeatures = Imgcv2RequiredDecodeFeatures.None.ToString(),
      optionalWorkflowFeatures = workflowFeatures.ToString()
    };
  }

  private object BuildHashPolicy()
  {
    return (object) new
    {
      enabled = (this.plan.HashAlgorithms != 0),
      algorithms = CopyHashingSession.FormatAlgorithms(this.plan.HashAlgorithms),
      mode = (this.plan.Kind == TransferKind.ReadOnly ? "ReadOnly" : "Acquisition"),
      coverage = "Committed logical acquisition bytes after recovery and zero-fill handling.",
      replayOnResumeSupported = (this.plan.Kind != TransferKind.ReadOnly)
    };
  }

  private static object BuildHashSummary(CopyHashSummary summary)
  {
    return (object) new
    {
      bytesHashed = summary.BytesHashed,
      replayedBytes = summary.ReplayedBytes,
      md5 = summary.Results.FirstOrDefault<CopyHashResult>((Func<CopyHashResult, bool>) (result => result.Algorithm == CopyHashAlgorithm.Md5))?.HexDigest,
      sha1 = summary.Results.FirstOrDefault<CopyHashResult>((Func<CopyHashResult, bool>) (result => result.Algorithm == CopyHashAlgorithm.Sha1))?.HexDigest,
      sha256 = summary.Results.FirstOrDefault<CopyHashResult>((Func<CopyHashResult, bool>) (result => result.Algorithm == CopyHashAlgorithm.Sha256))?.HexDigest,
      sha512 = summary.Results.FirstOrDefault<CopyHashResult>((Func<CopyHashResult, bool>) (result => result.Algorithm == CopyHashAlgorithm.Sha512))?.HexDigest
    };
  }

  private async Task FlushPendingBlockAsync(CancellationToken cancellationToken)
  {
    if (this.bufferedBytes <= 0)
      return;
    await this.WriteCommittedBlockCoreAsync((ReadOnlyMemory<byte>) this.blockBuffer.AsMemory<byte>(0, this.bufferedBytes), cancellationToken).ConfigureAwait(false);
    this.bufferedBytes = 0;
  }

  private async Task WriteCommittedBlockAsync(
    ReadOnlyMemory<byte> block,
    CancellationToken cancellationToken)
  {
    await this.appendGate.WaitAsync(cancellationToken).ConfigureAwait(false);
    try
    {
      await this.WriteCommittedBlockCoreAsync(block, cancellationToken).ConfigureAwait(false);
    }
    finally
    {
      this.appendGate.Release();
    }
  }

  private async Task WriteCommittedBlockCoreAsync(
    ReadOnlyMemory<byte> block,
    CancellationToken cancellationToken)
  {
    Imgcv2WriteStream imgcv2WriteStream1 = this;
    imgcv2WriteStream1.currentState = Imgcv2ContainerState.Writing;
    long sourceOffsetBytes = imgcv2WriteStream1.sourceStartOffsetBytes + imgcv2WriteStream1.logicalBlockIndex * 16777216L /*0x01000000*/;
    byte[] payload;
    Imgcv2BlockEncodingType encoding = imgcv2WriteStream1.SelectEncoding(block.Span, out payload);
    if (payload == null)
      payload = Array.Empty<byte>();
    Imgcv2ResumableBlockRecordHeader blockPayloadHeader = new Imgcv2ResumableBlockRecordHeader(encoding, encoding == Imgcv2BlockEncodingType.Lz4 ? Imgcv2CompressionAlgorithm.Lz4 : Imgcv2CompressionAlgorithm.None, imgcv2WriteStream1.logicalBlockIndex, sourceOffsetBytes, checked ((uint) block.Length), checked ((uint) payload.Length));
    int num1 = 64 /*0x40*/ + payload.Length;
    Stream baseStream = imgcv2WriteStream1.baseStream;
    long TotalRecordSize = (long) num1;
    Imgcv2WriteStream imgcv2WriteStream2 = imgcv2WriteStream1;
    long recordSequenceNumber = imgcv2WriteStream1.nextRecordSequenceNumber;
    long num2 = recordSequenceNumber + 1L;
    imgcv2WriteStream2.nextRecordSequenceNumber = num2;
    long RecordSequenceNumber = recordSequenceNumber;
    Imgcv2CommonRecordHeader header = new Imgcv2CommonRecordHeader(Imgcv2RecordType.Block, (ushort) 1, 0U, 32U /*0x20*/, TotalRecordSize, RecordSequenceNumber);
    CancellationToken cancellationToken1 = cancellationToken;
    ConfiguredTaskAwaitable configuredTaskAwaitable = Imgcv2Serializer.WriteCommonRecordHeaderAsync(baseStream, header, cancellationToken1).ConfigureAwait(false);
    await configuredTaskAwaitable;
    configuredTaskAwaitable = Imgcv2Serializer.WriteResumableBlockRecordPayloadHeaderAsync(imgcv2WriteStream1.baseStream, blockPayloadHeader, cancellationToken).ConfigureAwait(false);
    await configuredTaskAwaitable;
    if (payload.Length != 0)
    {
      await imgcv2WriteStream1.baseStream.WriteAsync((ReadOnlyMemory<byte>) payload, cancellationToken).ConfigureAwait(false);
      imgcv2WriteStream1.storedPayloadBytes += (long) payload.Length;
    }
    switch (encoding)
    {
      case Imgcv2BlockEncodingType.Raw:
        ++imgcv2WriteStream1.rawBlockCount;
        break;
      case Imgcv2BlockEncodingType.Zero:
        ++imgcv2WriteStream1.zeroBlockCount;
        break;
      case Imgcv2BlockEncodingType.FillFF:
        ++imgcv2WriteStream1.fillFFBlockCount;
        break;
      case Imgcv2BlockEncodingType.Lz4:
        ++imgcv2WriteStream1.lz4BlockCount;
        break;
    }
    imgcv2WriteStream1.latestCommittedSourceOffsetBytes = sourceOffsetBytes + (long) block.Length;
    imgcv2WriteStream1.latestCommittedTargetLogicalOffsetBytes = imgcv2WriteStream1.logicalBlockIndex * 16777216L /*0x01000000*/ + (long) block.Length;
    imgcv2WriteStream1.latestCommittedLogicalBlockIndex = imgcv2WriteStream1.logicalBlockIndex + 1L;
    ++imgcv2WriteStream1.logicalBlockIndex;
    configuredTaskAwaitable = imgcv2WriteStream1.AppendPendingLogChunkAsync(cancellationToken).ConfigureAwait(false);
    await configuredTaskAwaitable;
    if (!imgcv2WriteStream1.ShouldAppendProgressCheckpoint())
    {
      payload = (byte[]) null;
      blockPayloadHeader = (Imgcv2ResumableBlockRecordHeader) null;
    }
    else
    {
      configuredTaskAwaitable = imgcv2WriteStream1.AppendCheckpointAsync(Imgcv2ContainerState.Writing, (CopyCompletionInfo) null, cancellationToken).ConfigureAwait(false);
      await configuredTaskAwaitable;
      payload = (byte[]) null;
      blockPayloadHeader = (Imgcv2ResumableBlockRecordHeader) null;
    }
  }

  private async Task AppendPendingLogChunkAsync(CancellationToken cancellationToken)
  {
    Imgcv2WriteStream imgcv2WriteStream1 = this;
    string text;
    List<string> list;
    lock (imgcv2WriteStream1.logSync)
    {
      if (imgcv2WriteStream1.pendingLogLines.Count == 0)
      {
        text = (string) null;
        return;
      }
      list = imgcv2WriteStream1.pendingLogLines.ToList<string>();
      imgcv2WriteStream1.pendingLogLines.Clear();
    }
    if (list.Count == 0)
    {
      text = (string) null;
    }
    else
    {
      text = string.Join(Environment.NewLine, (IEnumerable<string>) list) + Environment.NewLine;
      int num1 = 32 /*0x20*/ + Imgcv2Constants.TextEncoding.GetBytes(text).Length;
      Stream baseStream = imgcv2WriteStream1.baseStream;
      long TotalRecordSize = (long) num1;
      Imgcv2WriteStream imgcv2WriteStream2 = imgcv2WriteStream1;
      long recordSequenceNumber = imgcv2WriteStream1.nextRecordSequenceNumber;
      long num2 = recordSequenceNumber + 1L;
      imgcv2WriteStream2.nextRecordSequenceNumber = num2;
      long RecordSequenceNumber = recordSequenceNumber;
      Imgcv2CommonRecordHeader header = new Imgcv2CommonRecordHeader(Imgcv2RecordType.LogChunk, (ushort) 1, 0U, 32U /*0x20*/, TotalRecordSize, RecordSequenceNumber);
      CancellationToken cancellationToken1 = cancellationToken;
      ConfiguredTaskAwaitable configuredTaskAwaitable = Imgcv2Serializer.WriteCommonRecordHeaderAsync(baseStream, header, cancellationToken1).ConfigureAwait(false);
      await configuredTaskAwaitable;
      configuredTaskAwaitable = Imgcv2Serializer.WriteLogChunkRecordAsync(imgcv2WriteStream1.baseStream, new Imgcv2LogChunkRecord(text), cancellationToken).ConfigureAwait(false);
      await configuredTaskAwaitable;
      text = (string) null;
    }
  }

  private async Task AppendCheckpointAsync(
    Imgcv2ContainerState state,
    CopyCompletionInfo? completion,
    CancellationToken cancellationToken)
  {
    Imgcv2WriteStream imgcv2WriteStream1 = this;
    imgcv2WriteStream1.latestCheckpointRecordOffset = imgcv2WriteStream1.baseStream.Position;
    (DateTimeOffset TimestampUtc, long num1, long PausedElapsedMilliseconds) = imgcv2WriteStream1.GetCumulativeTiming(completion);
    Imgcv2CheckpointRecord checkpoint = new Imgcv2CheckpointRecord(imgcv2WriteStream1.sessionId, TimestampUtc.ToUnixTimeMilliseconds(), state, imgcv2WriteStream1.latestCommittedLogicalBlockIndex, imgcv2WriteStream1.latestCommittedSourceOffsetBytes, imgcv2WriteStream1.latestCommittedTargetLogicalOffsetBytes, imgcv2WriteStream1.baseStream.Position + 32L /*0x20*/ + 96L /*0x60*/, num1, PausedElapsedMilliseconds, imgcv2WriteStream1.latestCommittedTargetLogicalOffsetBytes);
    int num2 = 128 /*0x80*/;
    Stream baseStream = imgcv2WriteStream1.baseStream;
    long TotalRecordSize = (long) num2;
    Imgcv2WriteStream imgcv2WriteStream2 = imgcv2WriteStream1;
    long recordSequenceNumber = imgcv2WriteStream1.nextRecordSequenceNumber;
    long num3 = recordSequenceNumber + 1L;
    imgcv2WriteStream2.nextRecordSequenceNumber = num3;
    long RecordSequenceNumber = recordSequenceNumber;
    Imgcv2CommonRecordHeader header = new Imgcv2CommonRecordHeader(Imgcv2RecordType.Checkpoint, (ushort) 1, 0U, 32U /*0x20*/, TotalRecordSize, RecordSequenceNumber);
    CancellationToken cancellationToken1 = cancellationToken;
    await Imgcv2Serializer.WriteCommonRecordHeaderAsync(baseStream, header, cancellationToken1).ConfigureAwait(false);
    ConfiguredTaskAwaitable configuredTaskAwaitable = Imgcv2Serializer.WriteCheckpointRecordAsync(imgcv2WriteStream1.baseStream, checkpoint, cancellationToken).ConfigureAwait(false);
    await configuredTaskAwaitable;
    configuredTaskAwaitable = imgcv2WriteStream1.baseStream.FlushAsync(cancellationToken).ConfigureAwait(false);
    await configuredTaskAwaitable;
    imgcv2WriteStream1.latestCommittedFileAppendOffset = imgcv2WriteStream1.baseStream.Position;
    imgcv2WriteStream1.latestCheckpointLogicalBlockIndex = imgcv2WriteStream1.latestCommittedLogicalBlockIndex;
    configuredTaskAwaitable = imgcv2WriteStream1.PatchHeaderAsync(state, 0L, cancellationToken).ConfigureAwait(false);
    await configuredTaskAwaitable;
    checkpoint = (Imgcv2CheckpointRecord) null;
  }

  private bool ShouldAppendProgressCheckpoint()
  {
    return this.latestCheckpointRecordOffset <= 0L || this.latestCommittedLogicalBlockIndex - this.latestCheckpointLogicalBlockIndex >= 8L;
  }

  private async Task AppendSessionEventAsync(
    Imgcv2SessionEventType eventType,
    Imgcv2ContainerState stateAfterEvent,
    long sourceOffsetBytes,
    long targetLogicalOffsetBytes,
    CopyCompletionInfo? completion,
    DateTimeOffset? timestampUtcOverride,
    CancellationToken cancellationToken)
  {
    Imgcv2WriteStream imgcv2WriteStream1 = this;
    (DateTimeOffset TimestampUtc, long ActiveElapsedMilliseconds, long PausedElapsedMilliseconds) = imgcv2WriteStream1.GetCumulativeTiming(completion, timestampUtcOverride);
    Imgcv2SessionEventRecord record = new Imgcv2SessionEventRecord(imgcv2WriteStream1.sessionId, TimestampUtc.ToUnixTimeMilliseconds(), eventType, stateAfterEvent, sourceOffsetBytes, targetLogicalOffsetBytes, ActiveElapsedMilliseconds, PausedElapsedMilliseconds);
    int num1 = 104;
    Stream baseStream = imgcv2WriteStream1.baseStream;
    long TotalRecordSize = (long) num1;
    Imgcv2WriteStream imgcv2WriteStream2 = imgcv2WriteStream1;
    long recordSequenceNumber = imgcv2WriteStream1.nextRecordSequenceNumber;
    long num2 = recordSequenceNumber + 1L;
    imgcv2WriteStream2.nextRecordSequenceNumber = num2;
    long RecordSequenceNumber = recordSequenceNumber;
    Imgcv2CommonRecordHeader header = new Imgcv2CommonRecordHeader(Imgcv2RecordType.SessionEvent, (ushort) 1, 0U, 32U /*0x20*/, TotalRecordSize, RecordSequenceNumber);
    CancellationToken cancellationToken1 = cancellationToken;
    await Imgcv2Serializer.WriteCommonRecordHeaderAsync(baseStream, header, cancellationToken1).ConfigureAwait(false);
    await Imgcv2Serializer.WriteSessionEventRecordAsync(imgcv2WriteStream1.baseStream, record, cancellationToken).ConfigureAwait(false);
    record = (Imgcv2SessionEventRecord) null;
  }

  private async Task AppendJobContextRecordAsync(
    DateTimeOffset timestampUtc,
    string nextTag,
    string nextNotes,
    bool importedFromPreStart,
    bool isPostCompletionAnnotation,
    Imgcv2ContainerState stateAtCommit,
    long sourceOffsetBytes,
    long targetLogicalOffsetBytes,
    CancellationToken cancellationToken)
  {
    Imgcv2WriteStream imgcv2WriteStream1 = this;
    string previousTag = imgcv2WriteStream1.currentJobTag;
    string currentJobNotes = imgcv2WriteStream1.currentJobNotes;
    bool tagChanged = !string.Equals(previousTag, nextTag, StringComparison.Ordinal);
    bool notesChanged = !string.Equals(currentJobNotes, nextNotes, StringComparison.Ordinal);
    Imgcv2JobContextRecord record;
    if (!tagChanged && !notesChanged)
    {
      previousTag = (string) null;
      record = (Imgcv2JobContextRecord) null;
    }
    else
    {
      Imgcv2JobContextChangeFlags ChangeFlags = Imgcv2JobContextChangeFlags.None;
      if (imgcv2WriteStream1.latestJobContextRevision == 0L)
        ChangeFlags |= Imgcv2JobContextChangeFlags.InitialState;
      if (tagChanged)
        ChangeFlags |= Imgcv2JobContextChangeFlags.TagChanged;
      if (notesChanged)
        ChangeFlags |= Imgcv2JobContextChangeFlags.NotesChanged;
      if (stateAtCommit == Imgcv2ContainerState.Paused)
        ChangeFlags |= Imgcv2JobContextChangeFlags.PausedState;
      if (isPostCompletionAnnotation)
      {
        ChangeFlags |= Imgcv2JobContextChangeFlags.PostCompletionAnnotation;
        imgcv2WriteStream1.annotationAmendmentsPresent = true;
      }
      if (importedFromPreStart)
        ChangeFlags |= Imgcv2JobContextChangeFlags.ImportedFromPreStart;
      byte[] bytes1 = Imgcv2Constants.TextEncoding.GetBytes(nextTag);
      byte[] bytes2 = Imgcv2Constants.TextEncoding.GetBytes(previousTag);
      byte[] bytes3 = Imgcv2Constants.TextEncoding.GetBytes(nextNotes);
      record = new Imgcv2JobContextRecord(imgcv2WriteStream1.sessionId, timestampUtc.ToUnixTimeMilliseconds(), imgcv2WriteStream1.latestJobContextRecordOffset, imgcv2WriteStream1.latestJobContextRevision + 1L, ChangeFlags, stateAtCommit, sourceOffsetBytes, targetLogicalOffsetBytes, nextTag, previousTag, nextNotes);
      int num1 = 112 /*0x70*/ + bytes1.Length + bytes2.Length + bytes3.Length;
      imgcv2WriteStream1.latestJobContextRecordOffset = imgcv2WriteStream1.baseStream.Position;
      Stream baseStream = imgcv2WriteStream1.baseStream;
      long TotalRecordSize = (long) num1;
      Imgcv2WriteStream imgcv2WriteStream2 = imgcv2WriteStream1;
      long recordSequenceNumber = imgcv2WriteStream1.nextRecordSequenceNumber;
      long num2 = recordSequenceNumber + 1L;
      imgcv2WriteStream2.nextRecordSequenceNumber = num2;
      long RecordSequenceNumber = recordSequenceNumber;
      Imgcv2CommonRecordHeader header = new Imgcv2CommonRecordHeader(Imgcv2RecordType.JobContext, (ushort) 1, 0U, 32U /*0x20*/, TotalRecordSize, RecordSequenceNumber);
      CancellationToken cancellationToken1 = cancellationToken;
      await Imgcv2Serializer.WriteCommonRecordHeaderAsync(baseStream, header, cancellationToken1).ConfigureAwait(false);
      await Imgcv2Serializer.WriteJobContextRecordAsync(imgcv2WriteStream1.baseStream, record, cancellationToken).ConfigureAwait(false);
      imgcv2WriteStream1.currentJobTag = nextTag;
      imgcv2WriteStream1.currentJobNotes = nextNotes;
      imgcv2WriteStream1.latestJobContextRevision = record.RevisionNumber;
      imgcv2WriteStream1.latestCommittedFileAppendOffset = imgcv2WriteStream1.baseStream.Position;
      if (tagChanged)
        imgcv2WriteStream1.AddLogEntry(new CopyLogEntry(timestampUtc, $"Job Tag changed: '{previousTag}' -> '{nextTag}'."));
      if (notesChanged)
        imgcv2WriteStream1.AddLogEntry(new CopyLogEntry(timestampUtc, "Notes updated."));
      ConfiguredTaskAwaitable configuredTaskAwaitable = imgcv2WriteStream1.AppendPendingLogChunkAsync(cancellationToken).ConfigureAwait(false);
      await configuredTaskAwaitable;
      configuredTaskAwaitable = imgcv2WriteStream1.PatchHeaderAsync(imgcv2WriteStream1.currentState, imgcv2WriteStream1.currentState == Imgcv2ContainerState.Completed ? imgcv2WriteStream1.baseStream.Position : 0L, cancellationToken).ConfigureAwait(false);
      await configuredTaskAwaitable;
      previousTag = (string) null;
      record = (Imgcv2JobContextRecord) null;
    }
  }

  private async Task ApplyStagedJobContextChangesAsync(CancellationToken cancellationToken)
  {
    IReadOnlyList<JobContextChangeRequest> jobContextChanges = this.plan.StagedJobContextChanges;
    if (jobContextChanges == null || jobContextChanges.Count <= 0)
      return;
    foreach (JobContextChangeRequest jobContextChange in (IEnumerable<JobContextChangeRequest>) this.plan.StagedJobContextChanges)
      await this.AppendJobContextRecordAsync(jobContextChange.TimestampUtc, jobContextChange.Tag ?? string.Empty, jobContextChange.Notes ?? string.Empty, jobContextChange.ImportedFromPreStart, false, jobContextChange.StateAtCommit == Imgcv2ContainerState.Unknown ? Imgcv2ContainerState.Writing : jobContextChange.StateAtCommit, this.latestCommittedSourceOffsetBytes, this.latestCommittedTargetLogicalOffsetBytes, cancellationToken).ConfigureAwait(false);
  }

  private (DateTimeOffset TimestampUtc, long ActiveElapsedMilliseconds, long PausedElapsedMilliseconds) GetCumulativeTiming(
    CopyCompletionInfo? completion,
    DateTimeOffset? timestampUtcOverride = null)
  {
    if ((object) completion != null)
    {
      DateTimeOffset dateTimeOffset = timestampUtcOverride ?? completion.StoppedUtc;
      long elapsedMilliseconds = this.GetTotalActiveElapsedMilliseconds(completion);
      return (dateTimeOffset, elapsedMilliseconds, Math.Max(0L, checked ((long) (unchecked (dateTimeOffset - this.startedUtc)).TotalMilliseconds) - elapsedMilliseconds));
    }
    if (this.timingSnapshotProvider != null)
    {
      CopyTimingSnapshot copyTimingSnapshot = this.timingSnapshotProvider();
      DateTimeOffset dateTimeOffset1 = timestampUtcOverride ?? copyTimingSnapshot.TimestampUtc;
      long elapsedMilliseconds = this.persistedActiveElapsedMilliseconds;
      TimeSpan timeSpan = copyTimingSnapshot.ActiveCopyElapsed;
      long totalMilliseconds = checked ((long) timeSpan.TotalMilliseconds);
      long num1 = elapsedMilliseconds + totalMilliseconds;
      DateTimeOffset dateTimeOffset2 = dateTimeOffset1;
      long num2 = num1;
      timeSpan = dateTimeOffset1 - this.startedUtc;
      long num3 = Math.Max(0L, checked ((long) timeSpan.TotalMilliseconds) - num1);
      return (dateTimeOffset2, num2, num3);
    }
    DateTimeOffset dateTimeOffset3 = timestampUtcOverride ?? DateTimeOffset.UtcNow;
    return (dateTimeOffset3, this.persistedActiveElapsedMilliseconds, Math.Max(0L, checked ((long) (unchecked (dateTimeOffset3 - this.startedUtc)).TotalMilliseconds) - this.persistedActiveElapsedMilliseconds));
  }

  private long GetTotalActiveElapsedMilliseconds(CopyCompletionInfo completion)
  {
    return this.persistedActiveElapsedMilliseconds + checked ((long) completion.ActiveCopyElapsed.TotalMilliseconds);
  }

  private long GetTotalPausedElapsedMilliseconds(CopyCompletionInfo completion)
  {
    return Math.Max(0L, this.GetTotalWallClockElapsedMilliseconds(completion.StoppedUtc) - this.GetTotalActiveElapsedMilliseconds(completion));
  }

  private long GetTotalWallClockElapsedMilliseconds(DateTimeOffset stoppedUtc)
  {
    return checked ((long) (unchecked (stoppedUtc - this.startedUtc)).TotalMilliseconds);
  }

  private double GetEffectiveBytesPerSecond(CopyCompletionInfo completion)
  {
    long elapsedMilliseconds = this.GetTotalWallClockElapsedMilliseconds(completion.StoppedUtc);
    return elapsedMilliseconds <= 0L ? 0.0 : (double) this.latestCommittedTargetLogicalOffsetBytes / ((double) elapsedMilliseconds / 1000.0);
  }

  private double GetAverageBytesPerSecond(CopyCompletionInfo completion)
  {
    long elapsedMilliseconds = this.GetTotalActiveElapsedMilliseconds(completion);
    return elapsedMilliseconds <= 0L ? 0.0 : (double) this.latestCommittedTargetLogicalOffsetBytes / ((double) elapsedMilliseconds / 1000.0);
  }

  private async Task PatchHeaderAsync(
    Imgcv2ContainerState state,
    long completionFooterOffset,
    CancellationToken cancellationToken)
  {
    long currentPosition = this.baseStream.Position;
    this.baseStream.Seek(0L, SeekOrigin.Begin);
    await Imgcv2Serializer.WriteResumableFixedHeaderAsync(this.baseStream, this.BuildHeader(state, completionFooterOffset), cancellationToken).ConfigureAwait(false);
    await this.baseStream.FlushAsync(cancellationToken).ConfigureAwait(false);
    this.baseStream.Seek(currentPosition, SeekOrigin.Begin);
  }

  private Imgcv2BlockEncodingType SelectEncoding(ReadOnlySpan<byte> block, out byte[]? payload)
  {
    payload = (byte[]) null;
    if (Imgcv2WriteStream.IsFillPrecheckCandidate(block, (byte) 0) && Imgcv2WriteStream.IsAllFill(block, (byte) 0))
      return Imgcv2BlockEncodingType.Zero;
    if (Imgcv2WriteStream.IsFillPrecheckCandidate(block, byte.MaxValue) && Imgcv2WriteStream.IsAllFill(block, byte.MaxValue))
      return Imgcv2BlockEncodingType.FillFF;
    if (!Imgcv2WriteStream.SampleSuggestsCompression(block))
    {
      payload = block.ToArray();
      return Imgcv2BlockEncodingType.Raw;
    }
    int num1 = LZ4Codec.MaximumOutputSize(block.Length);
    byte[] array = ArrayPool<byte>.Shared.Rent(num1);
    try
    {
      int num2 = LZ4Codec.Encode(block, array.AsSpan<byte>(0, num1));
      if (num2 <= 0 || !Imgcv2WriteStream.IsCompressionWorthKeeping(block.Length, num2))
      {
        payload = block.ToArray();
        return Imgcv2BlockEncodingType.Raw;
      }
      payload = array.AsSpan<byte>(0, num2).ToArray();
      return Imgcv2BlockEncodingType.Lz4;
    }
    finally
    {
      ArrayPool<byte>.Shared.Return(array);
    }
  }

  private static bool IsFillPrecheckCandidate(ReadOnlySpan<byte> block, byte fillByte)
  {
    int num = Math.Min(block.Length, 128 /*0x80*/);
    for (int index = 0; index < num; ++index)
    {
      if ((int) block[index] != (int) fillByte)
        return false;
    }
    return true;
  }

  private static bool IsAllFill(ReadOnlySpan<byte> block, byte fillByte)
  {
    for (int index = 0; index < block.Length; ++index)
    {
      if ((int) block[index] != (int) fillByte)
        return false;
    }
    return true;
  }

  private static bool SampleSuggestsCompression(ReadOnlySpan<byte> block)
  {
    int length = Math.Min(block.Length, 128 /*0x80*/);
    Span<byte> target = stackalloc byte[256 /*0x0100*/];
    int num = LZ4Codec.Encode(block.Slice(0, length), target);
    return num > 0 && num < 100;
  }

  private static bool IsCompressionWorthKeeping(int rawLength, int compressedLength)
  {
    return compressedLength * 100 <= rawLength * 95;
  }

  private static async Task<Imgcv2WriteStream.ScanState> ScanCommittedStateAsync(
    Stream stream,
    Imgcv2ResumableFixedHeader header,
    long stopOffset,
    CancellationToken cancellationToken)
  {
    stream.Seek(header.FirstAppendRecordOffset, SeekOrigin.Begin);
    long zeroBlocks = 0;
    long fillFFBlocks = 0;
    long rawBlocks = 0;
    long lz4Blocks = 0;
    long storedPayload = 0;
    long nextSequence = 0;
    List<string> logLines = new List<string>();
    string currentJobTag = string.Empty;
    string currentJobNotes = string.Empty;
    long latestJobContextRecordOffset = header.LatestJobContextRecordOffset;
    long latestJobContextRevision = header.LatestJobContextRevision;
    bool annotationAmendmentsPresent = false;
    while (stream.Position < stopOffset)
    {
      long recordStart = stream.Position;
      Imgcv2CommonRecordHeader commonHeader = await Imgcv2Serializer.ReadCommonRecordHeaderAsync(stream, cancellationToken).ConfigureAwait(false);
      nextSequence = Math.Max(nextSequence, commonHeader.RecordSequenceNumber + 1L);
      long payloadLength = commonHeader.TotalRecordSize - 32L /*0x20*/;
      switch (commonHeader.RecordType)
      {
        case Imgcv2RecordType.Block:
          Imgcv2ResumableBlockRecordHeader blockRecordHeader = await Imgcv2Serializer.ReadResumableBlockRecordPayloadHeaderAsync(stream, cancellationToken).ConfigureAwait(false);
          switch (blockRecordHeader.EncodingType)
          {
            case Imgcv2BlockEncodingType.Raw:
              ++rawBlocks;
              break;
            case Imgcv2BlockEncodingType.Zero:
              ++zeroBlocks;
              break;
            case Imgcv2BlockEncodingType.FillFF:
              ++fillFFBlocks;
              break;
            case Imgcv2BlockEncodingType.Lz4:
              ++lz4Blocks;
              break;
          }
          storedPayload += (long) blockRecordHeader.StoredPayloadSizeBytes;
          stream.Seek(recordStart + commonHeader.TotalRecordSize, SeekOrigin.Begin);
          break;
        case Imgcv2RecordType.LogChunk:
          string text = (await Imgcv2Serializer.ReadLogChunkRecordAsync(stream, payloadLength, cancellationToken).ConfigureAwait(false)).Text;
          string[] separator = new string[1]
          {
            Environment.NewLine
          };
          logLines.AddRange((IEnumerable<string>) text.Split(separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
          break;
        case Imgcv2RecordType.JobContext:
          Imgcv2JobContextRecord jobContextRecord = await Imgcv2Serializer.ReadJobContextRecordAsync(stream, payloadLength, cancellationToken).ConfigureAwait(false);
          currentJobTag = jobContextRecord.CurrentTag;
          currentJobNotes = jobContextRecord.CurrentNotes;
          latestJobContextRecordOffset = recordStart;
          latestJobContextRevision = jobContextRecord.RevisionNumber;
          if ((jobContextRecord.ChangeFlags & Imgcv2JobContextChangeFlags.PostCompletionAnnotation) != Imgcv2JobContextChangeFlags.None)
          {
            annotationAmendmentsPresent = true;
            break;
          }
          break;
        default:
          stream.Seek(recordStart + commonHeader.TotalRecordSize, SeekOrigin.Begin);
          break;
      }
      commonHeader = (Imgcv2CommonRecordHeader) null;
    }
    Imgcv2WriteStream.ScanState scanState = new Imgcv2WriteStream.ScanState(nextSequence, zeroBlocks, fillFFBlocks, rawBlocks, lz4Blocks, storedPayload, (IReadOnlyList<string>) logLines, currentJobTag, currentJobNotes, latestJobContextRecordOffset, latestJobContextRevision, annotationAmendmentsPresent);
    logLines = (List<string>) null;
    currentJobTag = (string) null;
    currentJobNotes = (string) null;
    return scanState;
  }

  private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(this.disposed, (object) this);

  private sealed record ScanState(
    long NextSequenceNumber,
    long ZeroBlockCount,
    long FillFFBlockCount,
    long RawBlockCount,
    long Lz4BlockCount,
    long StoredPayloadBytes,
    IReadOnlyList<string> LogLines,
    string CurrentJobTag,
    string CurrentJobNotes,
    long LatestJobContextRecordOffset,
    long LatestJobContextRevision,
    bool AnnotationAmendmentsPresent)
  ;
}
