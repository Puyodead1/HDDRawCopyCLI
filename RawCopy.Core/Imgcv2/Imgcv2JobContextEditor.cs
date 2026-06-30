// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.Imgcv2.Imgcv2JobContextEditor
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

#nullable enable
namespace RawCopy.Core.Imgcv2;

public static class Imgcv2JobContextEditor
{
  private const string PostCompletionDividerText = "---- Imaging was completed above. Notes below were added later. ----";
  private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions()
  {
    WriteIndented = false
  };

  public static async Task<Imgcv2JobContextEntry?> ApplyChangeAsync(
    string path,
    JobContextChangeRequest request,
    CancellationToken cancellationToken = default (CancellationToken))
  {
    FileStream stream = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
    object obj = (object) null;
    int num = 0;
    Imgcv2JobContextEntry imgcv2JobContextEntry;
    imgcv2JobContextEntry = await Imgcv2JobContextEditor.ApplyChangeAsync((Stream)stream, await Imgcv2MetadataReader.ReadAsync((Stream)stream, cancellationToken).ConfigureAwait(false), request, cancellationToken).ConfigureAwait(false);
    num = 1;
    await stream.DisposeAsync().ConfigureAwait(false);
    //object obj1 = obj;
    //if (obj1 != null)
    //{
    //  if (!(obj1 is Exception source))
    //    throw obj1;
    //  ExceptionDispatchInfo.Capture(source).Throw();
    //}
    //if (num == 1)
    //  return imgcv2JobContextEntry;
    obj = (object) null;
    imgcv2JobContextEntry = (Imgcv2JobContextEntry) null;
    stream = (FileStream) null;
    throw null;
  }

  private static async Task<Imgcv2JobContextEntry?> ApplyChangeAsync(
    Stream stream,
    Imgcv2InspectionResult inspection,
    JobContextChangeRequest request,
    CancellationToken cancellationToken)
  {
    Imgcv2ResumableFixedHeader header = inspection.Header;
    Imgcv2JobContextEntry latestJobContext = inspection.LatestJobContext;
    if (header.CurrentState == Imgcv2ContainerState.Completed)
    {
      if (!inspection.Capabilities.CanAnnotateCompletedImage)
        throw new InvalidOperationException(Imgcv2JobContextEditor.BuildUnsupportedEditMessage(inspection.Capabilities));
      return await Imgcv2JobContextEditor.AppendCompletedAnnotationAsync(stream, inspection, latestJobContext, request, cancellationToken).ConfigureAwait(false);
    }
    if (!inspection.Capabilities.CanEditJobContext)
      throw new InvalidOperationException(Imgcv2JobContextEditor.BuildUnsupportedEditMessage(inspection.Capabilities));
    bool flag;
    switch (header.CurrentState)
    {
      case Imgcv2ContainerState.Writing:
      case Imgcv2ContainerState.Paused:
      case Imgcv2ContainerState.StoppedResumable:
        flag = true;
        break;
      default:
        flag = false;
        break;
    }
    if (!flag)
      throw new InvalidOperationException($"imgcv2 job edits are not supported while the image is in state '{header.CurrentState}'.");
    return await Imgcv2JobContextEditor.AppendResumableChangeAsync(stream, inspection, latestJobContext, request, cancellationToken).ConfigureAwait(false);
  }

