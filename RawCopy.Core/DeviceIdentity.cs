// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.DeviceIdentity
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

#nullable enable
namespace RawCopy.Core;

public sealed record DeviceIdentity(
  string Model,
  string Firmware,
  string SerialNumber,
  long SizeBytes,
  int SectorSize,
  string BusType,
  int MaximumTransferBytes,
  bool Removable)
;
