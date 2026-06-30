// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.Imgcv2.Imgcv2MetadataReader
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace RawCopy.Core.Imgcv2;

public static class Imgcv2MetadataReader
{
  private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions()
  {
    PropertyNameCaseInsensitive = true
  };

  public static async Task<Imgcv2InspectionResult> ReadAsync(
    string path,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
    Imgcv2InspectionResult inspectionResult;
    inspectionResult = await Imgcv2MetadataReader.ReadAsync((Stream)stream, cancellationToken).ConfigureAwait(false);
    await stream.DisposeAsync().ConfigureAwait(false);
    return inspectionResult;
    }

  public static async Task<Imgcv2InspectionResult> ReadAsync(
    Stream stream,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    if (!stream.CanSeek)
      throw new NotSupportedException("imgcv2 metadata inspection requires a seekable stream.");
    stream.Seek(0L, SeekOrigin.Begin);
    Imgcv2ResumableFixedHeader header = await Imgcv2Serializer.ReadResumableFixedHeaderAsync(stream, cancellationToken).ConfigureAwait(false);
    Imgcv2MetadataReader.ValidateHeader(header);
    ConfiguredTaskAwaitable<Imgcv2MetadataContainer> configuredTaskAwaitable = Imgcv2Serializer.ReadMetadataContainerAsync(stream, header.HeaderMetadataOffset, cancellationToken).ConfigureAwait(false);
    List<Imgcv2SectionContent> headerSections = Imgcv2MetadataReader.DecodeSections(await configuredTaskAwaitable);
    List<Imgcv2SectionContent> footerSections = new List<Imgcv2SectionContent>();
    Imgcv2CompletionFooterTrailer footer = (Imgcv2CompletionFooterTrailer) null;
    if (header.CompletionFooterTrailerOffset > 0L)
    {
      footer = await Imgcv2Serializer.ReadCompletionFooterTrailerAsync(stream, header.CompletionFooterTrailerOffset, cancellationToken).ConfigureAwait(false);
      configuredTaskAwaitable = Imgcv2Serializer.ReadMetadataContainerAsync(stream, footer.FooterMetadataOffset, cancellationToken).ConfigureAwait(false);
      footerSections = Imgcv2MetadataReader.DecodeSections(await configuredTaskAwaitable);
    }
    Imgcv2CheckpointRecord checkpoint = (Imgcv2CheckpointRecord) null;
    if (header.LatestCheckpointRecordOffset > 0L)
    {
      stream.Seek(header.LatestCheckpointRecordOffset, SeekOrigin.Begin);
      if ((await Imgcv2Serializer.ReadCommonRecordHeaderAsync(stream, cancellationToken).ConfigureAwait(false)).RecordType == Imgcv2RecordType.Checkpoint)
        checkpoint = await Imgcv2Serializer.ReadCheckpointRecordAsync(stream, cancellationToken).ConfigureAwait(false);
    }
    Imgcv2JobContextEntry latestJobContext = await Imgcv2MetadataReader.ReadLatestJobContextAsync(stream, header, cancellationToken).ConfigureAwait(false);
    string str = await Imgcv2MetadataReader.ReadLogTextAsync(stream, header, footer, cancellationToken).ConfigureAwait(false);
    if (string.IsNullOrWhiteSpace(str))
      str = footerSections.FirstOrDefault<Imgcv2SectionContent>((Func<Imgcv2SectionContent, bool>) (section => section.SectionType == Imgcv2SectionType.LogText))?.Text ?? string.Empty;
    Imgcv2CompatibilityMetadata metadata = Imgcv2MetadataReader.DeserializeSection<Imgcv2CompatibilityMetadata>((IEnumerable<Imgcv2SectionContent>) headerSections, Imgcv2SectionType.CompatibilityInfo);
    if ((object) metadata == null)
      metadata = Imgcv2MetadataReader.DeserializeSection<Imgcv2CompatibilityMetadata>((IEnumerable<Imgcv2SectionContent>) footerSections, Imgcv2SectionType.CompatibilityInfo);
    Imgcv2CompatibilityInfo info = Imgcv2MetadataReader.BuildCompatibilityInfo(header, metadata);
    Imgcv2FormatCapabilities formatCapabilities = Imgcv2Compatibility.Evaluate(header, info);
    Imgcv2ResumableFixedHeader Header = header;
    Imgcv2CheckpointRecord LatestCheckpoint = checkpoint;
    Imgcv2CompletionFooterTrailer Footer = footer;
    List<Imgcv2SectionContent> HeaderSections = headerSections;
    List<Imgcv2SectionContent> FooterSections = footerSections;
    string LogText = str;
    Imgcv2SourceInfo SourceInfo = Imgcv2MetadataReader.DeserializeSection<Imgcv2SourceInfo>((IEnumerable<Imgcv2SectionContent>) headerSections, Imgcv2SectionType.SourceInfo);
    if ((object) SourceInfo == null)
      SourceInfo = Imgcv2MetadataReader.DeserializeSection<Imgcv2SourceInfo>((IEnumerable<Imgcv2SectionContent>) footerSections, Imgcv2SectionType.SourceInfo);
    Imgcv2SourceInfo IntendedTargetInfo = Imgcv2MetadataReader.DeserializeSection<Imgcv2SourceInfo>((IEnumerable<Imgcv2SectionContent>) headerSections, Imgcv2SectionType.IntendedTargetInfo);
    if ((object) IntendedTargetInfo == null)
      IntendedTargetInfo = Imgcv2MetadataReader.DeserializeSection<Imgcv2SourceInfo>((IEnumerable<Imgcv2SectionContent>) footerSections, Imgcv2SectionType.IntendedTargetInfo);
    Imgcv2SourceInfo FinalTargetInfo = Imgcv2MetadataReader.DeserializeSection<Imgcv2SourceInfo>((IEnumerable<Imgcv2SectionContent>) footerSections, Imgcv2SectionType.FinalTargetInfo);
    Imgcv2WriterInfo WriterInfo = Imgcv2MetadataReader.DeserializeSection<Imgcv2WriterInfo>((IEnumerable<Imgcv2SectionContent>) headerSections, Imgcv2SectionType.WriterInfo);
    if ((object) WriterInfo == null)
      WriterInfo = Imgcv2MetadataReader.DeserializeSection<Imgcv2WriterInfo>((IEnumerable<Imgcv2SectionContent>) footerSections, Imgcv2SectionType.WriterInfo);
    Imgcv2SessionSummary SessionSummary = Imgcv2MetadataReader.DeserializeSection<Imgcv2SessionSummary>((IEnumerable<Imgcv2SectionContent>) footerSections, Imgcv2SectionType.SessionSummary);
    Imgcv2Statistics Statistics = Imgcv2MetadataReader.DeserializeSection<Imgcv2Statistics>((IEnumerable<Imgcv2SectionContent>) footerSections, Imgcv2SectionType.Statistics);
    Imgcv2JobContextEntry LatestJobContext = latestJobContext;
    Imgcv2HashPolicyMetadata HashPolicy = Imgcv2MetadataReader.DeserializeSection<Imgcv2HashPolicyMetadata>((IEnumerable<Imgcv2SectionContent>) headerSections, Imgcv2SectionType.HashPolicy);
    if ((object) HashPolicy == null)
      HashPolicy = Imgcv2MetadataReader.DeserializeSection<Imgcv2HashPolicyMetadata>((IEnumerable<Imgcv2SectionContent>) footerSections, Imgcv2SectionType.HashPolicy);
    Imgcv2HashSummaryMetadata HashSummary = Imgcv2MetadataReader.DeserializeSection<Imgcv2HashSummaryMetadata>((IEnumerable<Imgcv2SectionContent>) footerSections, Imgcv2SectionType.HashSummary);
    Imgcv2CompatibilityInfo CompatibilityInfo = info;
    Imgcv2FormatCapabilities Capabilities = formatCapabilities;
    Imgcv2InspectionResult inspectionResult = new Imgcv2InspectionResult(Header, LatestCheckpoint, Footer, (IReadOnlyList<Imgcv2SectionContent>) HeaderSections, (IReadOnlyList<Imgcv2SectionContent>) FooterSections, LogText, SourceInfo, IntendedTargetInfo, FinalTargetInfo, WriterInfo, SessionSummary, Statistics, LatestJobContext, HashPolicy, HashSummary, CompatibilityInfo, Capabilities);
    header = (Imgcv2ResumableFixedHeader) null;
    headerSections = (List<Imgcv2SectionContent>) null;
    footerSections = (List<Imgcv2SectionContent>) null;
    footer = (Imgcv2CompletionFooterTrailer) null;
    checkpoint = (Imgcv2CheckpointRecord) null;
    latestJobContext = (Imgcv2JobContextEntry) null;
    return inspectionResult;
  }

