// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.LegacyImgc.LegacyImgcReadStream
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace RawCopy.Core.LegacyImgc;

public sealed class LegacyImgcReadStream : Stream
{
  private readonly Stream baseStream;
  private readonly LegacyImgcInspectionResult inspection;
  private LegacyImgcRecordInfo? currentRecord;
  private byte[]? currentRecordBuffer;
  private long logicalPosition;
  private bool disposed;

  private LegacyImgcReadStream(Stream baseStream, LegacyImgcInspectionResult inspection)
  {
    this.baseStream = baseStream;
    this.inspection = inspection;
  }

  public override bool CanRead => !this.disposed;

  public override bool CanSeek => !this.disposed;

  public override bool CanWrite => false;

  public override long Length => this.inspection.LogicalBytesFromRecords;

  public override long Position
  {
    get => this.logicalPosition;
    set => this.Seek(value, SeekOrigin.Begin);
  }

  public static async Task<LegacyImgcReadStream> CreateAsync(
    Stream baseStream,
    string displayPath = "<stream>",
    CancellationToken cancellationToken = default (CancellationToken))
  {
    ArgumentNullException.ThrowIfNull((object) baseStream, nameof (baseStream));
    return new LegacyImgcReadStream(baseStream, await LegacyImgcContainerReader.InspectAsync(baseStream, displayPath, cancellationToken).ConfigureAwait(false));
  }

  public override void Flush() => throw new NotSupportedException();

  public override Task FlushAsync(CancellationToken cancellationToken)
  {
    throw new NotSupportedException();
  }

  public override void SetLength(long value) => throw new NotSupportedException();

  public override void Write(byte[] buffer, int offset, int count)
  {
    throw new NotSupportedException();
  }

  public override int Read(byte[] buffer, int offset, int count)
  {
    return this.Read(buffer.AsSpan<byte>(offset, count));
  }

  public override int Read(Span<byte> destination)
  {
    this.ThrowIfDisposed();
    if (this.logicalPosition >= this.Length || destination.IsEmpty)
      return 0;
    int num1 = 0;
    while (!destination.IsEmpty && this.logicalPosition < this.Length)
    {
      this.EnsureRecordLoadedAsync(CancellationToken.None).GetAwaiter().GetResult();
      if ((object) this.currentRecord != null)
      {
        int num2 = this.CopyFromCurrentRecord(destination);
        if (num2 <= 0)
          throw new InvalidDataException("Legacy imgc record navigation stalled while reading.");
        ref Span<byte> local = ref destination;
        int start = num2;
        destination = local.Slice(start, local.Length - start);
        num1 += num2;
      }
      else
        break;
    }
    return num1;
  }

  public override async ValueTask<int> ReadAsync(
    Memory<byte> destination,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    LegacyImgcReadStream legacyImgcReadStream = this;
    legacyImgcReadStream.ThrowIfDisposed();
    if (legacyImgcReadStream.logicalPosition >= legacyImgcReadStream.Length || destination.IsEmpty)
      return 0;
    int totalRead = 0;
    while (!destination.IsEmpty && legacyImgcReadStream.logicalPosition < legacyImgcReadStream.Length)
    {
      await legacyImgcReadStream.EnsureRecordLoadedAsync(cancellationToken).ConfigureAwait(false);
      if ((object) legacyImgcReadStream.currentRecord != null)
      {
        int num = legacyImgcReadStream.CopyFromCurrentRecord(destination.Span);
        if (num <= 0)
          throw new InvalidDataException("Legacy imgc record navigation stalled while reading.");
        ref Memory<byte> local = ref destination;
        int start = num;
        destination = local.Slice(start, local.Length - start);
        totalRead += num;
      }
      else
        break;
    }
    return totalRead;
  }

  public override long Seek(long offset, SeekOrigin origin)
  {
    this.ThrowIfDisposed();
    long num1;
    switch (origin)
    {
      case SeekOrigin.Begin:
        num1 = offset;
        break;
      case SeekOrigin.Current:
        num1 = this.logicalPosition + offset;
        break;
      case SeekOrigin.End:
        num1 = this.Length + offset;
        break;
      default:
        throw new ArgumentOutOfRangeException(nameof (origin));
    }
    long num2 = num1;
    this.logicalPosition = num2 >= 0L && num2 <= this.Length ? num2 : throw new IOException("Attempted to seek outside the logical imgc source length.");
    if ((object) this.currentRecord != null && this.logicalPosition >= this.currentRecord.LogicalOffsetBytes && this.logicalPosition < this.currentRecord.LogicalOffsetBytes + this.currentRecord.LogicalLengthBytes)
      return this.logicalPosition;
    this.currentRecord = (LegacyImgcRecordInfo) null;
    this.currentRecordBuffer = (byte[]) null;
    return this.logicalPosition;
  }

