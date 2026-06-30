// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.CopyHashSummary
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

using System.Collections.Generic;

#nullable enable
namespace RawCopy.Core;

public sealed record CopyHashSummary(
  CopyHashAlgorithm Algorithms,
  long BytesHashed,
  long ReplayedBytes,
  IReadOnlyList<CopyHashResult> Results)
;
