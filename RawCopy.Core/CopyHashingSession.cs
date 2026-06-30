// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.CopyHashingSession
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace RawCopy.Core;

public sealed class CopyHashingSession : IDisposable
{
  private readonly List<CopyHashingSession.HashWorker> workers;

  public CopyHashingSession(CopyHashAlgorithm algorithms)
  {
    this.Algorithms = algorithms;
    this.workers = CopyHashingSession.CreateWorkers(algorithms);
  }

  public CopyHashAlgorithm Algorithms { get; }

  public bool Enabled => this.workers.Count > 0;

  public long BytesHashed { get; private set; }

  public long ReplayedBytes { get; private set; }

  public void AppendCommittedBytes(ReadOnlySpan<byte> data)
  {
    if (this.workers.Count == 0 || data.IsEmpty)
      return;
    foreach (CopyHashingSession.HashWorker worker in this.workers)
      worker.Hasher.AppendData(data);
    this.BytesHashed += (long) data.Length;
  }

  public void AppendReplayedCommittedBytes(ReadOnlySpan<byte> data)
  {
    if (this.workers.Count == 0 || data.IsEmpty)
      return;
    this.AppendCommittedBytes(data);
    this.ReplayedBytes += (long) data.Length;
  }

  public async Task ReplayCommittedBytesAsync(
    Stream stream,
    long byteCount,
    CancellationToken cancellationToken)
  {
    byte[] buffer;
    if (this.workers.Count == 0)
      buffer = (byte[]) null;
    else if (byteCount <= 0L)
    {
      buffer = (byte[]) null;
    }
    else
    {
      long remaining = byteCount;
      buffer = new byte[1048576 /*0x100000*/];
      int length;
      for (; remaining > 0L; remaining -= (long) length)
      {
        length = await stream.ReadAsync(buffer.AsMemory<byte>(0, (int) Math.Min((long) buffer.Length, remaining)), cancellationToken).ConfigureAwait(false);
        if (length == 0)
          throw new EndOfStreamException("Committed target data ended before hash replay completed.");
        this.AppendReplayedCommittedBytes((ReadOnlySpan<byte>) buffer.AsSpan<byte>(0, length));
      }
      buffer = (byte[]) null;
    }
  }

  public CopyHashSummary FinalizeHashes()
  {
    return new CopyHashSummary(this.Algorithms, this.BytesHashed, this.ReplayedBytes, (IReadOnlyList<CopyHashResult>) this.workers.Select<CopyHashingSession.HashWorker, CopyHashResult>((Func<CopyHashingSession.HashWorker, CopyHashResult>) (worker => new CopyHashResult(worker.Algorithm, Convert.ToHexString(worker.Hasher.GetHashAndReset()).ToLowerInvariant()))).ToArray<CopyHashResult>());
  }

  public void Dispose()
  {
    foreach (CopyHashingSession.HashWorker worker in this.workers)
      worker.Hasher.Dispose();
  }

  public static string FormatAlgorithms(CopyHashAlgorithm algorithms)
  {
    if (algorithms == CopyHashAlgorithm.None)
      return "None";
    List<string> values = new List<string>();
    foreach (CopyHashAlgorithm enumerateAlgorithm in (IEnumerable<CopyHashAlgorithm>) CopyHashingSession.EnumerateAlgorithms(algorithms))
    {
      List<string> stringList = values;
      string str;
      switch (enumerateAlgorithm)
      {
        case CopyHashAlgorithm.Md5:
          str = "MD5";
          break;
        case CopyHashAlgorithm.Sha1:
          str = "SHA-1";
          break;
        case CopyHashAlgorithm.Sha256:
          str = "SHA-256";
          break;
        case CopyHashAlgorithm.Sha512:
          str = "SHA-512";
          break;
        default:
          str = enumerateAlgorithm.ToString();
          break;
      }
      stringList.Add(str);
    }
    return string.Join(", ", (IEnumerable<string>) values);
  }

