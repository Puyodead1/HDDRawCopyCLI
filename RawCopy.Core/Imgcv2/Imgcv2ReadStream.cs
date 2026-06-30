// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.Imgcv2.Imgcv2ReadStream
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

using K4os.Compression.LZ4;
using System;
using System.Buffers;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace RawCopy.Core.Imgcv2;

public sealed class Imgcv2ReadStream : Stream
{
  private readonly Stream baseStream;
  private readonly Imgcv2ResumableFixedHeader header;
  private readonly byte[] blockBuffer;
  private readonly long appendStreamEndOffset;
  private readonly long logicalLength;
  private readonly bool allowDamagedTailZeroFill;
  private int blockOffset;
  private int blockLength;
  private long logicalPosition;
  private bool disposed;

  private Imgcv2ReadStream(
    Stream baseStream,
    Imgcv2ResumableFixedHeader header,
    long logicalLength,
    long appendStreamEndOffset,
    bool allowDamagedTailZeroFill)
  {
    this.baseStream = baseStream;
    this.header = header;
    this.logicalLength = logicalLength;
    this.appendStreamEndOffset = appendStreamEndOffset;
    this.allowDamagedTailZeroFill = allowDamagedTailZeroFill;
    this.blockBuffer = GC.AllocateUninitializedArray<byte>(header.BlockSizeBytes);
  }

  public override bool CanRead => !this.disposed;

  public override bool CanSeek => !this.disposed;

  public override bool CanWrite => false;

  public override long Length => this.logicalLength;

  public override long Position
  {
    get => this.logicalPosition;
    set => throw new NotSupportedException();
  }

  public static async Task<Imgcv2ReadStream> CreateAsync(
    Stream baseStream,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    Imgcv2ResumableFixedHeader header = await Imgcv2Serializer.ReadResumableFixedHeaderAsync(baseStream, cancellationToken).ConfigureAwait(false);
    if (header.CurrentState != Imgcv2ContainerState.Completed || header.CompletionFooterTrailerOffset <= 0L)
      throw new InvalidDataException("Only completed imgcv2 images can be opened as a source stream.");
    Imgcv2RecordStreamScanResult streamScanResult = await Imgcv2RecordStreamScanner.ScanAsync(baseStream, header, await Imgcv2Serializer.ReadCompletionFooterTrailerAsync(baseStream, header.CompletionFooterTrailerOffset, cancellationToken).ConfigureAwait(false), cancellationToken).ConfigureAwait(false);
    if (streamScanResult.LogicalBytesFromBlocks != header.LogicalImageSizeBytes)
      throw new InvalidDataException($"This imgcv2 image is structurally inconsistent. The append-record stream reconstructs {streamScanResult.LogicalBytesFromBlocks:N0} logical bytes, but the header claims {header.LogicalImageSizeBytes:N0} bytes.");
    baseStream.Seek(header.FirstAppendRecordOffset, SeekOrigin.Begin);
    Imgcv2ReadStream async = new Imgcv2ReadStream(baseStream, header, header.LogicalImageSizeBytes, streamScanResult.AppendStreamEndOffset, false);
    header = (Imgcv2ResumableFixedHeader) null;
    return async;
  }

  public static async Task<Imgcv2ReadStream> CreateCommittedAsync(
    Stream baseStream,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    Imgcv2ResumableFixedHeader header = await Imgcv2Serializer.ReadResumableFixedHeaderAsync(baseStream, cancellationToken).ConfigureAwait(false);
    long logicalLength = header.CurrentState == Imgcv2ContainerState.Completed ? header.LogicalImageSizeBytes : header.LatestCommittedTargetLogicalOffsetBytes;
    if (logicalLength < 0L)
      throw new InvalidDataException("imgcv2 committed logical length is invalid.");
    Imgcv2CompletionFooterTrailer footer = null;
    if (header.CurrentState == Imgcv2ContainerState.Completed && header.CompletionFooterTrailerOffset > 0L)
      footer = await Imgcv2Serializer.ReadCompletionFooterTrailerAsync(baseStream, header.CompletionFooterTrailerOffset, cancellationToken).ConfigureAwait(false);
    long appendStreamEndOffset = Imgcv2RecordStreamScanner.ResolveAppendStreamEndOffset(baseStream, header, footer);
    baseStream.Seek(header.FirstAppendRecordOffset, SeekOrigin.Begin);
    Imgcv2ReadStream committedAsync = new Imgcv2ReadStream(baseStream, header, logicalLength, appendStreamEndOffset, false);
    header = (Imgcv2ResumableFixedHeader) null;
    return committedAsync;
  }