  public static async Task<Imgcv2JobContextEntry?> ReadLatestJobContextAsync(
    string path,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
    Imgcv2JobContextEntry imgcv2JobContextEntry;
    Imgcv2ResumableFixedHeader header = await Imgcv2Serializer.ReadResumableFixedHeaderAsync((Stream) stream, cancellationToken).ConfigureAwait(false);
    Imgcv2MetadataReader.ValidateHeader(header);
    imgcv2JobContextEntry = await Imgcv2MetadataReader.ReadLatestJobContextAsync((Stream) stream, header, cancellationToken).ConfigureAwait(false);
    await stream.DisposeAsync().ConfigureAwait(false);
    return imgcv2JobContextEntry;
    }

  public static async Task<IReadOnlyList<Imgcv2JobContextEntry>> ReadJobContextHistoryAsync(
    string path,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
    IReadOnlyList<Imgcv2JobContextEntry> imgcv2JobContextEntryList;
    Imgcv2ResumableFixedHeader header = await Imgcv2Serializer.ReadResumableFixedHeaderAsync((Stream) stream, cancellationToken).ConfigureAwait(false);
    Imgcv2MetadataReader.ValidateHeader(header);
    imgcv2JobContextEntryList = await Imgcv2MetadataReader.ReadJobContextHistoryAsync((Stream) stream, header, cancellationToken).ConfigureAwait(false);
    await stream.DisposeAsync().ConfigureAwait(false);
    return imgcv2JobContextEntryList;
    }