  private static async Task<Imgcv2JobContextEntry?> AppendResumableChangeAsync(
    Stream stream,
    Imgcv2InspectionResult inspection,
    Imgcv2JobContextEntry? latest,
    JobContextChangeRequest request,
    CancellationToken cancellationToken)
  {
    string nextTag = request.Tag ?? string.Empty;
    string nextNotes = request.Notes ?? string.Empty;
    string previousTag = latest?.CurrentTag ?? string.Empty;
    string previousNotes = latest?.CurrentNotes ?? string.Empty;
    if (string.Equals(previousTag, nextTag, StringComparison.Ordinal) && string.Equals(previousNotes, nextNotes, StringComparison.Ordinal))
      return latest;
    Imgcv2ResumableFixedHeader header = inspection.Header;
    long nextSequence = await Imgcv2JobContextEditor.ComputeNextSequenceNumberAsync(stream, header.FirstAppendRecordOffset, header.LatestCommittedFileAppendOffset, cancellationToken).ConfigureAwait(false);
    stream.Seek(header.LatestCommittedFileAppendOffset, SeekOrigin.Begin);
    long jobContextOffset = stream.Position;
    Imgcv2JobContextChangeFlags contextChangeFlags = Imgcv2JobContextChangeFlags.None;
    if ((object) latest == null)
      contextChangeFlags |= Imgcv2JobContextChangeFlags.InitialState;
    if (!string.Equals(previousTag, nextTag, StringComparison.Ordinal))
      contextChangeFlags |= Imgcv2JobContextChangeFlags.TagChanged;
    if (!string.Equals(previousNotes, nextNotes, StringComparison.Ordinal))
      contextChangeFlags |= Imgcv2JobContextChangeFlags.NotesChanged;
    if (request.ImportedFromPreStart)
      contextChangeFlags |= Imgcv2JobContextChangeFlags.ImportedFromPreStart;
    if (request.StateAtCommit == Imgcv2ContainerState.Paused)
      contextChangeFlags |= Imgcv2JobContextChangeFlags.PausedState;
    Guid sessionId = header.SessionId;
    long timeMilliseconds = request.TimestampUtc.ToUnixTimeMilliseconds();
    Imgcv2JobContextEntry imgcv2JobContextEntry1 = latest;
    long recordOffset = (object) imgcv2JobContextEntry1 != null ? imgcv2JobContextEntry1.RecordOffset : 0L;
    Imgcv2JobContextEntry imgcv2JobContextEntry2 = latest;
    long RevisionNumber = ((object) imgcv2JobContextEntry2 != null ? imgcv2JobContextEntry2.RevisionNumber : 0L) + 1L;
    int ChangeFlags = (int) contextChangeFlags;
    int ContainerState = request.StateAtCommit == Imgcv2ContainerState.Unknown ? (int) header.CurrentState : (int) request.StateAtCommit;
    long sourceOffsetBytes = header.LatestCommittedSourceOffsetBytes;
    long logicalOffsetBytes = header.LatestCommittedTargetLogicalOffsetBytes;
    string CurrentTag = nextTag;
    string PreviousTag = previousTag;
    string CurrentNotes = nextNotes;
    Imgcv2JobContextRecord jobContext = new Imgcv2JobContextRecord(sessionId, timeMilliseconds, recordOffset, RevisionNumber, (Imgcv2JobContextChangeFlags) ChangeFlags, (Imgcv2ContainerState) ContainerState, sourceOffsetBytes, logicalOffsetBytes, CurrentTag, PreviousTag, CurrentNotes);
    await Imgcv2JobContextEditor.WriteJobContextAsync(stream, jobContext, nextSequence++, cancellationToken).ConfigureAwait(false);
    string logText = Imgcv2JobContextEditor.BuildJobContextLogText(request.TimestampUtc, previousTag, nextTag, previousNotes, nextNotes);
    if (!string.IsNullOrWhiteSpace(logText))
      await Imgcv2JobContextEditor.WriteLogChunkAsync(stream, logText, nextSequence++, cancellationToken).ConfigureAwait(false);
    long checkpointOffset = stream.Position;
    Imgcv2CheckpointRecord checkpointRecord = (inspection.LatestCheckpoint ?? throw new InvalidOperationException("Resumable imgcv2 image does not contain a checkpoint.")) with
    {
      TimestampUnixMilliseconds = request.TimestampUtc.ToUnixTimeMilliseconds(),
      NextAppendFileOffsetBytes = checkpointOffset + 32L /*0x20*/ + 96L /*0x60*/,
      ContainerState = header.CurrentState
    };
    await Imgcv2JobContextEditor.WriteCheckpointAsync(stream, checkpointRecord, nextSequence++, cancellationToken).ConfigureAwait(false);
    await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
    Imgcv2ResumableFixedHeader header1 = header with
    {
      LatestCheckpointRecordOffset = checkpointOffset,
      LatestCommittedFileAppendOffset = checkpointRecord.NextAppendFileOffsetBytes,
      LatestJobContextRecordOffset = jobContextOffset,
      LatestJobContextRevision = jobContext.RevisionNumber
    };
    await Imgcv2JobContextEditor.PatchHeaderAsync(stream, header1, cancellationToken).ConfigureAwait(false);
    return new Imgcv2JobContextEntry(jobContextOffset, jobContext.RevisionNumber, request.TimestampUtc, jobContext.ChangeFlags, jobContext.ContainerState, jobContext.SourceOffsetBytes, jobContext.TargetLogicalOffsetBytes, jobContext.CurrentTag, jobContext.PreviousTag, jobContext.CurrentNotes, jobContext.PreviousJobContextRecordOffset);
  }

