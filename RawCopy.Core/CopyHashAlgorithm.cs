// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.CopyHashAlgorithm
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

using System;

#nullable disable
namespace RawCopy.Core;

[Flags]
public enum CopyHashAlgorithm
{
  None = 0,
  Md5 = 1,
  Sha1 = 2,
  Sha256 = 4,
  Sha512 = 8,
}