  public static async Task<Imgcv2ReadStream> CreateDamagedAsync(
    Stream baseStream,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    Imgcv2ResumableFixedHeader header = await Imgcv2Serializer.ReadResumableFixedHeaderAsync(baseStream, cancellationToken).ConfigureAwait(false);
    Imgcv2CompletionFooterTrailer footer = null;
    if (header.CompletionFooterTrailerOffset > 0L && header.CompletionFooterTrailerOffset < baseStream.Length)
    {
      try
      {
        footer = await Imgcv2Serializer.ReadCompletionFooterTrailerAsync(baseStream, header.CompletionFooterTrailerOffset, cancellationToken).ConfigureAwait(false);
      }
      catch (InvalidDataException ex)
      {
        footer = (Imgcv2CompletionFooterTrailer) null;
      }
    }
    long appendStreamEndOffset = Imgcv2RecordStreamScanner.ResolveAppendStreamEndOffset(baseStream, header, footer);
    long logicalLength = header.LogicalImageSizeBytes > 0L ? header.LogicalImageSizeBytes : header.LatestCommittedTargetLogicalOffsetBytes;
    if (logicalLength < 0L)
      throw new InvalidDataException("imgcv2 damaged-source logical length is invalid.");
    baseStream.Seek(header.FirstAppendRecordOffset, SeekOrigin.Begin);
    Imgcv2ReadStream damagedAsync = new Imgcv2ReadStream(baseStream, header, logicalLength, appendStreamEndOffset, true);
    header = (Imgcv2ResumableFixedHeader) null;
    return damagedAsync;
  }

  public static async Task<Imgcv2ResumableFixedHeader> ReadHeaderAsync(
    Stream baseStream,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    return await Imgcv2Serializer.ReadResumableFixedHeaderAsync(baseStream, cancellationToken).ConfigureAwait(false);
  }

  public override void Flush() => throw new NotSupportedException();

  public override Task FlushAsync(CancellationToken cancellationToken)
  {
    throw new NotSupportedException();
  }

  public override int Read(byte[] buffer, int offset, int count)
  {
    return this.Read(buffer.AsSpan<byte>(offset, count));
  }

  public override long Seek(long offset, SeekOrigin origin)
  {
    this.ThrowIfDisposed();
    long num;
    switch (origin)
    {
      case SeekOrigin.Begin:
        num = offset;
        break;
      case SeekOrigin.Current:
        num = this.logicalPosition + offset;
        break;
      case SeekOrigin.End:
        num = this.logicalLength + offset;
        break;
      default:
        throw new ArgumentOutOfRangeException(nameof (origin));
    }
    long targetPosition = num;
    if (targetPosition < 0L || targetPosition > this.logicalLength)
      throw new IOException("Attempted to seek outside the logical imgcv2 source length.");
    if (targetPosition < this.logicalPosition)
      this.ResetToBeginning();
    this.SkipForwardTo(targetPosition);
    return this.logicalPosition;
  }

  public override void SetLength(long value) => throw new NotSupportedException();

  public override void Write(byte[] buffer, int offset, int count)
  {
    throw new NotSupportedException();
  }

  public override int Read(Span<byte> destination)
  {
    this.ThrowIfDisposed();
    if (this.logicalPosition >= this.logicalLength)
      return 0;
    int num = 0;
    while (!destination.IsEmpty && this.logicalPosition < this.logicalLength)
    {
      if (this.blockOffset >= this.blockLength)
        this.LoadNextBlockAsync(CancellationToken.None).GetAwaiter().GetResult();
      int length = Math.Min(destination.Length, this.blockLength - this.blockOffset);
      this.blockBuffer.AsSpan<byte>(this.blockOffset, length).CopyTo(destination.Slice(0, length));
      ref Span<byte> local = ref destination;
      int start = length;
      destination = local.Slice(start, local.Length - start);
      this.blockOffset += length;
      this.logicalPosition += (long) length;
      num += length;
    }
    return num;
  }