  private static async Task<Imgcv2JobContextEntry?> AppendCompletedAnnotationAsync(
    Stream stream,
    Imgcv2InspectionResult inspection,
    Imgcv2JobContextEntry? latest,
    JobContextChangeRequest request,
    CancellationToken cancellationToken)
  {
    string currentTag = latest?.CurrentTag ?? string.Empty;
    string currentNotes = latest?.CurrentNotes ?? string.Empty;
    string nextTag = request.Tag ?? currentTag;
    string nextNotes = Imgcv2JobContextEditor.BuildCompletedAnnotationNotes(request.TimestampUtc.ToLocalTime(), currentNotes, request.Notes ?? currentNotes, currentTag, nextTag);
    if (string.Equals(currentTag, nextTag, StringComparison.Ordinal) && string.Equals(currentNotes, nextNotes, StringComparison.Ordinal))
      return latest;
    Imgcv2ResumableFixedHeader header = inspection.Header;
    long baseAppendOffset = (inspection.Footer ?? throw new InvalidOperationException("Completed imgcv2 image is missing a completion footer.")).FooterMetadataOffset;
    ConfiguredTaskAwaitable<long> configuredTaskAwaitable1 = Imgcv2JobContextEditor.ComputeNextSequenceNumberAsync(stream, header.FirstAppendRecordOffset, baseAppendOffset, cancellationToken).ConfigureAwait(false);
    long nextSequence = await configuredTaskAwaitable1;
    stream.SetLength(baseAppendOffset);
    stream.Seek(baseAppendOffset, SeekOrigin.Begin);
    Stream stream1 = stream;
    Guid sessionId1 = header.SessionId;
    long timeMilliseconds1 = request.TimestampUtc.ToUnixTimeMilliseconds();
    long sourceOffsetBytes1 = header.LatestCommittedSourceOffsetBytes;
    long logicalOffsetBytes1 = header.LatestCommittedTargetLogicalOffsetBytes;
    Imgcv2CompletionFooterTrailer footer1 = inspection.Footer;
    long elapsedMilliseconds1 = (object) footer1 != null ? footer1.ActiveCopyElapsedMilliseconds : 0L;
    Imgcv2CompletionFooterTrailer footer2 = inspection.Footer;
    long elapsedMilliseconds2 = (object) footer2 != null ? footer2.PausedElapsedMilliseconds : 0L;
    Imgcv2SessionEventRecord record1 = new Imgcv2SessionEventRecord(sessionId1, timeMilliseconds1, Imgcv2SessionEventType.AnnotationSessionStarted, Imgcv2ContainerState.Completed, sourceOffsetBytes1, logicalOffsetBytes1, elapsedMilliseconds1, elapsedMilliseconds2);
    long sequence1 = nextSequence++;
    CancellationToken cancellationToken1 = cancellationToken;
    await Imgcv2JobContextEditor.WriteSessionEventAsync(stream1, record1, sequence1, cancellationToken1).ConfigureAwait(false);
    long jobContextOffset = stream.Position;
    Imgcv2JobContextChangeFlags contextChangeFlags = Imgcv2JobContextChangeFlags.NotesChanged | Imgcv2JobContextChangeFlags.PostCompletionAnnotation;
    if (!string.Equals(currentTag, nextTag, StringComparison.Ordinal))
      contextChangeFlags |= Imgcv2JobContextChangeFlags.TagChanged;
    Guid sessionId2 = header.SessionId;
    long timeMilliseconds2 = request.TimestampUtc.ToUnixTimeMilliseconds();
    Imgcv2JobContextEntry imgcv2JobContextEntry1 = latest;
    long recordOffset = (object) imgcv2JobContextEntry1 != null ? imgcv2JobContextEntry1.RecordOffset : 0L;
    Imgcv2JobContextEntry imgcv2JobContextEntry2 = latest;
    long RevisionNumber = ((object) imgcv2JobContextEntry2 != null ? imgcv2JobContextEntry2.RevisionNumber : 0L) + 1L;
    int ChangeFlags = (int) contextChangeFlags;
    long sourceOffsetBytes2 = header.LatestCommittedSourceOffsetBytes;
    long logicalOffsetBytes2 = header.LatestCommittedTargetLogicalOffsetBytes;
    string CurrentTag = nextTag;
    string PreviousTag = currentTag;
    string CurrentNotes = nextNotes;
    Imgcv2JobContextRecord jobContext = new Imgcv2JobContextRecord(sessionId2, timeMilliseconds2, recordOffset, RevisionNumber, (Imgcv2JobContextChangeFlags) ChangeFlags, Imgcv2ContainerState.Completed, sourceOffsetBytes2, logicalOffsetBytes2, CurrentTag, PreviousTag, CurrentNotes);
    await Imgcv2JobContextEditor.WriteJobContextAsync(stream, jobContext, nextSequence++, cancellationToken).ConfigureAwait(false);
    string logText = Imgcv2JobContextEditor.BuildJobContextLogText(request.TimestampUtc, currentTag, nextTag, currentNotes, nextNotes);
    if (!string.IsNullOrWhiteSpace(logText))
      await Imgcv2JobContextEditor.WriteLogChunkAsync(stream, logText, nextSequence++, cancellationToken).ConfigureAwait(false);
    Stream stream2 = stream;
    Guid sessionId3 = header.SessionId;
    long timeMilliseconds3 = request.TimestampUtc.ToUnixTimeMilliseconds();
    long sourceOffsetBytes3 = header.LatestCommittedSourceOffsetBytes;
    long logicalOffsetBytes3 = header.LatestCommittedTargetLogicalOffsetBytes;
    Imgcv2CompletionFooterTrailer footer3 = inspection.Footer;
    long elapsedMilliseconds3 = (object) footer3 != null ? footer3.ActiveCopyElapsedMilliseconds : 0L;
    Imgcv2CompletionFooterTrailer footer4 = inspection.Footer;
    long elapsedMilliseconds4 = (object) footer4 != null ? footer4.PausedElapsedMilliseconds : 0L;
    Imgcv2SessionEventRecord record2 = new Imgcv2SessionEventRecord(sessionId3, timeMilliseconds3, Imgcv2SessionEventType.AnnotationSessionCompleted, Imgcv2ContainerState.Completed, sourceOffsetBytes3, logicalOffsetBytes3, elapsedMilliseconds3, elapsedMilliseconds4);
    long sequence2 = nextSequence++;
    CancellationToken cancellationToken2 = cancellationToken;
    await Imgcv2JobContextEditor.WriteSessionEventAsync(stream2, record2, sequence2, cancellationToken2).ConfigureAwait(false);
    string logText1 = string.IsNullOrWhiteSpace(inspection.LogText) ? logText : inspection.LogText + logText;
    long footerMetadataOffset = stream.Position;
    configuredTaskAwaitable1 = Imgcv2Serializer.WriteMetadataContainerAsync(stream, Imgcv2JobContextEditor.BuildAnnotationFooterMetadata(inspection, jobContext, logText1, jobContextOffset), cancellationToken).ConfigureAwait(false);
    long num = await configuredTaskAwaitable1;
    Imgcv2CompletionFooterTrailer footer5 = inspection.Footer;
    int Flags = (int) (((object) footer5 != null ? footer5.Flags : Imgcv2FooterFlags.None) | Imgcv2FooterFlags.FooterMetadataPresent | Imgcv2FooterFlags.LogPresent | Imgcv2FooterFlags.JobContextCurrentPresent | Imgcv2FooterFlags.AnnotationAmendmentsPresent);
    long timeMilliseconds4 = request.TimestampUtc.ToUnixTimeMilliseconds();
    Imgcv2CompletionFooterTrailer footer6 = inspection.Footer;
    long elapsedMilliseconds5 = (object) footer6 != null ? footer6.WallClockElapsedMilliseconds : 0L;
    Imgcv2CompletionFooterTrailer footer7 = inspection.Footer;
    long elapsedMilliseconds6 = (object) footer7 != null ? footer7.ActiveCopyElapsedMilliseconds : 0L;
    Imgcv2CompletionFooterTrailer footer8 = inspection.Footer;
    long elapsedMilliseconds7 = (object) footer8 != null ? footer8.PausedElapsedMilliseconds : 0L;
    Imgcv2CompletionFooterTrailer footer9 = inspection.Footer;
    long averageBytesPerSecond = (object) footer9 != null ? footer9.AverageBytesPerSecond : 0L;
    Imgcv2CompletionFooterTrailer footer10 = inspection.Footer;
    long effectiveBytesPerSecond = (object) footer10 != null ? footer10.EffectiveBytesPerSecond : 0L;
    long FooterMetadataOffset = footerMetadataOffset;
    long FooterMetadataLength = num;
    Imgcv2CompletionFooterTrailer footer11 = inspection.Footer;
    long TotalCommittedBlockCount = (object) footer11 != null ? footer11.TotalCommittedBlockCount : header.LatestCommittedLogicalBlockIndex;
    Imgcv2CompletionFooterTrailer footer12 = inspection.Footer;
    long zeroBlockCount = (object) footer12 != null ? footer12.ZeroBlockCount : 0L;
    Imgcv2CompletionFooterTrailer footer13 = inspection.Footer;
    long fillFfBlockCount = (object) footer13 != null ? footer13.FillFFBlockCount : 0L;
    Imgcv2CompletionFooterTrailer footer14 = inspection.Footer;
    long rawBlockCount = (object) footer14 != null ? footer14.RawBlockCount : 0L;
    Imgcv2CompletionFooterTrailer footer15 = inspection.Footer;
    long lz4BlockCount = (object) footer15 != null ? footer15.Lz4BlockCount : 0L;
    Imgcv2CompletionFooterTrailer trailer = new Imgcv2CompletionFooterTrailer(Imgcv2ContainerState.Completed, (Imgcv2FooterFlags) Flags, timeMilliseconds4, elapsedMilliseconds5, elapsedMilliseconds6, elapsedMilliseconds7, averageBytesPerSecond, effectiveBytesPerSecond, FooterMetadataOffset, FooterMetadataLength, TotalCommittedBlockCount, zeroBlockCount, fillFfBlockCount, rawBlockCount, lz4BlockCount);
    long completionFooterOffset = stream.Position;
    await Imgcv2Serializer.WriteCompletionFooterTrailerAsync(stream, trailer, cancellationToken).ConfigureAwait(false);
    ConfiguredTaskAwaitable configuredTaskAwaitable2 = stream.FlushAsync(cancellationToken).ConfigureAwait(false);
    await configuredTaskAwaitable2;
    Imgcv2ResumableFixedHeader header1 = header with
    {
      CurrentState = Imgcv2ContainerState.Completed,
      LatestCommittedFileAppendOffset = footerMetadataOffset,
      CompletionFooterTrailerOffset = completionFooterOffset,
      LatestJobContextRecordOffset = jobContextOffset,
      LatestJobContextRevision = jobContext.RevisionNumber
    };
    configuredTaskAwaitable2 = Imgcv2JobContextEditor.PatchHeaderAsync(stream, header1, cancellationToken).ConfigureAwait(false);
    await configuredTaskAwaitable2;
    return new Imgcv2JobContextEntry(jobContextOffset, jobContext.RevisionNumber, request.TimestampUtc, jobContext.ChangeFlags, jobContext.ContainerState, jobContext.SourceOffsetBytes, jobContext.TargetLogicalOffsetBytes, jobContext.CurrentTag, jobContext.PreviousTag, jobContext.CurrentNotes, jobContext.PreviousJobContextRecordOffset);
  }

