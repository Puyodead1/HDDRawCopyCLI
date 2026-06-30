// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.CopyPlan
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

using System.Collections.Generic;

#nullable enable
namespace RawCopy.Core;

public sealed record CopyPlan(
  TransferKind Kind,
  CopyEndpoint Source,
  CopyEndpoint Target,
  long SourceOffsetBytes = 0,
  long TargetOffsetBytes = 0,
  ExistingTargetMode ExistingTargetMode = ExistingTargetMode.CreateNew,
  bool AllowUnlockedSourceRead = false,
  IReadOnlyList<string>? OperatorNotes = null,
  IReadOnlyList<JobContextChangeRequest>? StagedJobContextChanges = null,
  CopyHashAlgorithm HashAlgorithms = CopyHashAlgorithm.None)
;
