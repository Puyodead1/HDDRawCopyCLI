// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.LegacyImgc.LegacyImgcContainerReader
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace RawCopy.Core.LegacyImgc;

public static class LegacyImgcContainerReader
{
  public static async Task<LegacyImgcInspectionResult> InspectAsync(
    string path,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    string fullPath = Path.GetFullPath(path);
    await using (FileStream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 1048576 /*0x100000*/, FileOptions.SequentialScan))
      return await LegacyImgcContainerReader.InspectAsync((Stream) stream, fullPath, cancellationToken).ConfigureAwait(false);
    throw null;
  }

  public static async Task<LegacyImgcInspectionResult> InspectAsync(
    Stream stream,
    string displayPath = "<stream>",
    CancellationToken cancellationToken = default (CancellationToken))
  {
    if (!stream.CanSeek)
      throw new NotSupportedException("Legacy imgc inspection requires a seekable stream.");
    if (stream.Length < 4096L /*0x1000*/)
      throw new InvalidDataException("imgc file is smaller than the fixed 4096-byte legacy header.");
    stream.Position = 0L;
    byte[] header = new byte[4096 /*0x1000*/];
    ConfiguredTaskAwaitable configuredTaskAwaitable = LegacyImgcContainerReader.ReadExactlyAsync(stream, header, 0, header.Length, cancellationToken, "legacy imgc fixed header").ConfigureAwait(false);
    await configuredTaskAwaitable;
    string headerPreview = Encoding.ASCII.GetString(header, 0, Math.Min(64 /*0x40*/, header.Length)).TrimEnd(char.MinValue, ' ');
    List<LegacyImgcRecordInfo> records = new List<LegacyImgcRecordInfo>();
    byte[] recordHeader = new byte[8];
    int zeroCount = 0;
    int compressedCount = 0;
    long logicalBytes = 0;
    int index = 0;
    while (stream.Position < stream.Length)
    {
      long recordOffset = stream.Position;
      configuredTaskAwaitable = LegacyImgcContainerReader.ReadExactlyAsync(stream, recordHeader, 0, recordHeader.Length, cancellationToken, $"imgc record header at offset {recordOffset:N0}").ConfigureAwait(false);
      await configuredTaskAwaitable;
      string signature = Encoding.ASCII.GetString(recordHeader, 0, 4);
      int recordLength = checked ((int) BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) recordHeader.AsSpan<byte>(4, 4)));
      if (recordLength < 8)
        throw new InvalidDataException($"Invalid imgc record length {recordLength} at offset {recordOffset:N0}.");
      int payloadLength = recordLength - 8;
      long payloadOffset = stream.Position;
      if (payloadOffset + (long) payloadLength > stream.Length)
        throw new InvalidDataException($"imgc record at offset {recordOffset:N0} extends beyond end of file.");
      long num;
      switch (signature)
      {
        case "omg!":
          num = await LegacyImgcContainerReader.ReadZeroLogicalLengthAsync(stream, recordOffset, cancellationToken).ConfigureAwait(false);
          break;
        case "lol!":
          num = (long) LegacySynLzoDecoder.GetDecompressedLength((ReadOnlySpan<byte>) await LegacyImgcContainerReader.ReadPrefixAsync(stream, payloadLength, cancellationToken).ConfigureAwait(false));
          break;
        default:
          throw new InvalidDataException($"Unsupported imgc record signature '{signature}' at offset {recordOffset:N0}.");
      }
      long LogicalLengthBytes = num;
      if (string.Equals(signature, "omg!", StringComparison.Ordinal))
        ++zeroCount;
      else
        ++compressedCount;
      records.Add(new LegacyImgcRecordInfo(index, signature, recordOffset, payloadOffset, recordLength, payloadLength, logicalBytes, LogicalLengthBytes));
      logicalBytes += LogicalLengthBytes;
      stream.Position = payloadOffset + (long) payloadLength;
      ++index;
      signature = (string) null;
    }
    LegacyImgcInspectionResult inspectionResult = new LegacyImgcInspectionResult(displayPath, 4096 /*0x1000*/, headerPreview, records.Count, zeroCount, compressedCount, logicalBytes, (IReadOnlyList<LegacyImgcRecordInfo>) records);
    header = (byte[]) null;
    headerPreview = (string) null;
    records = (List<LegacyImgcRecordInfo>) null;
    recordHeader = (byte[]) null;
    return inspectionResult;
  }

  private static async Task<long> ReadZeroLogicalLengthAsync(
    Stream stream,
    long recordOffset,
    CancellationToken cancellationToken)
  {
    byte[] buffer = new byte[8];
    await LegacyImgcContainerReader.ReadExactlyAsync(stream, buffer, 0, buffer.Length, cancellationToken, $"zero-block logical length at offset {recordOffset:N0}").ConfigureAwait(false);
    long num1 = BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer);
    long num2 = num1 >= 0L ? num1 : throw new InvalidDataException($"Zero-block imgc record at offset {recordOffset:N0} declared a negative logical length.");
    buffer = (byte[]) null;
    return num2;
  }

  private static async Task<byte[]> ReadPrefixAsync(
    Stream stream,
    int payloadLength,
    CancellationToken cancellationToken)
  {
    byte[] buffer = new byte[Math.Min(payloadLength, 4)];
    await LegacyImgcContainerReader.ReadExactlyAsync(stream, buffer, 0, buffer.Length, cancellationToken, "legacy SynLZO length prefix").ConfigureAwait(false);
    byte[] numArray = buffer;
    buffer = (byte[]) null;
    return numArray;
  }

  internal static async Task ReadExactlyAsync(
    Stream stream,
    byte[] buffer,
    int offset,
    int count,
    CancellationToken cancellationToken,
    string label)
  {
    int num;
    for (; count > 0; count -= num)
    {
      num = await stream.ReadAsync(buffer.AsMemory<byte>(offset, count), cancellationToken).ConfigureAwait(false);
      if (num <= 0)
        throw new InvalidDataException($"Unexpected end of file while reading {label}.");
      offset += num;
    }
  }
}