  private static string BuildCompletedAnnotationNotes(
    DateTimeOffset timestampLocal,
    string currentNotes,
    string requestedNotes,
    string previousTag,
    string nextTag)
  {
    string str1 = (currentNotes ?? string.Empty).TrimEnd();
    string str2 = (requestedNotes ?? string.Empty).TrimEnd();
    string str3 = "---- Imaging was completed above. Notes below were added later. ----";
    string str4;
    if (string.IsNullOrEmpty(str1))
    {
      str4 = str2;
    }
    else
    {
      string str5 = str2.StartsWith(str1, StringComparison.Ordinal) ? str2 : throw new InvalidOperationException("Completed imgcv2 notes amendments must append to the existing notes text.");
      int length = str1.Length;
      str4 = str5.Substring(length, str5.Length - length).Trim();
    }
    List<string> values = new List<string>();
    if (!string.Equals(previousTag, nextTag, StringComparison.Ordinal))
      values.Add($"[{timestampLocal:yyyy-MM-dd HH:mm:ss zzz}] Job Tag changed: '{previousTag}' -> '{nextTag}'.");
    if (!string.IsNullOrWhiteSpace(str4))
    {
      string str6 = str4.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
      if (!str6.Contains('\n'))
      {
        values.Add($"[{timestampLocal:yyyy-MM-dd HH:mm:ss zzz}] {str6}");
      }
      else
      {
        values.Add($"[{timestampLocal:yyyy-MM-dd HH:mm:ss zzz}]");
        values.Add(str4);
      }
    }
    if (values.Count == 0)
      return str1;
    string str7 = string.Join(Environment.NewLine, (IEnumerable<string>) values);
    if (string.IsNullOrWhiteSpace(str1))
      return str7;
    if (str1.Contains(str3, StringComparison.Ordinal))
      return str1 + Environment.NewLine + Environment.NewLine + str7;
    return str1 + Environment.NewLine + Environment.NewLine + str3 + Environment.NewLine + str7;
  }