  public static async Task<Imgcv2ResumableFixedHeader> ValidateStructureAsync(
    string path,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
    Imgcv2ResumableFixedHeader resumableFixedHeader;
    resumableFixedHeader = await Imgcv2MetadataReader.ValidateStructureAsync((Stream) stream, cancellationToken).ConfigureAwait(false);
    await stream.DisposeAsync().ConfigureAwait(false);
    return resumableFixedHeader;
    }

  public static async Task<Imgcv2DamagedSourceInfo> InspectDamagedSourceAsync(
    string path,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
    Imgcv2DamagedSourceInfo damagedSourceInfo;
    damagedSourceInfo = await Imgcv2MetadataReader.InspectDamagedSourceAsync((Stream) stream, cancellationToken).ConfigureAwait(false);
    await stream.DisposeAsync().ConfigureAwait(false);
    return damagedSourceInfo;
    }

  public static async Task<Imgcv2DamagedSourceInfo> InspectDamagedSourceAsync(
    Stream stream,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    if (!stream.CanSeek)
      throw new NotSupportedException("imgcv2 damaged-source inspection requires a seekable stream.");
    stream.Seek(0L, SeekOrigin.Begin);
    Imgcv2ResumableFixedHeader header = await Imgcv2Serializer.ReadResumableFixedHeaderAsync(stream, cancellationToken).ConfigureAwait(false);
    Imgcv2MetadataReader.ValidateHeader(header);
    Imgcv2CompletionFooterTrailer footer = (Imgcv2CompletionFooterTrailer) null;
    if (header.CompletionFooterTrailerOffset > 0L && header.CompletionFooterTrailerOffset < stream.Length)
    {
      try
      {
        footer = await Imgcv2Serializer.ReadCompletionFooterTrailerAsync(stream, header.CompletionFooterTrailerOffset, cancellationToken).ConfigureAwait(false);
      }
      catch (InvalidDataException ex)
      {
        footer = (Imgcv2CompletionFooterTrailer) null;
      }
    }
    Imgcv2RecordStreamScanResult streamScanResult = await Imgcv2RecordStreamScanner.ScanAsync(stream, header, footer, cancellationToken).ConfigureAwait(false);
    long num = header.LogicalImageSizeBytes > 0L ? header.LogicalImageSizeBytes : header.LatestCommittedTargetLogicalOffsetBytes;
    if (num < 0L)
      num = 0L;
    long MissingLogicalBytes = Math.Max(0L, num - streamScanResult.LogicalBytesFromBlocks);
    string str;
    if (MissingLogicalBytes <= 0L)
      str = "This imgcv2 image is damaged, but the append-record stream can still be read for salvage.";
    else
      str = $"This imgcv2 image is damaged. {streamScanResult.LogicalBytesFromBlocks:N0} logical bytes can be reconstructed from the append-record stream, and the remaining {MissingLogicalBytes:N0} bytes will need to be zero-filled.";
    string DamageDescription = str;
    Imgcv2DamagedSourceInfo damagedSourceInfo = new Imgcv2DamagedSourceInfo(header, streamScanResult.LogicalBytesFromBlocks, MissingLogicalBytes, DamageDescription);
    header = (Imgcv2ResumableFixedHeader) null;
    return damagedSourceInfo;
  }

