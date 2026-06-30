// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.Imgcv2.Imgcv2FixedHeader
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

using System;

#nullable enable
namespace RawCopy.Core.Imgcv2;

public sealed record Imgcv2FixedHeader(
  Imgcv2HeaderFlags Flags,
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
  long FirstBlockRecordOffset,
  long FooterTrailerOffset,
  uint SourceLogicalSectorSize,
  uint TargetLogicalSectorSize)
;