  public override async ValueTask<int> ReadAsync(
    Memory<byte> destination,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    this.ThrowIfDisposed();
    if (this.logicalPosition >= this.logicalLength)
      return 0;
    int totalRead = 0;
    while (!destination.IsEmpty && this.logicalPosition < this.logicalLength)
    {
      if (this.blockOffset >= this.blockLength)
        await this.LoadNextBlockAsync(cancellationToken).ConfigureAwait(false);
      int length = Math.Min(destination.Length, this.blockLength - this.blockOffset);
      this.blockBuffer.AsMemory<byte>(this.blockOffset, length).CopyTo(destination.Slice(0, length));
      ref Memory<byte> local = ref destination;
      int start = length;
      destination = local.Slice(start, local.Length - start);
      this.blockOffset += length;
      this.logicalPosition += (long) length;
      totalRead += length;
    }
    return totalRead;
  }

  private void ResetToBeginning()
  {
    this.baseStream.Seek(this.header.FirstAppendRecordOffset, SeekOrigin.Begin);
    this.blockOffset = 0;
    this.blockLength = 0;
    this.logicalPosition = 0L;
  }

  private void SkipForwardTo(long targetPosition)
  {
    int num;
    for (; this.logicalPosition < targetPosition; this.logicalPosition += (long) num)
    {
      if (this.blockOffset >= this.blockLength)
        this.LoadNextBlockAsync(CancellationToken.None).GetAwaiter().GetResult();
      num = (int) Math.Min(targetPosition - this.logicalPosition, (long) (this.blockLength - this.blockOffset));
      this.blockOffset += num;
    }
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

  private async Task LoadNextBlockAsync(CancellationToken cancellationToken)
  {
    while (this.baseStream.Position < this.appendStreamEndOffset)
    {
      Imgcv2CommonRecordHeader commonRecordHeader = await Imgcv2Serializer.ReadCommonRecordHeaderAsync(this.baseStream, cancellationToken).ConfigureAwait(false);
      if (commonRecordHeader.TotalRecordSize < 32L /*0x20*/)
        throw new InvalidDataException("Invalid imgcv2 record size.");
      if (this.baseStream.Position - 32L /*0x20*/ + commonRecordHeader.TotalRecordSize > this.appendStreamEndOffset)
      {
        if (!this.allowDamagedTailZeroFill || this.logicalPosition >= this.logicalLength)
          throw new InvalidDataException("imgcv2 append-record stream ends in the middle of a record.");
        this.baseStream.Seek(this.appendStreamEndOffset, SeekOrigin.Begin);
        this.blockLength = (int) Math.Min((long) this.blockBuffer.Length, this.logicalLength - this.logicalPosition);
        Array.Clear((Array) this.blockBuffer, 0, this.blockLength);
        this.blockOffset = 0;
        return;
      }
      long payloadLength = commonRecordHeader.TotalRecordSize - 32L /*0x20*/;
      switch (commonRecordHeader.RecordType)
      {
        case Imgcv2RecordType.Block:
          await this.LoadBlockPayloadAsync(payloadLength, cancellationToken).ConfigureAwait(false);
          this.blockOffset = 0;
          return;
        case Imgcv2RecordType.Checkpoint:
        case Imgcv2RecordType.SessionEvent:
        case Imgcv2RecordType.LogChunk:
        case Imgcv2RecordType.JobContext:
        case Imgcv2RecordType.HashProgress:
          await this.SkipPayloadAsync(payloadLength, cancellationToken).ConfigureAwait(false);
          continue;
        default:
          throw new InvalidDataException($"Unsupported imgcv2 record type '{commonRecordHeader.RecordType}'.");
      }
    }
    if (!this.allowDamagedTailZeroFill || this.logicalPosition >= this.logicalLength)
      throw new InvalidDataException("imgcv2 append-record stream ended before the expected logical image bytes were reconstructed.");
    this.blockLength = (int) Math.Min((long) this.blockBuffer.Length, this.logicalLength - this.logicalPosition);
    Array.Clear((Array) this.blockBuffer, 0, this.blockLength);
    this.blockOffset = 0;
  }

  private async Task LoadBlockPayloadAsync(long payloadLength, CancellationToken cancellationToken)
  {
    if (payloadLength < 32L /*0x20*/)
      throw new InvalidDataException("imgcv2 block record payload is too small.");
    Imgcv2ResumableBlockRecordHeader blockHeader = await Imgcv2Serializer.ReadResumableBlockRecordPayloadHeaderAsync(this.baseStream, cancellationToken).ConfigureAwait(false);
    int rawLength = checked ((int) blockHeader.RawLogicalBlockSizeBytes);
    if (rawLength <= 0 || rawLength > this.blockBuffer.Length)
      throw new InvalidDataException($"Invalid imgcv2 block size {rawLength}.");
    switch (blockHeader.EncodingType)
    {
      case Imgcv2BlockEncodingType.Raw:
        if ((int) blockHeader.StoredPayloadSizeBytes != (int) blockHeader.RawLogicalBlockSizeBytes)
          throw new InvalidDataException("imgcv2 raw block payload size mismatch.");
        await Imgcv2ReadStream.FillBufferAsync(this.baseStream, this.blockBuffer.AsMemory<byte>(0, rawLength), cancellationToken).ConfigureAwait(false);
        this.blockLength = rawLength;
        break;
      case Imgcv2BlockEncodingType.Zero:
        Array.Clear((Array) this.blockBuffer, 0, rawLength);
        this.blockLength = rawLength;
        break;
      case Imgcv2BlockEncodingType.FillFF:
        this.blockBuffer.AsSpan<byte>(0, rawLength).Fill(byte.MaxValue);
        this.blockLength = rawLength;
        break;
      case Imgcv2BlockEncodingType.Lz4:
        int compressedLength = checked ((int) blockHeader.StoredPayloadSizeBytes);
        byte[] rented = ArrayPool<byte>.Shared.Rent(compressedLength);
        try
        {
          await Imgcv2ReadStream.FillBufferAsync(this.baseStream, rented.AsMemory<byte>(0, compressedLength), cancellationToken).ConfigureAwait(false);
          int num = LZ4Codec.Decode((ReadOnlySpan<byte>) rented.AsSpan<byte>(0, compressedLength), this.blockBuffer.AsSpan<byte>(0, rawLength));
          this.blockLength = num == rawLength ? rawLength : throw new InvalidDataException($"imgcv2 lz4 block decoded {num} bytes, expected {rawLength}.");
          break;
        }
        finally
        {
          ArrayPool<byte>.Shared.Return(rented);
        }
      default:
        throw new InvalidDataException($"Unsupported imgcv2 block encoding type '{blockHeader.EncodingType}'.");
    }
    if (payloadLength != (long) (32U /*0x20*/ + blockHeader.StoredPayloadSizeBytes))
      throw new InvalidDataException("imgcv2 block record size mismatch.");
    blockHeader = (Imgcv2ResumableBlockRecordHeader) null;
  }

  private async Task SkipPayloadAsync(long payloadLength, CancellationToken cancellationToken)
  {
    byte[] rented;
    if (payloadLength == 0L)
      rented = (byte[]) null;
    else if (this.baseStream.CanSeek)
    {
      this.baseStream.Seek(payloadLength, SeekOrigin.Current);
      rented = (byte[]) null;
    }
    else
    {
      rented = ArrayPool<byte>.Shared.Rent(65536 /*0x010000*/);
      try
      {
        int chunk;
        for (long remaining = payloadLength; remaining > 0L; remaining -= (long) chunk)
        {
          chunk = (int) Math.Min((long) rented.Length, remaining);
          await Imgcv2ReadStream.FillBufferAsync(this.baseStream, rented.AsMemory<byte>(0, chunk), cancellationToken).ConfigureAwait(false);
        }
        rented = (byte[]) null;
      }
      finally
      {
        ArrayPool<byte>.Shared.Return(rented);
      }
    }
  }

  private static async Task FillBufferAsync(
    Stream stream,
    Memory<byte> buffer,
    CancellationToken cancellationToken)
  {
    int num;
    for (int totalRead = 0; totalRead < buffer.Length; totalRead += num)
    {
      Stream stream1 = stream;
      ref Memory<byte> local = ref buffer;
      int start = totalRead;
      Memory<byte> buffer1 = local.Slice(start, local.Length - start);
      CancellationToken cancellationToken1 = cancellationToken;
      num = await stream1.ReadAsync(buffer1, cancellationToken1).ConfigureAwait(false);
      if (num <= 0)
        throw new EndOfStreamException("Unexpected end of imgcv2 stream.");
    }
  }

  private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(this.disposed, (object) this);
}