  public static async Task<Imgcv2ResumableFixedHeader> ValidateStructureAsync(
    Stream stream,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    if (!stream.CanSeek)
      throw new NotSupportedException("imgcv2 validation requires a seekable stream.");
    stream.Seek(0L, SeekOrigin.Begin);
    Imgcv2ResumableFixedHeader header = await Imgcv2Serializer.ReadResumableFixedHeaderAsync(stream, cancellationToken).ConfigureAwait(false);
    Imgcv2InspectionResult inspection = await Imgcv2MetadataReader.ReadAsync(stream, cancellationToken).ConfigureAwait(false);
    header = inspection.Header;
    if (header.CurrentState != Imgcv2ContainerState.Completed || header.CompletionFooterTrailerOffset <= 0L)
      throw new InvalidDataException("imgcv2 image is incomplete. Only completed imgcv2 images can be used as a source.");
    if (!inspection.Capabilities.CanReadAsSource)
      throw new InvalidDataException(inspection.Capabilities.CompatibilityWarning ?? "This imgcv2 image requires unsupported features and cannot be used as a source.");
    if ((object) inspection.Footer == null)
      throw new InvalidDataException("imgcv2 image is missing a completion footer.");
    Imgcv2RecordStreamScanResult streamScanResult = await Imgcv2RecordStreamScanner.ScanAsync(stream, header, inspection.Footer, cancellationToken).ConfigureAwait(false);
    if (streamScanResult.LogicalBytesFromBlocks != header.LogicalImageSizeBytes)
      throw new InvalidDataException($"This imgcv2 image is structurally inconsistent and cannot be used as a source. The append-record stream reconstructs {streamScanResult.LogicalBytesFromBlocks:N0} logical bytes, but the header claims {header.LogicalImageSizeBytes:N0} bytes.");
    if (inspection.Footer.TotalCommittedBlockCount > 0L && streamScanResult.BlockRecordCount != inspection.Footer.TotalCommittedBlockCount)
      throw new InvalidDataException($"This imgcv2 image is structurally inconsistent and cannot be used as a source. The append-record stream contains {streamScanResult.BlockRecordCount:N0} block records, but the completion footer claims {inspection.Footer.TotalCommittedBlockCount:N0}.");
    Imgcv2ResumableFixedHeader resumableFixedHeader = header;
    header = (Imgcv2ResumableFixedHeader) null;
    inspection = (Imgcv2InspectionResult) null;
    return resumableFixedHeader;
  }

  private static async Task<Imgcv2JobContextEntry?> ReadLatestJobContextAsync(
    Stream stream,
    Imgcv2ResumableFixedHeader header,
    CancellationToken cancellationToken)
  {
    return header.LatestJobContextRecordOffset <= 0L ? (Imgcv2JobContextEntry) null : await Imgcv2MetadataReader.ReadJobContextRecordAtAsync(stream, header.LatestJobContextRecordOffset, cancellationToken).ConfigureAwait(false);
  }