  public static IReadOnlyList<CopyHashAlgorithm> EnumerateAlgorithms(CopyHashAlgorithm algorithms)
  {
    List<CopyHashAlgorithm> copyHashAlgorithmList = new List<CopyHashAlgorithm>();
    CopyHashAlgorithm[] copyHashAlgorithmArray = new CopyHashAlgorithm[4]
    {
      CopyHashAlgorithm.Md5,
      CopyHashAlgorithm.Sha1,
      CopyHashAlgorithm.Sha256,
      CopyHashAlgorithm.Sha512
    };
    foreach (CopyHashAlgorithm copyHashAlgorithm in copyHashAlgorithmArray)
    {
      if ((algorithms & copyHashAlgorithm) != CopyHashAlgorithm.None)
        copyHashAlgorithmList.Add(copyHashAlgorithm);
    }
    return (IReadOnlyList<CopyHashAlgorithm>) copyHashAlgorithmList;
  }

  public static CopyHashAlgorithm ParseAlgorithms(string? text)
  {
    if (string.IsNullOrWhiteSpace(text))
      return CopyHashAlgorithm.None;
    CopyHashAlgorithm algorithms = CopyHashAlgorithm.None;
    foreach (string str in text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
    {
      string upperInvariant = str.ToUpperInvariant();
      if (upperInvariant != null)
      {
        switch (upperInvariant.Length)
        {
          case 3:
            if (upperInvariant == "MD5")
            {
              algorithms |= CopyHashAlgorithm.Md5;
              continue;
            }
            goto label_18;
          case 4:
            if (upperInvariant == "SHA1")
              break;
            goto label_18;
          case 5:
            if (upperInvariant == "SHA-1")
              break;
            goto label_18;
          case 6:
            switch (upperInvariant[3])
            {
              case '2':
                if (upperInvariant == "SHA256")
                  goto label_16;
                goto label_18;
              case '5':
                if (upperInvariant == "SHA512")
                  goto label_17;
                goto label_18;
              default:
                goto label_18;
            }
          case 7:
            switch (upperInvariant[4])
            {
              case '2':
                if (upperInvariant == "SHA-256")
                  goto label_16;
                goto label_18;
              case '5':
                if (upperInvariant == "SHA-512")
                  goto label_17;
                goto label_18;
              default:
                goto label_18;
            }
          default:
            goto label_18;
        }
        algorithms |= CopyHashAlgorithm.Sha1;
        continue;
label_16:
        algorithms |= CopyHashAlgorithm.Sha256;
        continue;
label_17:
        algorithms |= CopyHashAlgorithm.Sha512;
        continue;
      }
label_18:
      throw new InvalidOperationException($"Unsupported hash algorithm '{str}'.");
    }
    return algorithms;
  }

  private static List<CopyHashingSession.HashWorker> CreateWorkers(CopyHashAlgorithm algorithms)
  {
    List<CopyHashingSession.HashWorker> workers = new List<CopyHashingSession.HashWorker>();
    foreach (CopyHashAlgorithm enumerateAlgorithm in (IEnumerable<CopyHashAlgorithm>) CopyHashingSession.EnumerateAlgorithms(algorithms))
    {
      List<CopyHashingSession.HashWorker> hashWorkerList = workers;
      CopyHashAlgorithm Algorithm = enumerateAlgorithm;
      IncrementalHash hash;
      switch (enumerateAlgorithm)
      {
        case CopyHashAlgorithm.Md5:
          hash = IncrementalHash.CreateHash(HashAlgorithmName.MD5);
          break;
        case CopyHashAlgorithm.Sha1:
          hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA1);
          break;
        case CopyHashAlgorithm.Sha256:
          hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
          break;
        case CopyHashAlgorithm.Sha512:
          hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA512);
          break;
        default:
          throw new InvalidOperationException($"Unsupported hash algorithm {enumerateAlgorithm}.");
      }
      hashWorkerList.Add(new CopyHashingSession.HashWorker(Algorithm, hash));
    }
    return workers;
  }

  private sealed record HashWorker(CopyHashAlgorithm Algorithm, IncrementalHash Hasher);
}
