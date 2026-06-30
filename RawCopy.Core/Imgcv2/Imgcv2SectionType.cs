// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.Imgcv2.Imgcv2SectionType
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

#nullable disable
namespace RawCopy.Core.Imgcv2;

public enum Imgcv2SectionType : uint
{
  SourceInfo = 1,
  IntendedTargetInfo = 2,
  FinalTargetInfo = 3,
  WriterInfo = 4,
  SessionInfo = 5,
  SessionSummary = 6,
  Statistics = 7,
  LogText = 8,
  RecoveryInfo = 9,
  UserIntent = 10, // 0x0000000A
  LockPolicy = 11, // 0x0000000B
  JobContextCurrent = 12, // 0x0000000C
  HashPolicy = 13, // 0x0000000D
  HashSummary = 14, // 0x0000000E
  JobContextSummary = 15, // 0x0000000F
  CompatibilityInfo = 16, // 0x00000010
}
