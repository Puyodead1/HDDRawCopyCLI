// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.JobContextChangeRequest
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

using RawCopy.Core.Imgcv2;
using System;

#nullable enable
namespace RawCopy.Core;

public sealed record JobContextChangeRequest(
  DateTimeOffset TimestampUtc,
  string Tag,
  string Notes,
  bool ImportedFromPreStart = false,
  bool IsPostCompletionAnnotation = false,
  Imgcv2ContainerState StateAtCommit = Imgcv2ContainerState.Writing)
;