  private static Imgcv2MetadataContainer BuildAnnotationFooterMetadata(
    Imgcv2InspectionResult inspection,
    Imgcv2JobContextRecord jobContext,
    string logText,
    long latestRecordOffset)
  {
    List<Imgcv2MetadataSection> imgcv2MetadataSectionList = new List<Imgcv2MetadataSection>();
    Imgcv2JobContextEditor.AddJsonSectionIfPresent<Imgcv2SourceInfo>(imgcv2MetadataSectionList, Imgcv2SectionType.SourceInfo, inspection.SourceInfo);
    Imgcv2JobContextEditor.AddJsonSectionIfPresent<Imgcv2SourceInfo>(imgcv2MetadataSectionList, Imgcv2SectionType.IntendedTargetInfo, inspection.IntendedTargetInfo);
    Imgcv2JobContextEditor.AddJsonSectionIfPresent<Imgcv2SourceInfo>(imgcv2MetadataSectionList, Imgcv2SectionType.FinalTargetInfo, inspection.FinalTargetInfo);
    Imgcv2JobContextEditor.AddJsonSectionIfPresent<Imgcv2WriterInfo>(imgcv2MetadataSectionList, Imgcv2SectionType.WriterInfo, inspection.WriterInfo);
    Imgcv2JobContextEditor.AddJsonSectionIfPresent<Imgcv2SessionSummary>(imgcv2MetadataSectionList, Imgcv2SectionType.SessionSummary, inspection.SessionSummary);
    Imgcv2JobContextEditor.AddJsonSectionIfPresent<Imgcv2Statistics>(imgcv2MetadataSectionList, Imgcv2SectionType.Statistics, inspection.Statistics);
    Imgcv2JobContextEditor.AddJsonSectionIfPresent<Imgcv2CompatibilityInfo>(imgcv2MetadataSectionList, Imgcv2SectionType.CompatibilityInfo, inspection.CompatibilityInfo);
    Imgcv2JobContextEditor.AddJsonSectionIfPresent<Imgcv2HashPolicyMetadata>(imgcv2MetadataSectionList, Imgcv2SectionType.HashPolicy, inspection.HashPolicy);
    Imgcv2JobContextEditor.AddJsonSectionIfPresent<Imgcv2HashSummaryMetadata>(imgcv2MetadataSectionList, Imgcv2SectionType.HashSummary, inspection.HashSummary);
    imgcv2MetadataSectionList.Add(Imgcv2Serializer.CreateJsonSection(Imgcv2SectionType.JobContextCurrent, JsonSerializer.Serialize(new
    {
      latestRevision = jobContext.RevisionNumber,
      currentTag = jobContext.CurrentTag,
      currentNotes = jobContext.CurrentNotes,
      annotationAmendmentsPresent = true
    }, Imgcv2JobContextEditor.JsonOptions)));
    imgcv2MetadataSectionList.Add(Imgcv2Serializer.CreateJsonSection(Imgcv2SectionType.JobContextSummary, JsonSerializer.Serialize(new
    {
      latestRevision = jobContext.RevisionNumber,
      latestRecordOffset = latestRecordOffset,
      annotationAmendmentsPresent = true
    }, Imgcv2JobContextEditor.JsonOptions)));
    imgcv2MetadataSectionList.Add(Imgcv2Serializer.CreateTextSection(Imgcv2SectionType.LogText, logText));
    return new Imgcv2MetadataContainer((IReadOnlyList<Imgcv2MetadataSection>) imgcv2MetadataSectionList);
  }

