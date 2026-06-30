// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.Imgcv2.Imgcv2JobContextChangeFlags
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

using System;

#nullable disable
namespace RawCopy.Core.Imgcv2;

[Flags]
public enum Imgcv2JobContextChangeFlags : uint
{
  None = 0,
  InitialState = 1,
  TagChanged = 2,
  NotesChanged = 4,
  PausedState = 8,
  PostCompletionAnnotation = 16, // 0x00000010
  ImportedFromPreStart = 32, // 0x00000020
}
