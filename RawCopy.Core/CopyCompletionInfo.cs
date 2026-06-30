// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.CopyCompletionInfo
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

using System;

#nullable enable
namespace RawCopy.Core;

public sealed record CopyCompletionInfo(
  CopyCompletionStatus Status,
  DateTimeOffset StartedUtc,
  DateTimeOffset StoppedUtc,
  TimeSpan WallClockElapsed,
  TimeSpan ActiveCopyElapsed,
  TimeSpan PausedElapsed,
  long BytesCompleted,
  long TotalBytes,
  double AverageBytesPerSecond,
  double EffectiveBytesPerSecond,
  CopyHashSummary? HashSummary = null)
;
