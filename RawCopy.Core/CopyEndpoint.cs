// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.CopyEndpoint
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

#nullable enable
namespace RawCopy.Core;

public sealed record CopyEndpoint(
  EndpointKind Kind,
  string Path,
  DeviceIdentity Identity,
  bool IsCompressedImage,
  string? AssociatedVolumes = null,
  string? AssociatedVolumesSummary = null,
  bool AllowDamagedImageAsSource = false)
{
  public string DisplayName
  {
    get
    {
      string str1 = CopyEndpoint.FormatSize(this.Identity.SizeBytes);
      string str2 = string.IsNullOrWhiteSpace(this.Identity.Model) ? this.Path : this.Identity.Model;
      string str3 = CopyEndpoint.FormatSerialSuffix(this.Identity.SerialNumber);
      string str4 = string.IsNullOrWhiteSpace(str1) ? string.Empty : $"  [{str1}]";
      string str5 = !string.IsNullOrWhiteSpace(this.AssociatedVolumesSummary) ? this.AssociatedVolumesSummary : this.AssociatedVolumes;
      string displayName;
      switch (this.Kind)
      {
        case EndpointKind.PhysicalDrive:
          if (!string.IsNullOrWhiteSpace(str5))
          {
            displayName = $"{this.Path}  {str2}{str3}  {this.Identity.BusType}{str4}  Volumes: {str5}";
            break;
          }
          displayName = $"{this.Path}  {str2}{str3}  {this.Identity.BusType}{str4}";
          break;
        case EndpointKind.ImageFile:
          displayName = string.IsNullOrWhiteSpace(str1) ? this.Path : this.Path + str4;
          break;
        case EndpointKind.ReadOnlyTarget:
          displayName = "Read Only  (no output written)";
          break;
        default:
          displayName = this.Path;
          break;
      }
      return displayName;
    }
  }

  public string DetailedDisplayName
  {
    get
    {
      string str1 = CopyEndpoint.FormatSize(this.Identity.SizeBytes);
      string str2 = string.IsNullOrWhiteSpace(this.Identity.Model) ? this.Path : this.Identity.Model;
      string str3 = CopyEndpoint.FormatSerialSuffix(this.Identity.SerialNumber);
      string str4 = string.IsNullOrWhiteSpace(str1) ? string.Empty : $"  [{str1}]";
      string detailedDisplayName;
      switch (this.Kind)
      {
        case EndpointKind.PhysicalDrive:
          if (!string.IsNullOrWhiteSpace(this.AssociatedVolumes))
          {
            detailedDisplayName = $"{this.Path}  {str2}{str3}  {this.Identity.BusType}{str4}  Volumes: {this.AssociatedVolumes}";
            break;
          }
          detailedDisplayName = $"{this.Path}  {str2}{str3}  {this.Identity.BusType}{str4}";
          break;
        case EndpointKind.ImageFile:
          detailedDisplayName = string.IsNullOrWhiteSpace(str1) ? this.Path : this.Path + str4;
          break;
        case EndpointKind.ReadOnlyTarget:
          detailedDisplayName = "Read Only  (no output written)";
          break;
        default:
          detailedDisplayName = this.Path;
          break;
      }
      return detailedDisplayName;
    }
  }

  private static string FormatSize(long bytes)
  {
    if (bytes <= 0L)
      return string.Empty;
    string[] strArray = new string[5]
    {
      "B",
      "KB",
      "MB",
      "GB",
      "TB"
    };
    double num = (double) bytes;
    int index;
    for (index = 0; num >= 1024.0 && index < strArray.Length - 1; ++index)
      num /= 1024.0;
    return $"{num:0.0} {strArray[index]}";
  }

  private static string FormatSerialSuffix(string serialNumber)
  {
    return !string.IsNullOrWhiteSpace(serialNumber) ? "  SN: " + serialNumber.Trim() : string.Empty;
  }
}
