// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.Imgcv2.Imgcv2InspectionResult
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

using System.Collections.Generic;

#nullable enable
namespace RawCopy.Core.Imgcv2;

public sealed record Imgcv2InspectionResult(
  Imgcv2ResumableFixedHeader Header,
  Imgcv2CheckpointRecord? LatestCheckpoint,
  Imgcv2CompletionFooterTrailer? Footer,
  IReadOnlyList<Imgcv2SectionContent> HeaderSections,
  IReadOnlyList<Imgcv2SectionContent> FooterSections,
  string LogText,
  Imgcv2SourceInfo? SourceInfo,
  Imgcv2SourceInfo? IntendedTargetInfo,
  Imgcv2SourceInfo? FinalTargetInfo,
  Imgcv2WriterInfo? WriterInfo,
  Imgcv2SessionSummary? SessionSummary,
  Imgcv2Statistics? Statistics,
  Imgcv2JobContextEntry? LatestJobContext,
  Imgcv2HashPolicyMetadata? HashPolicy,
  Imgcv2HashSummaryMetadata? HashSummary,
  Imgcv2CompatibilityInfo CompatibilityInfo,
  Imgcv2FormatCapabilities Capabilities)
;
