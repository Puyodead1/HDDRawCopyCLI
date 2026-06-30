// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.Imgcv2.Imgcv2HashSummaryMetadata
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

#nullable enable
namespace RawCopy.Core.Imgcv2;

public sealed record Imgcv2HashSummaryMetadata(
  long? BytesHashed,
  long? ReplayedBytes,
  string? Md5,
  string? Sha1,
  string? Sha256,
  string? Sha512)
;
