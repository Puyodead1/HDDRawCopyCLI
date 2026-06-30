// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.Imgcv2.Imgcv2ResumeValidator
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

using System;
using System.IO;

#nullable enable
namespace RawCopy.Core.Imgcv2;

public static class Imgcv2ResumeValidator
{
  public static bool TryValidateSource(
    CopyEndpoint source,
    Imgcv2InspectionResult inspection,
    out string? failureReason)
  {
    Imgcv2SourceInfo sourceInfo = inspection.SourceInfo;
    if ((object) sourceInfo == null)
    {
      failureReason = (string) null;
      return true;
    }
    long? sizeBytes = sourceInfo.SizeBytes;
    if (sizeBytes.HasValue && sizeBytes.GetValueOrDefault() != source.Identity.SizeBytes)
    {
      failureReason = "The selected source size does not match the existing .imgcv2 acquisition state.";
      return false;
    }
    int? sectorSize = sourceInfo.SectorSize;
    if (sectorSize.HasValue)
    {
      int valueOrDefault = sectorSize.GetValueOrDefault();
      if (valueOrDefault > 0 && source.Identity.SectorSize > 0 && valueOrDefault != source.Identity.SectorSize)
      {
        failureReason = "The selected source sector size does not match the existing .imgcv2 acquisition state.";
        return false;
      }
    }
    if (source.Kind == EndpointKind.ImageFile)
    {
      if (!string.IsNullOrWhiteSpace(sourceInfo.Path) && !string.Equals(Path.GetFullPath(sourceInfo.Path), Path.GetFullPath(source.Path), StringComparison.OrdinalIgnoreCase))
      {
        failureReason = "The selected source path does not match the existing .imgcv2 acquisition state.";
        return false;
      }
      failureReason = (string) null;
      return true;
    }
    if (source.Kind != EndpointKind.PhysicalDrive)
    {
      failureReason = (string) null;
      return true;
    }
    if (!Imgcv2ResumeValidator.MetadataMatches(sourceInfo.Model, source.Identity.Model, "model", out failureReason) || !Imgcv2ResumeValidator.MetadataMatches(sourceInfo.BusType, source.Identity.BusType, "bus type", out failureReason) || !Imgcv2ResumeValidator.MetadataMatches(sourceInfo.SerialNumber, source.Identity.SerialNumber, "serial number", out failureReason))
      return false;
    int num = string.IsNullOrWhiteSpace(sourceInfo.Path) ? 0 : (string.Equals(sourceInfo.Path, source.Path, StringComparison.OrdinalIgnoreCase) ? 1 : 0);
    bool flag = !string.IsNullOrWhiteSpace(sourceInfo.SerialNumber) && !string.IsNullOrWhiteSpace(source.Identity.SerialNumber);
    if (num == 0 && !flag)
    {
      failureReason = "The selected physical source cannot be matched strongly enough to the existing .imgcv2 acquisition state. Use the original device path or a device with the same recorded serial number.";
      return false;
    }
    failureReason = (string) null;
    return true;
  }

  private static bool MetadataMatches(
    string? recorded,
    string? current,
    string fieldName,
    out string? failureReason)
  {
    if (string.IsNullOrWhiteSpace(recorded) || string.IsNullOrWhiteSpace(current))
    {
      failureReason = (string) null;
      return true;
    }
    if (string.Equals(recorded.Trim(), current.Trim(), StringComparison.OrdinalIgnoreCase))
    {
      failureReason = (string) null;
      return true;
    }
    failureReason = $"The selected source {fieldName} does not match the existing .imgcv2 acquisition state.";
    return false;
  }
}
