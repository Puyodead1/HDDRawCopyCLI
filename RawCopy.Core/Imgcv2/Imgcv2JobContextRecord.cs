// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.Imgcv2.Imgcv2JobContextRecord
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

using System;

#nullable enable
namespace RawCopy.Core.Imgcv2;

public sealed record Imgcv2JobContextRecord(
  Guid SessionId,
  long TimestampUnixMilliseconds,
  long PreviousJobContextRecordOffset,
  long RevisionNumber,
  Imgcv2JobContextChangeFlags ChangeFlags,
  Imgcv2ContainerState ContainerState,
  long SourceOffsetBytes,
  long TargetLogicalOffsetBytes,
  string CurrentTag,
  string PreviousTag,
  string CurrentNotes)
;
