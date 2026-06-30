// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.Imgcv2.Imgcv2RecordStreamScanner
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace RawCopy.Core.Imgcv2;

internal static class Imgcv2RecordStreamScanner
{
  public static async Task<Imgcv2RecordStreamScanResult> ScanAsync(
    Stream stream,
    Imgcv2ResumableFixedHeader header,
    Imgcv2CompletionFooterTrailer? footer,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    if (!stream.CanSeek)
      throw new NotSupportedException("imgcv2 record-stream scanning requires a seekable stream.");
    long stopOffset = Imgcv2RecordStreamScanner.ResolveAppendStreamEndOffset(stream, header, footer);
    if (stopOffset < header.FirstAppendRecordOffset)
      throw new InvalidDataException("imgcv2 append-stream boundary is invalid.");
    stream.Seek(header.FirstAppendRecordOffset, SeekOrigin.Begin);
    long logicalBytesFromBlocks = 0;
    long blockRecordCount = 0;
    while (stream.Position < stopOffset)
    {
      long recordStart = stream.Position;
      Imgcv2CommonRecordHeader commonRecordHeader = await Imgcv2Serializer.ReadCommonRecordHeaderAsync(stream, cancellationToken).ConfigureAwait(false);
      if (commonRecordHeader.TotalRecordSize < 32L /*0x20*/)
        throw new InvalidDataException("Invalid imgcv2 record size.");
      long recordEnd = recordStart + commonRecordHeader.TotalRecordSize;
      if (recordEnd > stopOffset)
        throw new InvalidDataException("imgcv2 append-record stream ends in the middle of a record.");
      long payloadLength = commonRecordHeader.TotalRecordSize - 32L /*0x20*/;
      if (commonRecordHeader.RecordType == Imgcv2RecordType.Block)
      {
        Imgcv2ResumableBlockRecordHeader blockRecordHeader = await Imgcv2Serializer.ReadResumableBlockRecordPayloadHeaderAsync(stream, cancellationToken).ConfigureAwait(false);
        if (payloadLength != (long) (32U /*0x20*/ + blockRecordHeader.StoredPayloadSizeBytes))
          throw new InvalidDataException("imgcv2 block record size mismatch.");
        logicalBytesFromBlocks += (long) blockRecordHeader.RawLogicalBlockSizeBytes;
        ++blockRecordCount;
      }
      stream.Seek(recordEnd, SeekOrigin.Begin);
    }
    if (stream.Position != stopOffset)
      throw new InvalidDataException("imgcv2 append-record stream boundary is inconsistent.");
    return new Imgcv2RecordStreamScanResult(stopOffset, logicalBytesFromBlocks, blockRecordCount);
  }

  public static long ResolveAppendStreamEndOffset(
    Stream stream,
    Imgcv2ResumableFixedHeader header,
    Imgcv2CompletionFooterTrailer? footer)
  {
    long num = header.CurrentState != Imgcv2ContainerState.Completed || (object) footer == null ? (header.LatestCommittedFileAppendOffset > 0L ? header.LatestCommittedFileAppendOffset : (header.CompletionFooterTrailerOffset > 0L ? header.CompletionFooterTrailerOffset : stream.Length)) : footer.FooterMetadataOffset;
    if (num <= stream.Length)
      return num;
    throw new InvalidDataException("imgcv2 append-stream boundary points beyond the end of the file.");
  }
}
