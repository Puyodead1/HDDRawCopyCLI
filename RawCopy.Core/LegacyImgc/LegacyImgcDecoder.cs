// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.LegacyImgc.LegacyImgcDecoder
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace RawCopy.Core.LegacyImgc;

public static class LegacyImgcDecoder
{
  private const int ZeroWriteBufferSize = 65536 /*0x010000*/;

  public static async Task DecodeFileAsync(
    string imgcPath,
    string outputPath,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    string fullPath = Path.GetFullPath(imgcPath);
    string fullOutputPath = Path.GetFullPath(outputPath);
    string directoryName = Path.GetDirectoryName(fullOutputPath);
    if (!string.IsNullOrWhiteSpace(directoryName))
        Directory.CreateDirectory(directoryName);
    FileStream input = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 1048576 /*0x100000*/, FileOptions.SequentialScan);
    FileStream output;
    LegacyImgcInspectionResult inspection = await LegacyImgcContainerReader.InspectAsync((Stream) input, fullPath, cancellationToken).ConfigureAwait(false);
    output = new FileStream(fullOutputPath, FileMode.Create, FileAccess.Write, FileShare.None, 1048576 /*0x100000*/, FileOptions.SequentialScan);
    await LegacyImgcDecoder.DecodeToAsync((Stream) input, inspection, (Stream) output, cancellationToken).ConfigureAwait(false);
    await output.FlushAsync(cancellationToken).ConfigureAwait(false);
    if (output != null)
    await output.DisposeAsync();
    
    if (input != null)
        await input.DisposeAsync();
  }

  public static async Task DecodeToAsync(
    Stream input,
    LegacyImgcInspectionResult inspection,
    Stream output,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    ArgumentNullException.ThrowIfNull((object) input, nameof (input));
    ArgumentNullException.ThrowIfNull((object) inspection, nameof (inspection));
    ArgumentNullException.ThrowIfNull((object) output, nameof (output));
    if (!input.CanSeek)
      throw new NotSupportedException("Legacy imgc decoding requires a seekable source stream.");
    byte[] zeroBuffer = new byte[65536 /*0x010000*/];
    foreach (LegacyImgcRecordInfo record in (IEnumerable<LegacyImgcRecordInfo>) inspection.Records)
    {
      switch (record.Signature)
      {
        case "omg!":
          await LegacyImgcDecoder.WriteZeroRecordAsync(output, zeroBuffer, input, record, cancellationToken).ConfigureAwait(false);
          continue;
        case "lol!":
          await output.WriteAsync((ReadOnlyMemory<byte>) await LegacyImgcDecoder.DecodeCompressedRecordAsync(input, record, cancellationToken).ConfigureAwait(false), cancellationToken).ConfigureAwait(false);
          continue;
        default:
          throw new InvalidDataException($"Unsupported imgc record signature '{record.Signature}' at offset {record.FileOffsetBytes:N0}.");
      }
    }
  }

  internal static async Task<byte[]> DecodeCompressedRecordAsync(
    Stream input,
    LegacyImgcRecordInfo record,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    if (!string.Equals(record.Signature, "lol!", StringComparison.Ordinal))
      throw new InvalidOperationException($"Record #{record.Index} is not a compressed legacy imgc block.");
    byte[] numArray = LegacySynLzoDecoder.Decompress((ReadOnlySpan<byte>) await LegacyImgcDecoder.ReadRecordPayloadAsync(input, record, cancellationToken).ConfigureAwait(false));
    if ((long) numArray.Length != record.LogicalLengthBytes)
      throw new InvalidDataException($"Compressed imgc record #{record.Index} decoded {(long) numArray.Length:N0} bytes instead of the declared {record.LogicalLengthBytes:N0} bytes.");
    return numArray;
  }

  private static async Task<byte[]> ReadRecordPayloadAsync(
    Stream input,
    LegacyImgcRecordInfo record,
    CancellationToken cancellationToken)
  {
    input.Seek(record.PayloadOffsetBytes, SeekOrigin.Begin);
    byte[] payload = GC.AllocateUninitializedArray<byte>(record.PayloadLengthBytes);
    await LegacyImgcContainerReader.ReadExactlyAsync(input, payload, 0, payload.Length, cancellationToken, $"imgc record payload at offset {record.PayloadOffsetBytes:N0}").ConfigureAwait(false);
    byte[] numArray = payload;
    payload = (byte[]) null;
    return numArray;
  }

  private static async Task WriteZeroRecordAsync(
    Stream output,
    byte[] zeroBuffer,
    Stream input,
    LegacyImgcRecordInfo record,
    CancellationToken cancellationToken)
  {
    input.Seek(record.PayloadOffsetBytes, SeekOrigin.Begin);
    byte[] lengthBuffer = new byte[8];
    await LegacyImgcContainerReader.ReadExactlyAsync(input, lengthBuffer, 0, lengthBuffer.Length, cancellationToken, $"zero-block logical length at offset {record.FileOffsetBytes:N0}").ConfigureAwait(false);
    long zeroLength = BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) lengthBuffer);
    if (zeroLength < 0L)
      throw new InvalidDataException($"Zero-block imgc record at offset {record.FileOffsetBytes:N0} declared a negative logical length.");
    int chunk;
    for (; zeroLength > 0L; zeroLength -= (long) chunk)
    {
      chunk = (int) Math.Min((long) zeroBuffer.Length, zeroLength);
      await output.WriteAsync((ReadOnlyMemory<byte>) zeroBuffer.AsMemory<byte>(0, chunk), cancellationToken).ConfigureAwait(false);
    }
    lengthBuffer = (byte[]) null;
  }
}