  private static void AddJsonSectionIfPresent<T>(
    List<Imgcv2MetadataSection> sections,
    Imgcv2SectionType sectionType,
    T? value)
    where T : class
  {
    if ((object) value == null)
      return;
    sections.Add(Imgcv2Serializer.CreateJsonSection(sectionType, JsonSerializer.Serialize<T>(value, Imgcv2JobContextEditor.JsonOptions)));
  }

  private static string BuildJobContextLogText(
    DateTimeOffset timestampUtc,
    string previousTag,
    string nextTag,
    string previousNotes,
    string nextNotes)
  {
    List<string> values = new List<string>();
    string str = $"{timestampUtc:yyyy-MM-dd HH:mm:ss zzz}   ";
    if (!string.Equals(previousTag, nextTag, StringComparison.Ordinal))
      values.Add(str + $"Job Tag changed: '{previousTag}' -> '{nextTag}'.");
    if (!string.Equals(previousNotes, nextNotes, StringComparison.Ordinal))
      values.Add(str + "Notes updated.");
    return values.Count != 0 ? string.Join(Environment.NewLine, (IEnumerable<string>) values) + Environment.NewLine : string.Empty;
  }

  private static async Task<long> ComputeNextSequenceNumberAsync(
    Stream stream,
    long startOffset,
    long stopOffset,
    CancellationToken cancellationToken)
  {
    if (stopOffset <= startOffset)
      return 0;
    stream.Seek(startOffset, SeekOrigin.Begin);
    long nextSequence = 0;
    while (stream.Position < stopOffset)
    {
      long recordStart = stream.Position;
      Imgcv2CommonRecordHeader commonRecordHeader = await Imgcv2Serializer.ReadCommonRecordHeaderAsync(stream, cancellationToken).ConfigureAwait(false);
      nextSequence = Math.Max(nextSequence, commonRecordHeader.RecordSequenceNumber + 1L);
      stream.Seek(recordStart + commonRecordHeader.TotalRecordSize, SeekOrigin.Begin);
    }
    return nextSequence;
  }

