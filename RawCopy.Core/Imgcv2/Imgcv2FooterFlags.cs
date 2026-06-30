// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.Imgcv2.Imgcv2FooterFlags
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

using System;

#nullable disable
namespace RawCopy.Core.Imgcv2;

[Flags]
public enum Imgcv2FooterFlags : uint
{
  None = 0,
  FooterMetadataPresent = 1,
  LogPresent = 2,
  JobContextCurrentPresent = 4,
  AnnotationAmendmentsPresent = 8,
  HashSummaryPresent = 16, // 0x00000010
}
