// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.CopyPlanFactory
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

using System;
using System.Collections.Generic;

#nullable enable
namespace RawCopy.Core;

public static class CopyPlanFactory
{
  public static CopyPlan Create(
    CopyEndpoint source,
    CopyEndpoint target,
    long sourceOffsetBytes = 0,
    long targetOffsetBytes = 0,
    ExistingTargetMode existingTargetMode = ExistingTargetMode.CreateNew,
    bool allowUnlockedSourceRead = false,
    IReadOnlyList<string>? operatorNotes = null,
    IReadOnlyList<JobContextChangeRequest>? stagedJobContextChanges = null,
    CopyHashAlgorithm hashAlgorithms = CopyHashAlgorithm.None)
  {
    EndpointKind kind1 = source.Kind;
    EndpointKind kind2 = target.Kind;
    TransferKind Kind;
    if (kind2 != EndpointKind.ReadOnlyTarget)
    {
      if (kind1 != EndpointKind.PhysicalDrive)
      {
        if (kind1 == EndpointKind.ImageFile)
        {
          if (kind2 != EndpointKind.PhysicalDrive)
          {
            if (kind2 == EndpointKind.ImageFile)
            {
              Kind = TransferKind.ImageToImage;
              goto label_13;
            }
          }
          else
          {
            Kind = TransferKind.ImageToDisk;
            goto label_13;
          }
        }
      }
      else if (kind2 != EndpointKind.PhysicalDrive)
      {
        if (kind2 == EndpointKind.ImageFile)
        {
          Kind = TransferKind.DiskToImage;
          goto label_13;
        }
      }
      else
      {
        Kind = TransferKind.DiskToDisk;
        goto label_13;
      }
      throw new ArgumentOutOfRangeException(nameof (source), "Unsupported source/target combination.");
    }
    Kind = TransferKind.ReadOnly;
label_13:
    return new CopyPlan(Kind, source, target, sourceOffsetBytes, targetOffsetBytes, existingTargetMode, allowUnlockedSourceRead, operatorNotes, stagedJobContextChanges, hashAlgorithms);
  }
}