  private static async Task<IReadOnlyList<Imgcv2JobContextEntry>> ReadJobContextHistoryAsync(
    Stream stream,
    Imgcv2ResumableFixedHeader header,
    CancellationToken cancellationToken)
  {
    List<Imgcv2JobContextEntry> history = new List<Imgcv2JobContextEntry>();
    Imgcv2JobContextEntry imgcv2JobContextEntry;
    for (long contextRecordOffset = header.LatestJobContextRecordOffset; contextRecordOffset > 0L; contextRecordOffset = imgcv2JobContextEntry.PreviousJobContextRecordOffset)
    {
      imgcv2JobContextEntry = await Imgcv2MetadataReader.ReadJobContextRecordAtAsync(stream, contextRecordOffset, cancellationToken).ConfigureAwait(false);
      history.Add(imgcv2JobContextEntry);
    }
    history.Reverse();
    IReadOnlyList<Imgcv2JobContextEntry> imgcv2JobContextEntryList = (IReadOnlyList<Imgcv2JobContextEntry>) history;
    history = (List<Imgcv2JobContextEntry>) null;
    return imgcv2JobContextEntryList;
  }

  private static async Task<Imgcv2JobContextEntry> ReadJobContextRecordAtAsync(
    Stream stream,
    long recordOffset,
    CancellationToken cancellationToken)
  {
    stream.Seek(recordOffset, SeekOrigin.Begin);
    Imgcv2CommonRecordHeader commonRecordHeader = await Imgcv2Serializer.ReadCommonRecordHeaderAsync(stream, cancellationToken).ConfigureAwait(false);
    if (commonRecordHeader.RecordType != Imgcv2RecordType.JobContext)
      throw new InvalidDataException("imgcv2 latest job-context pointer is invalid.");
    Imgcv2JobContextRecord jobContextRecord = await Imgcv2Serializer.ReadJobContextRecordAsync(stream, commonRecordHeader.TotalRecordSize - 32L /*0x20*/, cancellationToken).ConfigureAwait(false);
    return new Imgcv2JobContextEntry(recordOffset, jobContextRecord.RevisionNumber, DateTimeOffset.FromUnixTimeMilliseconds(jobContextRecord.TimestampUnixMilliseconds), jobContextRecord.ChangeFlags, jobContextRecord.ContainerState, jobContextRecord.SourceOffsetBytes, jobContextRecord.TargetLogicalOffsetBytes, jobContextRecord.CurrentTag, jobContextRecord.PreviousTag, jobContextRecord.CurrentNotes, jobContextRecord.PreviousJobContextRecordOffset);
  }

  private static void ValidateHeader(Imgcv2ResumableFixedHeader header)
  {
    if (header.BlockSizeBytes <= 0)
      throw new InvalidDataException("imgcv2 block size must be positive.");
    if (header.CompressionAlgorithm != Imgcv2CompressionAlgorithm.Lz4)
      throw new InvalidDataException($"Unsupported imgcv2 compression algorithm '{header.CompressionAlgorithm}'.");
    if (header.HeaderMetadataOffset < 208L /*0xD0*/ || header.HeaderMetadataLength < 0L)
      throw new InvalidDataException("imgcv2 header metadata offsets are invalid.");
    if (header.FirstAppendRecordOffset < header.HeaderMetadataOffset + header.HeaderMetadataLength)
      throw new InvalidDataException("imgcv2 first append record offset is invalid.");
  }

