// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.Imgcv2.Imgcv2Serializer
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace RawCopy.Core.Imgcv2;

public static class Imgcv2Serializer
{
  public static async Task WriteFixedHeaderAsync(
    Stream stream,
    Imgcv2FixedHeader header,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    Imgcv2Serializer.ValidateFixedHeader(header);
    byte[] numArray = new byte[128 /*0x80*/];
    Imgcv2Constants.HeaderMagic.Span.CopyTo(numArray.AsSpan<byte>(0, 8));
    BinaryPrimitives.WriteUInt16LittleEndian(numArray.AsSpan<byte>(8, 2), (ushort) 2);
    BinaryPrimitives.WriteUInt16LittleEndian(numArray.AsSpan<byte>(10, 2), (ushort) 0);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(12, 4), 128U /*0x80*/);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(16 /*0x10*/, 4), (uint) header.Flags);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(20, 4), checked ((uint) header.BlockSizeBytes));
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(24, 4), (uint) header.CompressionAlgorithm);
    BinaryPrimitives.WriteUInt16LittleEndian(numArray.AsSpan<byte>(28, 2), header.ZeroPrecheckBytes);
    BinaryPrimitives.WriteUInt16LittleEndian(numArray.AsSpan<byte>(30, 2), header.SampleSizeBytes);
    BinaryPrimitives.WriteUInt16LittleEndian(numArray.AsSpan<byte>(32 /*0x20*/, 2), header.SampleCompressedThresholdBytes);
    BinaryPrimitives.WriteUInt16LittleEndian(numArray.AsSpan<byte>(34, 2), header.CompressionFallbackThresholdPercent);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(36, 8), header.LogicalImageSizeBytes);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(44, 8), header.LogicalBlockCount);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(52, 8), header.SessionStartUnixMilliseconds);
    header.SessionId.TryWriteBytes(numArray.AsSpan<byte>(60, 16 /*0x10*/));
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(76, 8), header.HeaderMetadataOffset);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(84, 8), header.HeaderMetadataLength);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(92, 8), header.FirstBlockRecordOffset);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(100, 8), header.FooterTrailerOffset);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(108, 4), header.SourceLogicalSectorSize);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(112 /*0x70*/, 4), header.TargetLogicalSectorSize);
    await stream.WriteAsync((ReadOnlyMemory<byte>) numArray, cancellationToken).ConfigureAwait(false);
  }

  public static async Task<Imgcv2FixedHeader> ReadFixedHeaderAsync(
    Stream stream,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    byte[] buffer = new byte[128 /*0x80*/];
    await Imgcv2Serializer.FillBufferAsync(stream, buffer, cancellationToken).ConfigureAwait(false);
    Imgcv2Serializer.ValidateMagic((ReadOnlySpan<byte>) buffer.AsSpan<byte>(0, 8), Imgcv2Constants.HeaderMagic.Span, "imgcv2 header");
    ushort num1 = BinaryPrimitives.ReadUInt16LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(8, 2));
    ushort num2 = BinaryPrimitives.ReadUInt16LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(10, 2));
    if (num1 != (ushort) 2 || num2 != (ushort) 0)
      throw new InvalidDataException($"Unsupported imgcv2 version {num1}.{num2}.");
    uint num3 = BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(12, 4));
    if (num3 != 128U /*0x80*/)
      throw new InvalidDataException($"Unexpected imgcv2 fixed header size {num3}.");
    Imgcv2FixedHeader imgcv2FixedHeader = new Imgcv2FixedHeader((Imgcv2HeaderFlags) BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(16 /*0x10*/, 4)), checked ((int) BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(20, 4))), (Imgcv2CompressionAlgorithm) BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(24, 4)), BinaryPrimitives.ReadUInt16LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(28, 2)), BinaryPrimitives.ReadUInt16LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(30, 2)), BinaryPrimitives.ReadUInt16LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(32 /*0x20*/, 2)), BinaryPrimitives.ReadUInt16LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(34, 2)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(36, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(44, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(52, 8)), new Guid((ReadOnlySpan<byte>) buffer.AsSpan<byte>(60, 16 /*0x10*/)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(76, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(84, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(92, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(100, 8)), BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(108, 4)), BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(112 /*0x70*/, 4)));
    buffer = (byte[]) null;
    return imgcv2FixedHeader;
  }

  public static async Task<long> WriteMetadataContainerAsync(
    Stream stream,
    Imgcv2MetadataContainer container,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    ArgumentNullException.ThrowIfNull((object) container, nameof (container));
    List<Imgcv2MetadataSection> sectionList = (container.Sections ?? throw new ArgumentNullException(nameof (container))).ToList<Imgcv2MetadataSection>();
    long containerSize = checked (32L /*0x20*/ + (long) sectionList.Count * 32L /*0x20*/ + sectionList.Sum<Imgcv2MetadataSection>((Func<Imgcv2MetadataSection, long>) (section => (long) section.Payload.Length)));
    byte[] numArray1 = new byte[32 /*0x20*/];
    BinaryPrimitives.WriteUInt32LittleEndian(numArray1.AsSpan<byte>(0, 4), checked ((uint) sectionList.Count));
    BinaryPrimitives.WriteUInt32LittleEndian(numArray1.AsSpan<byte>(4, 4), 32U /*0x20*/);
    BinaryPrimitives.WriteInt64LittleEndian(numArray1.AsSpan<byte>(8, 8), containerSize);
    await stream.WriteAsync((ReadOnlyMemory<byte>) numArray1, cancellationToken).ConfigureAwait(false);
    int payloadOffset = 32 /*0x20*/ + sectionList.Count * 32 /*0x20*/;
    foreach (Imgcv2MetadataSection section in sectionList)
    {
      byte[] numArray2 = new byte[32 /*0x20*/];
      BinaryPrimitives.WriteUInt32LittleEndian(numArray2.AsSpan<byte>(0, 4), (uint) section.SectionType);
      BinaryPrimitives.WriteUInt16LittleEndian(numArray2.AsSpan<byte>(4, 2), section.SectionVersion);
      BinaryPrimitives.WriteUInt16LittleEndian(numArray2.AsSpan<byte>(6, 2), (ushort) section.Flags);
      BinaryPrimitives.WriteInt64LittleEndian(numArray2.AsSpan<byte>(8, 8), (long) payloadOffset);
      BinaryPrimitives.WriteInt64LittleEndian(numArray2.AsSpan<byte>(16 /*0x10*/, 8), (long) section.Payload.Length);
      await stream.WriteAsync((ReadOnlyMemory<byte>) numArray2, cancellationToken).ConfigureAwait(false);
      payloadOffset += section.Payload.Length;
    }
    foreach (Imgcv2MetadataSection imgcv2MetadataSection in sectionList)
      await stream.WriteAsync((ReadOnlyMemory<byte>) imgcv2MetadataSection.Payload, cancellationToken).ConfigureAwait(false);
    long num = containerSize;
    sectionList = (List<Imgcv2MetadataSection>) null;
    return num;
  }

  public static async Task<Imgcv2MetadataContainer> ReadMetadataContainerAsync(
    Stream stream,
    long offset,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    if (!stream.CanSeek)
      throw new NotSupportedException("Metadata container reads require a seekable stream.");
    stream.Seek(offset, SeekOrigin.Begin);
    byte[] headerBuffer = new byte[32 /*0x20*/];
    await Imgcv2Serializer.FillBufferAsync(stream, headerBuffer, cancellationToken).ConfigureAwait(false);
    int sectionCount = checked ((int) BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) headerBuffer.AsSpan<byte>(0, 4)));
    uint num = BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) headerBuffer.AsSpan<byte>(4, 4));
    if (num != 32U /*0x20*/)
      throw new InvalidDataException($"Unexpected imgcv2 metadata directory entry size {num}.");
    List<Imgcv2MetadataDirectoryEntry> entries = new List<Imgcv2MetadataDirectoryEntry>(sectionCount);
    byte[] directoryBuffer;
    for (int index = 0; index < sectionCount; ++index)
    {
      directoryBuffer = new byte[32 /*0x20*/];
      await Imgcv2Serializer.FillBufferAsync(stream, directoryBuffer, cancellationToken).ConfigureAwait(false);
      entries.Add(new Imgcv2MetadataDirectoryEntry((Imgcv2SectionType) BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) directoryBuffer.AsSpan<byte>(0, 4)), BinaryPrimitives.ReadUInt16LittleEndian((ReadOnlySpan<byte>) directoryBuffer.AsSpan<byte>(4, 2)), (Imgcv2SectionFlags) BinaryPrimitives.ReadUInt16LittleEndian((ReadOnlySpan<byte>) directoryBuffer.AsSpan<byte>(6, 2)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) directoryBuffer.AsSpan<byte>(8, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) directoryBuffer.AsSpan<byte>(16 /*0x10*/, 8))));
      directoryBuffer = (byte[]) null;
    }
    List<Imgcv2MetadataSection> sections = new List<Imgcv2MetadataSection>(sectionCount);
    foreach (Imgcv2MetadataDirectoryEntry entry in entries)
    {
      stream.Seek(offset + entry.PayloadOffset, SeekOrigin.Begin);
      directoryBuffer = new byte[checked ((int) entry.PayloadLength)];
      await Imgcv2Serializer.FillBufferAsync(stream, directoryBuffer, cancellationToken).ConfigureAwait(false);
      sections.Add(new Imgcv2MetadataSection(entry.SectionType, entry.SectionVersion, entry.Flags, directoryBuffer));
      directoryBuffer = (byte[]) null;
    }
    Imgcv2MetadataContainer metadataContainer = new Imgcv2MetadataContainer((IReadOnlyList<Imgcv2MetadataSection>) sections);
    headerBuffer = (byte[]) null;
    entries = (List<Imgcv2MetadataDirectoryEntry>) null;
    sections = (List<Imgcv2MetadataSection>) null;
    return metadataContainer;
  }

  public static async Task WriteBlockRecordHeaderAsync(
    Stream stream,
    Imgcv2BlockRecordHeader header,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    Imgcv2Serializer.ValidateBlockRecordHeader(header);
    byte[] numArray = new byte[32 /*0x20*/];
    Imgcv2Constants.BlockRecordMagic.Span.CopyTo(numArray.AsSpan<byte>(0, 4));
    numArray[4] = (byte) header.EncodingType;
    numArray[5] = checked ((byte) (uint) header.CompressionAlgorithm);
    BinaryPrimitives.WriteUInt16LittleEndian(numArray.AsSpan<byte>(6, 2), (ushort) header.Flags);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(8, 4), header.LogicalBlockIndex);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(12, 4), header.RawLogicalBlockSizeBytes);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(16 /*0x10*/, 4), header.StoredPayloadSizeBytes);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(20, 4), header.PayloadCrc32);
    await stream.WriteAsync((ReadOnlyMemory<byte>) numArray, cancellationToken).ConfigureAwait(false);
  }

  public static async Task<Imgcv2BlockRecordHeader> ReadBlockRecordHeaderAsync(
    Stream stream,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    byte[] buffer = new byte[32 /*0x20*/];
    await Imgcv2Serializer.FillBufferAsync(stream, buffer, cancellationToken).ConfigureAwait(false);
    Imgcv2Serializer.ValidateMagic((ReadOnlySpan<byte>) buffer.AsSpan<byte>(0, 4), Imgcv2Constants.BlockRecordMagic.Span, "imgcv2 block record");
    Imgcv2BlockRecordHeader blockRecordHeader = new Imgcv2BlockRecordHeader((Imgcv2BlockEncodingType) buffer[4], (Imgcv2CompressionAlgorithm) buffer[5], (Imgcv2BlockRecordFlags) BinaryPrimitives.ReadUInt16LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(6, 2)), BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(8, 4)), BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(12, 4)), BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(16 /*0x10*/, 4)), BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(20, 4)));
    buffer = (byte[]) null;
    return blockRecordHeader;
  }

  public static async Task WriteFooterTrailerAsync(
    Stream stream,
    Imgcv2FooterTrailer trailer,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    byte[] numArray = new byte[112 /*0x70*/];
    Imgcv2Constants.FooterMagic.Span.CopyTo(numArray.AsSpan<byte>(0, 8));
    BinaryPrimitives.WriteUInt16LittleEndian(numArray.AsSpan<byte>(8, 2), (ushort) 2);
    BinaryPrimitives.WriteUInt16LittleEndian(numArray.AsSpan<byte>(10, 2), (ushort) 0);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(12, 4), 112U /*0x70*/);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(16 /*0x10*/, 4), (uint) trailer.FinalStatus);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(20, 4), (uint) trailer.Flags);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(24, 8), trailer.SessionStopUnixMilliseconds);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(32 /*0x20*/, 8), trailer.ElapsedMilliseconds);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(40, 8), trailer.AverageBytesPerSecond);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(48 /*0x30*/, 8), trailer.FooterMetadataOffset);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(56, 8), trailer.FooterMetadataLength);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(64 /*0x40*/, 8), trailer.TotalBlockRecordCount);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(72, 8), trailer.ZeroBlockCount);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(80 /*0x50*/, 8), trailer.FillFFBlockCount);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(88, 8), trailer.RawBlockCount);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(96 /*0x60*/, 8), trailer.Lz4BlockCount);
    Imgcv2Constants.FooterEndMagic.Span.CopyTo(numArray.AsSpan<byte>(104, 8));
    await stream.WriteAsync((ReadOnlyMemory<byte>) numArray, cancellationToken).ConfigureAwait(false);
  }

  public static async Task<Imgcv2FooterTrailer> ReadFooterTrailerAsync(
    Stream stream,
    long offset,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    if (!stream.CanSeek)
      throw new NotSupportedException("Footer trailer reads require a seekable stream.");
    stream.Seek(offset, SeekOrigin.Begin);
    byte[] buffer = new byte[112 /*0x70*/];
    await Imgcv2Serializer.FillBufferAsync(stream, buffer, cancellationToken).ConfigureAwait(false);
    Imgcv2Serializer.ValidateMagic((ReadOnlySpan<byte>) buffer.AsSpan<byte>(0, 8), Imgcv2Constants.FooterMagic.Span, "imgcv2 footer");
    Imgcv2Serializer.ValidateMagic((ReadOnlySpan<byte>) buffer.AsSpan<byte>(104, 8), Imgcv2Constants.FooterEndMagic.Span, "imgcv2 footer end marker");
    uint num = BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(12, 4));
    if (num != 112U /*0x70*/)
      throw new InvalidDataException($"Unexpected imgcv2 footer trailer size {num}.");
    Imgcv2FooterTrailer imgcv2FooterTrailer = new Imgcv2FooterTrailer((Imgcv2FinalStatus) BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(16 /*0x10*/, 4)), (Imgcv2FooterFlags) BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(20, 4)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(24, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(32 /*0x20*/, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(40, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(48 /*0x30*/, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(56, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(64 /*0x40*/, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(72, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(80 /*0x50*/, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(88, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(96 /*0x60*/, 8)));
    buffer = (byte[]) null;
    return imgcv2FooterTrailer;
  }

  public static Imgcv2MetadataSection CreateJsonSection(
    Imgcv2SectionType sectionType,
    string json,
    ushort sectionVersion = 1)
  {
    ArgumentException.ThrowIfNullOrWhiteSpace(json, nameof (json));
    return new Imgcv2MetadataSection(sectionType, sectionVersion, Imgcv2SectionFlags.None, Imgcv2Constants.TextEncoding.GetBytes(json));
  }

  public static Imgcv2MetadataSection CreateTextSection(
    Imgcv2SectionType sectionType,
    string text,
    ushort sectionVersion = 1)
  {
    ArgumentNullException.ThrowIfNull((object) text, nameof (text));
    return new Imgcv2MetadataSection(sectionType, sectionVersion, Imgcv2SectionFlags.None, Imgcv2Constants.TextEncoding.GetBytes(text));
  }

  public static async Task WriteResumableFixedHeaderAsync(
    Stream stream,
    Imgcv2ResumableFixedHeader header,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    Imgcv2Serializer.ValidateResumableFixedHeader(header);
    ushort num1 = header.FormatMajorVersion == (ushort) 0 ? (ushort) 2 : header.FormatMajorVersion;
    ushort num2 = header.FormatMinorVersion != (ushort) 0 || header.FormatMajorVersion != (ushort) 0 ? header.FormatMinorVersion : (ushort) 2;
    byte[] numArray = new byte[208 /*0xD0*/];
    Imgcv2Constants.HeaderMagic.Span.CopyTo(numArray.AsSpan<byte>(0, 8));
    BinaryPrimitives.WriteUInt16LittleEndian(numArray.AsSpan<byte>(8, 2), num1);
    BinaryPrimitives.WriteUInt16LittleEndian(numArray.AsSpan<byte>(10, 2), num2);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(12, 4), 208U /*0xD0*/);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(16 /*0x10*/, 4), (uint) header.Flags);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(20, 4), (uint) header.CurrentState);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(24, 4), checked ((uint) header.BlockSizeBytes));
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(28, 4), (uint) header.CompressionAlgorithm);
    BinaryPrimitives.WriteUInt16LittleEndian(numArray.AsSpan<byte>(32 /*0x20*/, 2), header.ZeroPrecheckBytes);
    BinaryPrimitives.WriteUInt16LittleEndian(numArray.AsSpan<byte>(34, 2), header.SampleSizeBytes);
    BinaryPrimitives.WriteUInt16LittleEndian(numArray.AsSpan<byte>(36, 2), header.SampleCompressedThresholdBytes);
    BinaryPrimitives.WriteUInt16LittleEndian(numArray.AsSpan<byte>(38, 2), header.CompressionFallbackThresholdPercent);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(40, 8), header.LogicalImageSizeBytes);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(48 /*0x30*/, 8), header.LogicalBlockCount);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(56, 8), header.SessionStartUnixMilliseconds);
    header.SessionId.TryWriteBytes(numArray.AsSpan<byte>(64 /*0x40*/, 16 /*0x10*/));
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(80 /*0x50*/, 8), header.HeaderMetadataOffset);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(88, 8), header.HeaderMetadataLength);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(96 /*0x60*/, 8), header.FirstAppendRecordOffset);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(104, 8), header.LatestCheckpointRecordOffset);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(112 /*0x70*/, 8), header.LatestCommittedSourceOffsetBytes);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(120, 8), header.LatestCommittedTargetLogicalOffsetBytes);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(128 /*0x80*/, 8), header.LatestCommittedLogicalBlockIndex);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(136, 8), header.LatestCommittedFileAppendOffset);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(144 /*0x90*/, 8), header.CompletionFooterTrailerOffset);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(152, 4), header.SourceLogicalSectorSize);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(156, 4), header.TargetLogicalSectorSize);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(160 /*0xA0*/, 8), header.SourceStartOffsetBytes);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(168, 8), header.TargetStartOffsetBytes);
    header.AcquisitionId.TryWriteBytes(numArray.AsSpan<byte>(176 /*0xB0*/, 16 /*0x10*/));
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(192 /*0xC0*/, 8), header.LatestJobContextRecordOffset);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(200, 8), header.LatestJobContextRevision);
    await stream.WriteAsync((ReadOnlyMemory<byte>) numArray, cancellationToken).ConfigureAwait(false);
  }

  public static async Task<Imgcv2ResumableFixedHeader> ReadResumableFixedHeaderAsync(
    Stream stream,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    byte[] buffer = new byte[208 /*0xD0*/];
    await Imgcv2Serializer.FillBufferAsync(stream, buffer, cancellationToken).ConfigureAwait(false);
    Imgcv2Serializer.ValidateMagic((ReadOnlySpan<byte>) buffer.AsSpan<byte>(0, 8), Imgcv2Constants.HeaderMagic.Span, "imgcv2 header");
    ushort num1 = BinaryPrimitives.ReadUInt16LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(8, 2));
    ushort num2 = BinaryPrimitives.ReadUInt16LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(10, 2));
    if (num1 != (ushort) 2 && num1 != (ushort) 4)
      throw new InvalidDataException($"Unsupported imgcv2 major version {num1}.{num2}.");
    uint num3 = BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(12, 4));
    if (num3 != 208U /*0xD0*/)
      throw new InvalidDataException($"Unexpected resumable imgcv2 fixed header size {num3}.");
    Imgcv2ResumableFixedHeader resumableFixedHeader = new Imgcv2ResumableFixedHeader((Imgcv2HeaderFlags) BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(16 /*0x10*/, 4)), (Imgcv2ContainerState) BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(20, 4)), checked ((int) BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(24, 4))), (Imgcv2CompressionAlgorithm) BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(28, 4)), BinaryPrimitives.ReadUInt16LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(32 /*0x20*/, 2)), BinaryPrimitives.ReadUInt16LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(34, 2)), BinaryPrimitives.ReadUInt16LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(36, 2)), BinaryPrimitives.ReadUInt16LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(38, 2)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(40, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(48 /*0x30*/, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(56, 8)), new Guid((ReadOnlySpan<byte>) buffer.AsSpan<byte>(64 /*0x40*/, 16 /*0x10*/)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(80 /*0x50*/, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(88, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(96 /*0x60*/, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(104, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(112 /*0x70*/, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(120, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(128 /*0x80*/, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(136, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(144 /*0x90*/, 8)), BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(152, 4)), BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(156, 4)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(160 /*0xA0*/, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(168, 8)), new Guid((ReadOnlySpan<byte>) buffer.AsSpan<byte>(176 /*0xB0*/, 16 /*0x10*/)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(192 /*0xC0*/, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(200, 8)))
    {
      FormatMajorVersion = num1,
      FormatMinorVersion = num2
    };
    buffer = (byte[]) null;
    return resumableFixedHeader;
  }

  public static async Task WriteCommonRecordHeaderAsync(
    Stream stream,
    Imgcv2CommonRecordHeader header,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    byte[] numArray = new byte[32 /*0x20*/];
    Imgcv2Constants.CommonRecordMagic.Span.CopyTo(numArray.AsSpan<byte>(0, 4));
    BinaryPrimitives.WriteUInt16LittleEndian(numArray.AsSpan<byte>(4, 2), (ushort) header.RecordType);
    BinaryPrimitives.WriteUInt16LittleEndian(numArray.AsSpan<byte>(6, 2), header.RecordVersion);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(8, 4), header.RecordFlags);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(12, 4), header.HeaderSize);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(16 /*0x10*/, 8), header.TotalRecordSize);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(24, 8), header.RecordSequenceNumber);
    await stream.WriteAsync((ReadOnlyMemory<byte>) numArray, cancellationToken).ConfigureAwait(false);
  }

  public static async Task<Imgcv2CommonRecordHeader> ReadCommonRecordHeaderAsync(
    Stream stream,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    byte[] buffer = new byte[32 /*0x20*/];
    await Imgcv2Serializer.FillBufferAsync(stream, buffer, cancellationToken).ConfigureAwait(false);
    Imgcv2Serializer.ValidateMagic((ReadOnlySpan<byte>) buffer.AsSpan<byte>(0, 4), Imgcv2Constants.CommonRecordMagic.Span, "imgcv2 record");
    Imgcv2CommonRecordHeader commonRecordHeader = new Imgcv2CommonRecordHeader((Imgcv2RecordType) BinaryPrimitives.ReadUInt16LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(4, 2)), BinaryPrimitives.ReadUInt16LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(6, 2)), BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(8, 4)), BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(12, 4)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(16 /*0x10*/, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(24, 8)));
    buffer = (byte[]) null;
    return commonRecordHeader;
  }

  public static async Task WriteResumableBlockRecordPayloadHeaderAsync(
    Stream stream,
    Imgcv2ResumableBlockRecordHeader header,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    byte[] numArray = new byte[32 /*0x20*/];
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(0, 4), (uint) header.EncodingType);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(4, 4), (uint) header.CompressionAlgorithm);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(8, 8), header.LogicalBlockIndex);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(16 /*0x10*/, 8), header.SourceOffsetBytes);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(24, 4), header.RawLogicalBlockSizeBytes);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(28, 4), header.StoredPayloadSizeBytes);
    await stream.WriteAsync((ReadOnlyMemory<byte>) numArray, cancellationToken).ConfigureAwait(false);
  }

  public static async Task<Imgcv2ResumableBlockRecordHeader> ReadResumableBlockRecordPayloadHeaderAsync(
    Stream stream,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    byte[] buffer = new byte[32 /*0x20*/];
    await Imgcv2Serializer.FillBufferAsync(stream, buffer, cancellationToken).ConfigureAwait(false);
    Imgcv2ResumableBlockRecordHeader blockRecordHeader = new Imgcv2ResumableBlockRecordHeader((Imgcv2BlockEncodingType) BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(0, 4)), (Imgcv2CompressionAlgorithm) BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(4, 4)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(8, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(16 /*0x10*/, 8)), BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(24, 4)), BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(28, 4)));
    buffer = (byte[]) null;
    return blockRecordHeader;
  }

  public static async Task WriteCheckpointRecordAsync(
    Stream stream,
    Imgcv2CheckpointRecord record,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    byte[] numArray = new byte[96 /*0x60*/];
    record.SessionId.TryWriteBytes(numArray.AsSpan<byte>(0, 16 /*0x10*/));
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(16 /*0x10*/, 8), record.TimestampUnixMilliseconds);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(24, 4), (uint) record.ContainerState);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(32 /*0x20*/, 8), record.NextLogicalBlockIndex);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(40, 8), record.CommittedSourceOffsetBytes);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(48 /*0x30*/, 8), record.CommittedTargetLogicalOffsetBytes);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(56, 8), record.NextAppendFileOffsetBytes);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(64 /*0x40*/, 8), record.ActiveCopyElapsedMilliseconds);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(72, 8), record.PausedElapsedMilliseconds);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(80 /*0x50*/, 8), record.BytesCommitted);
    await stream.WriteAsync((ReadOnlyMemory<byte>) numArray, cancellationToken).ConfigureAwait(false);
  }

  public static async Task<Imgcv2CheckpointRecord> ReadCheckpointRecordAsync(
    Stream stream,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    byte[] buffer = new byte[96 /*0x60*/];
    await Imgcv2Serializer.FillBufferAsync(stream, buffer, cancellationToken).ConfigureAwait(false);
    Imgcv2CheckpointRecord checkpointRecord = new Imgcv2CheckpointRecord(new Guid((ReadOnlySpan<byte>) buffer.AsSpan<byte>(0, 16 /*0x10*/)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(16 /*0x10*/, 8)), (Imgcv2ContainerState) BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(24, 4)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(32 /*0x20*/, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(40, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(48 /*0x30*/, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(56, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(64 /*0x40*/, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(72, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(80 /*0x50*/, 8)));
    buffer = (byte[]) null;
    return checkpointRecord;
  }

  public static async Task WriteSessionEventRecordAsync(
    Stream stream,
    Imgcv2SessionEventRecord record,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    byte[] numArray = new byte[72];
    record.SessionId.TryWriteBytes(numArray.AsSpan<byte>(0, 16 /*0x10*/));
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(16 /*0x10*/, 8), record.TimestampUnixMilliseconds);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(24, 4), (uint) record.EventType);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(28, 4), (uint) record.StateAfterEvent);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(32 /*0x20*/, 8), record.SourceOffsetBytes);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(40, 8), record.TargetLogicalOffsetBytes);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(48 /*0x30*/, 8), record.ActiveElapsedMilliseconds);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(56, 8), record.PausedElapsedMilliseconds);
    await stream.WriteAsync((ReadOnlyMemory<byte>) numArray, cancellationToken).ConfigureAwait(false);
  }

  public static async Task<Imgcv2SessionEventRecord> ReadSessionEventRecordAsync(
    Stream stream,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    byte[] buffer = new byte[72];
    await Imgcv2Serializer.FillBufferAsync(stream, buffer, cancellationToken).ConfigureAwait(false);
    Imgcv2SessionEventRecord sessionEventRecord = new Imgcv2SessionEventRecord(new Guid((ReadOnlySpan<byte>) buffer.AsSpan<byte>(0, 16 /*0x10*/)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(16 /*0x10*/, 8)), (Imgcv2SessionEventType) BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(24, 4)), (Imgcv2ContainerState) BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(28, 4)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(32 /*0x20*/, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(40, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(48 /*0x30*/, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(56, 8)));
    buffer = (byte[]) null;
    return sessionEventRecord;
  }

  public static async Task WriteLogChunkRecordAsync(
    Stream stream,
    Imgcv2LogChunkRecord record,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    await stream.WriteAsync((ReadOnlyMemory<byte>) Imgcv2Constants.TextEncoding.GetBytes(record.Text), cancellationToken).ConfigureAwait(false);
  }

  public static async Task<Imgcv2LogChunkRecord> ReadLogChunkRecordAsync(
    Stream stream,
    long payloadLength,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    byte[] payload = new byte[checked ((int) payloadLength)];
    await Imgcv2Serializer.FillBufferAsync(stream, payload, cancellationToken).ConfigureAwait(false);
    Imgcv2LogChunkRecord imgcv2LogChunkRecord = new Imgcv2LogChunkRecord(Imgcv2Constants.TextEncoding.GetString(payload));
    payload = (byte[]) null;
    return imgcv2LogChunkRecord;
  }

  public static async Task WriteJobContextRecordAsync(
    Stream stream,
    Imgcv2JobContextRecord record,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    byte[] currentTagBytes = Imgcv2Constants.TextEncoding.GetBytes(record.CurrentTag ?? string.Empty);
    byte[] previousTagBytes = Imgcv2Constants.TextEncoding.GetBytes(record.PreviousTag ?? string.Empty);
    byte[] currentNotesBytes = Imgcv2Constants.TextEncoding.GetBytes(record.CurrentNotes ?? string.Empty);
    byte[] numArray = new byte[80 /*0x50*/];
    record.SessionId.TryWriteBytes(numArray.AsSpan<byte>(0, 16 /*0x10*/));
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(16 /*0x10*/, 8), record.TimestampUnixMilliseconds);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(24, 8), record.PreviousJobContextRecordOffset);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(32 /*0x20*/, 8), record.RevisionNumber);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(40, 4), (uint) record.ChangeFlags);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(44, 4), (uint) record.ContainerState);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(48 /*0x30*/, 8), record.SourceOffsetBytes);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(56, 8), record.TargetLogicalOffsetBytes);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(64 /*0x40*/, 4), checked ((uint) currentTagBytes.Length));
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(68, 4), checked ((uint) previousTagBytes.Length));
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(72, 4), checked ((uint) currentNotesBytes.Length));
    await stream.WriteAsync((ReadOnlyMemory<byte>) numArray, cancellationToken).ConfigureAwait(false);
    if (currentTagBytes.Length != 0)
      await stream.WriteAsync((ReadOnlyMemory<byte>) currentTagBytes, cancellationToken).ConfigureAwait(false);
    if (previousTagBytes.Length != 0)
      await stream.WriteAsync((ReadOnlyMemory<byte>) previousTagBytes, cancellationToken).ConfigureAwait(false);
    if (currentNotesBytes.Length == 0)
    {
      currentTagBytes = (byte[]) null;
      previousTagBytes = (byte[]) null;
      currentNotesBytes = (byte[]) null;
    }
    else
    {
      await stream.WriteAsync((ReadOnlyMemory<byte>) currentNotesBytes, cancellationToken).ConfigureAwait(false);
      currentTagBytes = (byte[]) null;
      previousTagBytes = (byte[]) null;
      currentNotesBytes = (byte[]) null;
    }
  }

  public static async Task<Imgcv2JobContextRecord> ReadJobContextRecordAsync(
    Stream stream,
    long payloadLength,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    if (payloadLength < 80L /*0x50*/)
      throw new InvalidDataException("imgcv2 job-context payload is too small.");
    byte[] prefix = new byte[80 /*0x50*/];
    await Imgcv2Serializer.FillBufferAsync(stream, prefix, cancellationToken).ConfigureAwait(false);
    int length = checked ((int) BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) prefix.AsSpan<byte>(64 /*0x40*/, 4)));
    int previousTagLength = checked ((int) BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) prefix.AsSpan<byte>(68, 4)));
    int currentNotesLength = checked ((int) BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) prefix.AsSpan<byte>(72, 4)));
    if (payloadLength != (long) (80 /*0x50*/ + (length + previousTagLength + currentNotesLength)))
      throw new InvalidDataException("imgcv2 job-context payload size mismatch.");
    ConfiguredTaskAwaitable<string> configuredTaskAwaitable = Imgcv2Serializer.ReadUtf8Async(stream, length, cancellationToken).ConfigureAwait(false);
    string currentTag = await configuredTaskAwaitable;
    configuredTaskAwaitable = Imgcv2Serializer.ReadUtf8Async(stream, previousTagLength, cancellationToken).ConfigureAwait(false);
    string previousTag = await configuredTaskAwaitable;
    configuredTaskAwaitable = Imgcv2Serializer.ReadUtf8Async(stream, currentNotesLength, cancellationToken).ConfigureAwait(false);
    string CurrentNotes = await configuredTaskAwaitable;
    Imgcv2JobContextRecord jobContextRecord = new Imgcv2JobContextRecord(new Guid((ReadOnlySpan<byte>) prefix.AsSpan<byte>(0, 16 /*0x10*/)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) prefix.AsSpan<byte>(16 /*0x10*/, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) prefix.AsSpan<byte>(24, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) prefix.AsSpan<byte>(32 /*0x20*/, 8)), (Imgcv2JobContextChangeFlags) BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) prefix.AsSpan<byte>(40, 4)), (Imgcv2ContainerState) BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) prefix.AsSpan<byte>(44, 4)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) prefix.AsSpan<byte>(48 /*0x30*/, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) prefix.AsSpan<byte>(56, 8)), currentTag, previousTag, CurrentNotes);
    prefix = (byte[]) null;
    currentTag = (string) null;
    previousTag = (string) null;
    return jobContextRecord;
  }

  public static async Task WriteCompletionFooterTrailerAsync(
    Stream stream,
    Imgcv2CompletionFooterTrailer trailer,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    byte[] numArray = new byte[136];
    Imgcv2Constants.CompletionFooterMagic.Span.CopyTo(numArray.AsSpan<byte>(0, 8));
    BinaryPrimitives.WriteUInt16LittleEndian(numArray.AsSpan<byte>(8, 2), (ushort) 2);
    BinaryPrimitives.WriteUInt16LittleEndian(numArray.AsSpan<byte>(10, 2), (ushort) 2);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(12, 4), 136U);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(16 /*0x10*/, 4), (uint) trailer.FinalState);
    BinaryPrimitives.WriteUInt32LittleEndian(numArray.AsSpan<byte>(20, 4), (uint) trailer.Flags);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(24, 8), trailer.SessionStopUnixMilliseconds);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(32 /*0x20*/, 8), trailer.WallClockElapsedMilliseconds);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(40, 8), trailer.ActiveCopyElapsedMilliseconds);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(48 /*0x30*/, 8), trailer.PausedElapsedMilliseconds);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(56, 8), trailer.AverageBytesPerSecond);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(64 /*0x40*/, 8), trailer.EffectiveBytesPerSecond);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(72, 8), trailer.FooterMetadataOffset);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(80 /*0x50*/, 8), trailer.FooterMetadataLength);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(88, 8), trailer.TotalCommittedBlockCount);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(96 /*0x60*/, 8), trailer.ZeroBlockCount);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(104, 8), trailer.FillFFBlockCount);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(112 /*0x70*/, 8), trailer.RawBlockCount);
    BinaryPrimitives.WriteInt64LittleEndian(numArray.AsSpan<byte>(120, 8), trailer.Lz4BlockCount);
    Imgcv2Constants.CompletionFooterEndMagic.Span.CopyTo(numArray.AsSpan<byte>(128 /*0x80*/, 8));
    await stream.WriteAsync((ReadOnlyMemory<byte>) numArray, cancellationToken).ConfigureAwait(false);
  }

  public static async Task<Imgcv2CompletionFooterTrailer> ReadCompletionFooterTrailerAsync(
    Stream stream,
    long offset,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    if (!stream.CanSeek)
      throw new NotSupportedException("Completion footer reads require a seekable stream.");
    stream.Seek(offset, SeekOrigin.Begin);
    byte[] buffer = new byte[136];
    await Imgcv2Serializer.FillBufferAsync(stream, buffer, cancellationToken).ConfigureAwait(false);
    Imgcv2Serializer.ValidateMagic((ReadOnlySpan<byte>) buffer.AsSpan<byte>(0, 8), Imgcv2Constants.CompletionFooterMagic.Span, "imgcv2 completion footer");
    Imgcv2Serializer.ValidateMagic((ReadOnlySpan<byte>) buffer.AsSpan<byte>(128 /*0x80*/, 8), Imgcv2Constants.CompletionFooterEndMagic.Span, "imgcv2 completion footer end marker");
    uint num = BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(12, 4));
    if (num != 136U)
      throw new InvalidDataException($"Unexpected imgcv2 completion footer trailer size {num}.");
    Imgcv2CompletionFooterTrailer completionFooterTrailer = new Imgcv2CompletionFooterTrailer((Imgcv2ContainerState) BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(16 /*0x10*/, 4)), (Imgcv2FooterFlags) BinaryPrimitives.ReadUInt32LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(20, 4)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(24, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(32 /*0x20*/, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(40, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(48 /*0x30*/, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(56, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(64 /*0x40*/, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(72, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(80 /*0x50*/, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(88, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(96 /*0x60*/, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(104, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(112 /*0x70*/, 8)), BinaryPrimitives.ReadInt64LittleEndian((ReadOnlySpan<byte>) buffer.AsSpan<byte>(120, 8)));
    buffer = (byte[]) null;
    return completionFooterTrailer;
  }

  private static void ValidateFixedHeader(Imgcv2FixedHeader header)
  {
    if (header.BlockSizeBytes <= 0)
      throw new ArgumentOutOfRangeException(nameof (header), "Block size must be positive.");
    if (header.CompressionAlgorithm != Imgcv2CompressionAlgorithm.Lz4)
      throw new NotSupportedException($"Unsupported imgcv2 compression algorithm '{header.CompressionAlgorithm}'.");
    if (header.ZeroPrecheckBytes <= (ushort) 0 || header.SampleSizeBytes <= (ushort) 0)
      throw new ArgumentOutOfRangeException(nameof (header), "Sampling sizes must be positive.");
  }

  private static void ValidateResumableFixedHeader(Imgcv2ResumableFixedHeader header)
  {
    if (header.BlockSizeBytes <= 0)
      throw new ArgumentOutOfRangeException(nameof (header), "Block size must be positive.");
    if (header.CompressionAlgorithm != Imgcv2CompressionAlgorithm.Lz4)
      throw new NotSupportedException($"Unsupported resumable imgcv2 compression algorithm '{header.CompressionAlgorithm}'.");
    if (header.ZeroPrecheckBytes <= (ushort) 0 || header.SampleSizeBytes <= (ushort) 0)
      throw new ArgumentOutOfRangeException(nameof (header), "Sampling sizes must be positive.");
  }

  private static void ValidateBlockRecordHeader(Imgcv2BlockRecordHeader header)
  {
    if (header.EncodingType == Imgcv2BlockEncodingType.Zero && header.StoredPayloadSizeBytes != 0U)
      throw new InvalidDataException("Zero block records must not store payload bytes.");
    if (header.EncodingType == Imgcv2BlockEncodingType.Zero && header.CompressionAlgorithm != Imgcv2CompressionAlgorithm.None)
      throw new InvalidDataException("Zero block records must not declare a compression algorithm.");
    if (header.EncodingType == Imgcv2BlockEncodingType.FillFF && header.StoredPayloadSizeBytes != 0U)
      throw new InvalidDataException("FillFF block records must not store payload bytes.");
    if (header.EncodingType == Imgcv2BlockEncodingType.Raw && header.CompressionAlgorithm != Imgcv2CompressionAlgorithm.None)
      throw new InvalidDataException("Raw block records must not declare a compression algorithm.");
    if (header.EncodingType == Imgcv2BlockEncodingType.FillFF && header.CompressionAlgorithm != Imgcv2CompressionAlgorithm.None)
      throw new InvalidDataException("FillFF block records must not declare a compression algorithm.");
    if (header.EncodingType == Imgcv2BlockEncodingType.Lz4 && header.CompressionAlgorithm != Imgcv2CompressionAlgorithm.Lz4)
      throw new InvalidDataException("Lz4 block records must declare the Lz4 compression algorithm.");
  }

  private static async Task FillBufferAsync(
    Stream stream,
    byte[] buffer,
    CancellationToken cancellationToken)
  {
    int num;
    for (int totalRead = 0; totalRead < buffer.Length; totalRead += num)
    {
      num = await stream.ReadAsync(buffer.AsMemory<byte>(totalRead), cancellationToken).ConfigureAwait(false);
      if (num <= 0)
        throw new EndOfStreamException("Unexpected end of stream.");
    }
  }

  private static async Task<string> ReadUtf8Async(
    Stream stream,
    int length,
    CancellationToken cancellationToken)
  {
    if (length == 0)
      return string.Empty;
    byte[] payload = new byte[length];
    await Imgcv2Serializer.FillBufferAsync(stream, payload, cancellationToken).ConfigureAwait(false);
    return Imgcv2Constants.TextEncoding.GetString(payload);
  }

  private static void ValidateMagic(
    ReadOnlySpan<byte> actual,
    ReadOnlySpan<byte> expected,
    string name)
  {
    if (!actual.SequenceEqual<byte>(expected))
      throw new InvalidDataException($"Invalid {name} magic.");
  }
}
