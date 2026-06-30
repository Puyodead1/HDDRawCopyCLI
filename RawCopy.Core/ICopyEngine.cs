// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.ICopyEngine
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

using System;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace RawCopy.Core;

public interface ICopyEngine
{
  Task ExecuteAsync(
    CopyPlan plan,
    IProgress<CopyProgress> progress,
    IProgress<CopyLogEntry>? logProgress = null,
    CopyExecutionController? controller = null,
    CancellationToken cancellationToken = default (CancellationToken));
}