  private static Imgcv2CompatibilityInfo BuildCompatibilityInfo(
    Imgcv2ResumableFixedHeader header,
    Imgcv2CompatibilityMetadata? metadata)
  {
    if (header.FormatMajorVersion == (ushort) 4)
      return Imgcv2Compatibility.InferOrDefault(header, (Imgcv2CompatibilityInfo) null);
    if ((object) metadata == null)
      return Imgcv2Compatibility.InferOrDefault(header, (Imgcv2CompatibilityInfo) null);
    Imgcv2RequiredDecodeFeatures flags1 = Imgcv2MetadataReader.ParseFlags<Imgcv2RequiredDecodeFeatures>(metadata.RequiredDecodeFeatures);
    Imgcv2OptionalWorkflowFeatures flags2 = Imgcv2MetadataReader.ParseFlags<Imgcv2OptionalWorkflowFeatures>(metadata.OptionalWorkflowFeatures);
    Imgcv2ResumableFixedHeader header1 = header;
    ushort? nullable = metadata.FormatMajorVersion;
    ushort FormatMajorVersion = (ushort) (nullable ?? header.FormatMajorVersion);
    nullable = metadata.FormatMinorVersion;
    ushort FormatMinorVersion = (ushort) (nullable ?? header.FormatMinorVersion);
    string ProfileName;
    if (string.IsNullOrWhiteSpace(metadata.ProfileName))
    {
      string str;
      switch (header.FormatMinorVersion)
      {
        case 0:
          str = "2.0 Basic";
          break;
        case 2:
          str = "2.2";
          break;
        default:
          str = $"{(ushort) 2}.{header.FormatMinorVersion}";
          break;
      }
      ProfileName = str;
    }
    else
      ProfileName = metadata.ProfileName;
    return Imgcv2Compatibility.InferOrDefault(header1, new Imgcv2CompatibilityInfo(FormatMajorVersion, FormatMinorVersion, ProfileName, flags1, flags2));
  }

  private static TEnum ParseFlags<TEnum>(string? text) where TEnum : struct, Enum
  {
    if (string.IsNullOrWhiteSpace(text))
      return default (TEnum);
    TEnum result;
    return !Enum.TryParse<TEnum>(text, true, out result) ? default (TEnum) : result;
  }

  private static List<Imgcv2SectionContent> DecodeSections(Imgcv2MetadataContainer container)
  {
    return container.Sections.Select<Imgcv2MetadataSection, Imgcv2SectionContent>((Func<Imgcv2MetadataSection, Imgcv2SectionContent>) (section => new Imgcv2SectionContent(section.SectionType, section.SectionVersion, Imgcv2Constants.TextEncoding.GetString(section.Payload)))).ToList<Imgcv2SectionContent>();
  }

  private static T? DeserializeSection<T>(
    IEnumerable<Imgcv2SectionContent> sections,
    Imgcv2SectionType sectionType)
  {
    string text = sections.FirstOrDefault<Imgcv2SectionContent>((Func<Imgcv2SectionContent, bool>) (section => section.SectionType == sectionType))?.Text;
    return string.IsNullOrWhiteSpace(text) ? default (T) : JsonSerializer.Deserialize<T>(text, Imgcv2MetadataReader.JsonOptions);
  }

  private static async Task<string> ReadLogTextAsync(
    Stream stream,
    Imgcv2ResumableFixedHeader header,
    Imgcv2CompletionFooterTrailer? footer,
    CancellationToken cancellationToken)
  {
    List<string> parts = new List<string>();
    stream.Seek(header.FirstAppendRecordOffset, SeekOrigin.Begin);
    long stopOffset = Imgcv2RecordStreamScanner.ResolveAppendStreamEndOffset(stream, header, footer);
    while (stream.Position < stopOffset)
    {
      long recordStart = stream.Position;
      Imgcv2CommonRecordHeader commonRecordHeader = await Imgcv2Serializer.ReadCommonRecordHeaderAsync(stream, cancellationToken).ConfigureAwait(false);
      if (commonRecordHeader.TotalRecordSize < 32L /*0x20*/)
        throw new InvalidDataException("Invalid imgcv2 record size.");
      long payloadLength = commonRecordHeader.TotalRecordSize - 32L /*0x20*/;
      if (commonRecordHeader.RecordType == Imgcv2RecordType.LogChunk)
        parts.Add((await Imgcv2Serializer.ReadLogChunkRecordAsync(stream, payloadLength, cancellationToken).ConfigureAwait(false)).Text);
      else
        stream.Seek(recordStart + commonRecordHeader.TotalRecordSize, SeekOrigin.Begin);
    }
    string str = string.Concat((IEnumerable<string>) parts);
    parts = (List<string>) null;
    return str;
  }
}
