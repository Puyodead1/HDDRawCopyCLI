// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.LegacyImgc.LegacyImgcRecordInfo
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

#nullable enable
namespace RawCopy.Core.LegacyImgc;

public sealed record LegacyImgcRecordInfo(
  int Index,
  string Signature,
  long FileOffsetBytes,
  long PayloadOffsetBytes,
  int RecordLengthBytes,
  int PayloadLengthBytes,
  long LogicalOffsetBytes,
  long LogicalLengthBytes)
;
