// Decompiled with JetBrains decompiler
// Type: RawCopy.Core.AppIdentity
// Assembly: RawCopy.Core, Version=2.2.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 735CCAE4-6B66-482C-A31F-74C20733453A
// Assembly location: C:\Users\Puyodead1\Downloads\dump\Dumps\RawCopy.Core.dll

using System;
using System.Reflection;

#nullable enable
namespace RawCopy.Core;

public static class AppIdentity
{
  public const string ProductName = "HDD Raw Copy Tool";
  public const string ProductSettingsName = "HDD Raw Copy Tool";
  public const string WebsiteUrl = "https://hddguru.com";
  public const string WebsiteLabel = "hddguru.com";
  private static readonly Lazy<string> ProductVersionLazy = new Lazy<string>((Func<string>) (() =>
  {
    Assembly assembly = typeof (AppIdentity).Assembly;
    return assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? assembly.GetName().Version?.ToString() ?? "unknown";
  }));

  public static string ProductVersionShort => AppIdentity.ProductVersionLazy.Value;

  public static string ProductDisplayName
  {
    get => "HDD Raw Copy Tool v" + AppIdentity.ProductVersionShort;
  }

  public static string ProductBannerText
  {
    get => AppIdentity.ProductDisplayName + "; https://hddguru.com";
  }

  public static string CommandLineHelpTitle
  {
    get => AppIdentity.ProductDisplayName + " command line parameters";
  }

  public static string TestMenuWindowTitle => AppIdentity.ProductDisplayName + " - Test Menu";
}
