// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.LegacyImgc.LegacyImgcInspectionResult
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

using System.Collections.Generic;

#nullable enable
namespace RawCopy.Core.LegacyImgc;

public sealed record LegacyImgcInspectionResult(
  string Path,
  int HeaderSizeBytes,
  string HeaderPreview,
  int RecordCount,
  int ZeroRecordCount,
  int CompressedRecordCount,
  long LogicalBytesFromRecords,
  IReadOnlyList<LegacyImgcRecordInfo> Records)
{
  public LegacyImgcRecordInfo? FindRecordForLogicalOffset(long logicalOffsetBytes)
  {
    if (logicalOffsetBytes < 0L || logicalOffsetBytes >= this.LogicalBytesFromRecords)
      return (LegacyImgcRecordInfo) null;
    foreach (LegacyImgcRecordInfo record in (IEnumerable<LegacyImgcRecordInfo>) this.Records)
    {
      if (logicalOffsetBytes >= record.LogicalOffsetBytes && logicalOffsetBytes < record.LogicalOffsetBytes + record.LogicalLengthBytes)
        return record;
    }
    return (LegacyImgcRecordInfo) null;
  }
}
