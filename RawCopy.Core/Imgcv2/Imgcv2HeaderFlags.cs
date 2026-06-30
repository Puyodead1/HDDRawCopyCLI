// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.Imgcv2.Imgcv2HeaderFlags
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

using System;

#nullable disable
namespace RawCopy.Core.Imgcv2;

[Flags]
public enum Imgcv2HeaderFlags : uint
{
  None = 0,
  SourceWasPhysicalDrive = 1,
  TargetWasPhysicalDrive = 2,
  Resumable = 4,
  HeaderPatched = 8,
  JobContextSupported = 16, // 0x00000010
  AnnotationAmendmentsSupported = 32, // 0x00000020
  HashReady = 64, // 0x00000040
}