  private static async Task WriteJobContextAsync(
    Stream stream,
    Imgcv2JobContextRecord record,
    long sequence,
    CancellationToken cancellationToken)
  {
    await Imgcv2Serializer.WriteCommonRecordHeaderAsync(stream, new Imgcv2CommonRecordHeader(Imgcv2RecordType.JobContext, (ushort) 1, 0U, 32U /*0x20*/, (long) (112 /*0x70*/ + Imgcv2Constants.TextEncoding.GetBytes(record.CurrentTag ?? string.Empty).Length + Imgcv2Constants.TextEncoding.GetBytes(record.PreviousTag ?? string.Empty).Length + Imgcv2Constants.TextEncoding.GetBytes(record.CurrentNotes ?? string.Empty).Length), sequence), cancellationToken).ConfigureAwait(false);
    await Imgcv2Serializer.WriteJobContextRecordAsync(stream, record, cancellationToken).ConfigureAwait(false);
  }

  private static async Task WriteLogChunkAsync(
    Stream stream,
    string logText,
    long sequence,
    CancellationToken cancellationToken)
  {
    await Imgcv2Serializer.WriteCommonRecordHeaderAsync(stream, new Imgcv2CommonRecordHeader(Imgcv2RecordType.LogChunk, (ushort) 1, 0U, 32U /*0x20*/, (long) (32 /*0x20*/ + Imgcv2Constants.TextEncoding.GetBytes(logText).Length), sequence), cancellationToken).ConfigureAwait(false);
    await Imgcv2Serializer.WriteLogChunkRecordAsync(stream, new Imgcv2LogChunkRecord(logText), cancellationToken).ConfigureAwait(false);
  }

