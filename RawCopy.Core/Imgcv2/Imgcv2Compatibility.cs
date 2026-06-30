// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.Imgcv2.Imgcv2Compatibility
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

#nullable enable
namespace RawCopy.Core.Imgcv2;

public static class Imgcv2Compatibility
{
  private const Imgcv2RequiredDecodeFeatures SupportedRequiredDecodeFeatures = Imgcv2RequiredDecodeFeatures.ExtendedBlockEncodings | Imgcv2RequiredDecodeFeatures.AlternativeCompression | Imgcv2RequiredDecodeFeatures.ExtendedCheckpointSemantics;

  public static Imgcv2CompatibilityInfo InferOrDefault(
    Imgcv2ResumableFixedHeader header,
    Imgcv2CompatibilityInfo? explicitInfo)
  {
    if (header.FormatMajorVersion == (ushort) 4)
      return new Imgcv2CompatibilityInfo((ushort) 2, (ushort) 0, "2.0 Basic", Imgcv2RequiredDecodeFeatures.None, Imgcv2OptionalWorkflowFeatures.None);
    if ((object) explicitInfo != null)
      return explicitInfo;
    Imgcv2OptionalWorkflowFeatures OptionalWorkflowFeatures = Imgcv2OptionalWorkflowFeatures.None;
    if ((header.Flags & Imgcv2HeaderFlags.JobContextSupported) != Imgcv2HeaderFlags.None)
      OptionalWorkflowFeatures |= Imgcv2OptionalWorkflowFeatures.JobContext;
    if ((header.Flags & Imgcv2HeaderFlags.AnnotationAmendmentsSupported) != Imgcv2HeaderFlags.None)
      OptionalWorkflowFeatures |= Imgcv2OptionalWorkflowFeatures.CompletedAnnotations;
    if ((header.Flags & Imgcv2HeaderFlags.HashReady) != Imgcv2HeaderFlags.None)
      OptionalWorkflowFeatures |= Imgcv2OptionalWorkflowFeatures.Hashing;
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
    string ProfileName = str;
    return new Imgcv2CompatibilityInfo(header.FormatMajorVersion, header.FormatMinorVersion, ProfileName, Imgcv2RequiredDecodeFeatures.None, OptionalWorkflowFeatures);
  }

  public static Imgcv2FormatCapabilities Evaluate(
    Imgcv2ResumableFixedHeader header,
    Imgcv2CompatibilityInfo info)
  {
    string DisplayVersion = $"{info.FormatMajorVersion}.{info.FormatMinorVersion}";
    bool CanReadAsSource = (info.RequiredDecodeFeatures & ~(Imgcv2RequiredDecodeFeatures.ExtendedBlockEncodings | Imgcv2RequiredDecodeFeatures.AlternativeCompression | Imgcv2RequiredDecodeFeatures.ExtendedCheckpointSemantics)) == Imgcv2RequiredDecodeFeatures.None && info.FormatMajorVersion == (ushort) 2;
    bool CanExportJobHistory = (info.OptionalWorkflowFeatures & Imgcv2OptionalWorkflowFeatures.JobContext) > Imgcv2OptionalWorkflowFeatures.None;
    bool flag = (info.OptionalWorkflowFeatures & Imgcv2OptionalWorkflowFeatures.CompletedAnnotations) > Imgcv2OptionalWorkflowFeatures.None;
    bool IsCurrentVersion = info.FormatMajorVersion == (ushort) 2 && info.FormatMinorVersion == (ushort) 2;
    bool IsOlderMinorVersion = info.FormatMajorVersion == (ushort) 2 && info.FormatMinorVersion < (ushort) 2;
    string CompatibilityWarning = (string) null;
    if (!CanReadAsSource)
      CompatibilityWarning = "This imgcv2 image requires unsupported decode features and cannot be used safely by this version of the tool.";
    else if (IsOlderMinorVersion)
      CompatibilityWarning = $"This imgcv2 image uses older {info.ProfileName} format. It can be used as a source image, but newer workflow features are unavailable. To use newer editable features, copy it to a new imgcv2 target.";
    else if (info.FormatMajorVersion == (ushort) 2 && info.FormatMinorVersion > (ushort) 2)
      CompatibilityWarning = $"This imgcv2 image uses newer format {DisplayVersion}. Basic source use is supported, but newer workflow features may be unavailable in this version of the tool.";
    return new Imgcv2FormatCapabilities(DisplayVersion, info.ProfileName, IsCurrentVersion, IsOlderMinorVersion, CanReadAsSource, true, CanReadAsSource & IsCurrentVersion, CanReadAsSource & IsCurrentVersion & CanExportJobHistory && header.CurrentState != Imgcv2ContainerState.Completed, CanReadAsSource & IsCurrentVersion & flag && header.CurrentState == Imgcv2ContainerState.Completed, CanExportJobHistory, CompatibilityWarning);
  }
}
