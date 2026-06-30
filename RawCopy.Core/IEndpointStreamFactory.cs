// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.IEndpointStreamFactory
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace RawCopy.Core;

public interface IEndpointStreamFactory
{
  Task<ICopyExecutionSession> PrepareAsync(
    CopyPlan plan,
    long totalBytes,
    IProgress<CopyLogEntry>? logProgress,
    CancellationToken cancellationToken);

  Task<Stream> OpenSourceReadAsync(CopyEndpoint endpoint, CancellationToken cancellationToken);

  Task<Stream?> OpenHashReplayAsync(CopyPlan plan, CancellationToken cancellationToken);
}