  private static async Task WriteCheckpointAsync(
    Stream stream,
    Imgcv2CheckpointRecord record,
    long sequence,
    CancellationToken cancellationToken)
  {
    await Imgcv2Serializer.WriteCommonRecordHeaderAsync(stream, new Imgcv2CommonRecordHeader(Imgcv2RecordType.Checkpoint, (ushort) 1, 0U, 32U /*0x20*/, 128L /*0x80*/, sequence), cancellationToken).ConfigureAwait(false);
    await Imgcv2Serializer.WriteCheckpointRecordAsync(stream, record, cancellationToken).ConfigureAwait(false);
  }

  private static async Task WriteSessionEventAsync(
    Stream stream,
    Imgcv2SessionEventRecord record,
    long sequence,
    CancellationToken cancellationToken)
  {
    await Imgcv2Serializer.WriteCommonRecordHeaderAsync(stream, new Imgcv2CommonRecordHeader(Imgcv2RecordType.SessionEvent, (ushort) 1, 0U, 32U /*0x20*/, 104L, sequence), cancellationToken).ConfigureAwait(false);
    await Imgcv2Serializer.WriteSessionEventRecordAsync(stream, record, cancellationToken).ConfigureAwait(false);
  }

  private static async Task PatchHeaderAsync(
    Stream stream,
    Imgcv2ResumableFixedHeader header,
    CancellationToken cancellationToken)
  {
    long currentPosition = stream.Position;
    stream.Seek(0L, SeekOrigin.Begin);
    await Imgcv2Serializer.WriteResumableFixedHeaderAsync(stream, header, cancellationToken).ConfigureAwait(false);
    await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
    stream.Seek(currentPosition, SeekOrigin.Begin);
  }

  private static string BuildUnsupportedEditMessage(Imgcv2FormatCapabilities capabilities)
  {
    return (string.IsNullOrWhiteSpace(capabilities.CompatibilityWarning) ? "This imgcv2 image does not support editable Job Tag / Notes history in the current tool." : capabilities.CompatibilityWarning) + " To use editable Job Tag / Notes features, copy this image to a new imgcv2 target created by the current version of the tool.";
  }
}