  public override async ValueTask DisposeAsync()
  {
    if (this.disposed)
      return;
    this.disposed = true;
    ValueTask valueTask = this.baseStream.DisposeAsync();
    await valueTask.ConfigureAwait(false);
    valueTask = base.DisposeAsync();
    await valueTask.ConfigureAwait(false);
  }

  private async Task EnsureRecordLoadedAsync(CancellationToken cancellationToken)
  {
    LegacyImgcReadStream legacyImgcReadStream = this;
    if (legacyImgcReadStream.logicalPosition >= legacyImgcReadStream.Length)
    {
      legacyImgcReadStream.currentRecord = (LegacyImgcRecordInfo) null;
      legacyImgcReadStream.currentRecordBuffer = (byte[]) null;
    }
    else
    {
      if ((object) legacyImgcReadStream.currentRecord != null && legacyImgcReadStream.logicalPosition >= legacyImgcReadStream.currentRecord.LogicalOffsetBytes && legacyImgcReadStream.logicalPosition < legacyImgcReadStream.currentRecord.LogicalOffsetBytes + legacyImgcReadStream.currentRecord.LogicalLengthBytes)
        return;
      int forLogicalOffset = legacyImgcReadStream.FindRecordIndexForLogicalOffset(legacyImgcReadStream.logicalPosition);
      if (forLogicalOffset < 0)
        throw new InvalidDataException($"Logical imgc offset {legacyImgcReadStream.logicalPosition:N0} could not be mapped to a record.");
      legacyImgcReadStream.currentRecord = legacyImgcReadStream.inspection.Records[forLogicalOffset];
      legacyImgcReadStream.currentRecordBuffer = (byte[]) null;
      if (!string.Equals(legacyImgcReadStream.currentRecord.Signature, "lol!", StringComparison.Ordinal))
        return;
      byte[] numArray = await LegacyImgcDecoder.DecodeCompressedRecordAsync(legacyImgcReadStream.baseStream, legacyImgcReadStream.currentRecord, cancellationToken).ConfigureAwait(false);
      legacyImgcReadStream.currentRecordBuffer = numArray;
    }
  }

  private int CopyFromCurrentRecord(Span<byte> destination)
  {
    if ((object) this.currentRecord == null)
      return 0;
    long start = this.logicalPosition - this.currentRecord.LogicalOffsetBytes;
    long val2 = this.currentRecord.LogicalLengthBytes - start;
    if (val2 <= 0L)
    {
      this.currentRecord = (LegacyImgcRecordInfo) null;
      this.currentRecordBuffer = (byte[]) null;
      return 0;
    }
    int length = (int) Math.Min((long) destination.Length, val2);
    if (string.Equals(this.currentRecord.Signature, "omg!", StringComparison.Ordinal))
    {
      destination.Slice(0, length).Clear();
    }
    else
    {
      if (this.currentRecordBuffer == null)
        throw new InvalidDataException($"Compressed imgc record #{this.currentRecord.Index} was not decoded before read.");
      this.currentRecordBuffer.AsSpan<byte>((int) start, length).CopyTo(destination.Slice(0, length));
    }
    this.logicalPosition += (long) length;
    if (this.logicalPosition >= this.currentRecord.LogicalOffsetBytes + this.currentRecord.LogicalLengthBytes)
    {
      this.currentRecord = (LegacyImgcRecordInfo) null;
      this.currentRecordBuffer = (byte[]) null;
    }
    return length;
  }

  private int FindRecordIndexForLogicalOffset(long logicalOffset)
  {
    int num1 = 0;
    int num2 = this.inspection.Records.Count - 1;
    while (num1 <= num2)
    {
      int index = num1 + (num2 - num1) / 2;
      LegacyImgcRecordInfo record = this.inspection.Records[index];
      if (logicalOffset < record.LogicalOffsetBytes)
      {
        num2 = index - 1;
      }
      else
      {
        if (logicalOffset < record.LogicalOffsetBytes + record.LogicalLengthBytes)
          return index;
        num1 = index + 1;
      }
    }
    return -1;
  }

  private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(this.disposed, (object) this);
}
