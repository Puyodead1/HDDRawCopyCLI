// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.Imgcv2.Imgcv2ResumableFixedHeader
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

using System;
using System.Runtime.CompilerServices;

#nullable enable
namespace RawCopy.Core.Imgcv2;

public sealed record Imgcv2ResumableFixedHeader(
  Imgcv2HeaderFlags Flags,
  Imgcv2ContainerState CurrentState,
  int BlockSizeBytes,
  Imgcv2CompressionAlgorithm CompressionAlgorithm,
  ushort ZeroPrecheckBytes,
  ushort SampleSizeBytes,
  ushort SampleCompressedThresholdBytes,
  ushort CompressionFallbackThresholdPercent,
  long LogicalImageSizeBytes,
  long LogicalBlockCount,
  long SessionStartUnixMilliseconds,
  Guid SessionId,
  long HeaderMetadataOffset,
  long HeaderMetadataLength,
  long FirstAppendRecordOffset,
  long LatestCheckpointRecordOffset,
  long LatestCommittedSourceOffsetBytes,
  long LatestCommittedTargetLogicalOffsetBytes,
  long LatestCommittedLogicalBlockIndex,
  long LatestCommittedFileAppendOffset,
  long CompletionFooterTrailerOffset,
  uint SourceLogicalSectorSize,
  uint TargetLogicalSectorSize,
  long SourceStartOffsetBytes,
  long TargetStartOffsetBytes,
  Guid AcquisitionId,
  long LatestJobContextRecordOffset,
  long LatestJobContextRevision)
{
  public Imgcv2HeaderFlags Flags { get; init; } = Flags;

  public Imgcv2ContainerState CurrentState { get; init; } = CurrentState;

  public int BlockSizeBytes { get; init; } = BlockSizeBytes;

  public Imgcv2CompressionAlgorithm CompressionAlgorithm { get; init; } = CompressionAlgorithm;

  public ushort ZeroPrecheckBytes { get; init; } = ZeroPrecheckBytes;

  public ushort SampleSizeBytes { get; init; } = SampleSizeBytes;

  public ushort SampleCompressedThresholdBytes { get; init; } = SampleCompressedThresholdBytes;

  public ushort CompressionFallbackThresholdPercent { get; init; } = CompressionFallbackThresholdPercent;

  public long LogicalImageSizeBytes { get; init; } = LogicalImageSizeBytes;

  public long LogicalBlockCount { get; init; } = LogicalBlockCount;

  public long SessionStartUnixMilliseconds { get; init; } = SessionStartUnixMilliseconds;

  public Guid SessionId { get; init; } = SessionId;

  public long HeaderMetadataOffset { get; init; } = HeaderMetadataOffset;

  public long HeaderMetadataLength { get; init; } = HeaderMetadataLength;

  public long FirstAppendRecordOffset { get; init; } = FirstAppendRecordOffset;

  public long LatestCheckpointRecordOffset { get; init; } = LatestCheckpointRecordOffset;

  public long LatestCommittedSourceOffsetBytes { get; init; } = LatestCommittedSourceOffsetBytes;

  public long LatestCommittedTargetLogicalOffsetBytes { get; init; } = LatestCommittedTargetLogicalOffsetBytes;

  public long LatestCommittedLogicalBlockIndex { get; init; } = LatestCommittedLogicalBlockIndex;

  public long LatestCommittedFileAppendOffset { get; init; } = LatestCommittedFileAppendOffset;

  public long CompletionFooterTrailerOffset { get; init; } = CompletionFooterTrailerOffset;

  public uint SourceLogicalSectorSize { get; init; } = SourceLogicalSectorSize;

  public uint TargetLogicalSectorSize { get; init; } = TargetLogicalSectorSize;

  public long SourceStartOffsetBytes { get; init; } = SourceStartOffsetBytes;

  public long TargetStartOffsetBytes { get; init; } = TargetStartOffsetBytes;

  public Guid AcquisitionId { get; init; } = AcquisitionId;

  public long LatestJobContextRecordOffset { get; init; } = LatestJobContextRecordOffset;

  public long LatestJobContextRevision { get; init; } = LatestJobContextRevision;

  public ushort FormatMajorVersion { get; init; }

  public ushort FormatMinorVersion { get; init; }

  [CompilerGenerated]
  public void Deconstruct(
    out Imgcv2HeaderFlags Flags,
    out Imgcv2ContainerState CurrentState,
    out int BlockSizeBytes,
    out Imgcv2CompressionAlgorithm CompressionAlgorithm,
    out ushort ZeroPrecheckBytes,
    out ushort SampleSizeBytes,
    out ushort SampleCompressedThresholdBytes,
    out ushort CompressionFallbackThresholdPercent,
    out long LogicalImageSizeBytes,
    out long LogicalBlockCount,
    out long SessionStartUnixMilliseconds,
    out Guid SessionId,
    out long HeaderMetadataOffset,
    out long HeaderMetadataLength,
    out long FirstAppendRecordOffset,
    out long LatestCheckpointRecordOffset,
    out long LatestCommittedSourceOffsetBytes,
    out long LatestCommittedTargetLogicalOffsetBytes,
    out long LatestCommittedLogicalBlockIndex,
    out long LatestCommittedFileAppendOffset,
    out long CompletionFooterTrailerOffset,
    out uint SourceLogicalSectorSize,
    out uint TargetLogicalSectorSize,
    out long SourceStartOffsetBytes,
    out long TargetStartOffsetBytes,
    out Guid AcquisitionId,
    out long LatestJobContextRecordOffset,
    out long LatestJobContextRevision)
  {
    Flags = this.Flags;
    CurrentState = this.CurrentState;
    BlockSizeBytes = this.BlockSizeBytes;
    CompressionAlgorithm = this.CompressionAlgorithm;
    ZeroPrecheckBytes = this.ZeroPrecheckBytes;
    SampleSizeBytes = this.SampleSizeBytes;
    SampleCompressedThresholdBytes = this.SampleCompressedThresholdBytes;
    CompressionFallbackThresholdPercent = this.CompressionFallbackThresholdPercent;
    LogicalImageSizeBytes = this.LogicalImageSizeBytes;
    LogicalBlockCount = this.LogicalBlockCount;
    SessionStartUnixMilliseconds = this.SessionStartUnixMilliseconds;
    SessionId = this.SessionId;
    HeaderMetadataOffset = this.HeaderMetadataOffset;
    HeaderMetadataLength = this.HeaderMetadataLength;
    FirstAppendRecordOffset = this.FirstAppendRecordOffset;
    LatestCheckpointRecordOffset = this.LatestCheckpointRecordOffset;
    LatestCommittedSourceOffsetBytes = this.LatestCommittedSourceOffsetBytes;
    LatestCommittedTargetLogicalOffsetBytes = this.LatestCommittedTargetLogicalOffsetBytes;
    LatestCommittedLogicalBlockIndex = this.LatestCommittedLogicalBlockIndex;
    LatestCommittedFileAppendOffset = this.LatestCommittedFileAppendOffset;
    CompletionFooterTrailerOffset = this.CompletionFooterTrailerOffset;
    SourceLogicalSectorSize = this.SourceLogicalSectorSize;
    TargetLogicalSectorSize = this.TargetLogicalSectorSize;
    SourceStartOffsetBytes = this.SourceStartOffsetBytes;
    TargetStartOffsetBytes = this.TargetStartOffsetBytes;
    AcquisitionId = this.AcquisitionId;
    LatestJobContextRecordOffset = this.LatestJobContextRecordOffset;
    LatestJobContextRevision = this.LatestJobContextRevision;
  }
}
