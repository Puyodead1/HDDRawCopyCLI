// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.Imgcv2.Imgcv2SessionEventType
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

#nullable disable
namespace RawCopy.Core.Imgcv2;

public enum Imgcv2SessionEventType : uint
{
  SessionStarted = 1,
  Paused = 2,
  Resumed = 3,
  StoppedResumable = 4,
  Aborted = 5,
  Completed = 6,
  SourceLockBypassed = 7,
  SourceFlushAttempted = 8,
  SourceFlushSucceeded = 9,
  SourceFlushFailed = 10, // 0x0000000A
  AnnotationSessionStarted = 11, // 0x0000000B
  AnnotationSessionCompleted = 12, // 0x0000000C
}
