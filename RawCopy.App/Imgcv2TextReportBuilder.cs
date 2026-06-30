using RawCopy.Core.Imgcv2;
using System;
using System.Collections.Generic;

namespace RawCopy.App;

internal static class Imgcv2TextReportBuilder
{
    public static string BuildSummaryText(string path, Imgcv2InspectionResult inspection)
    {
        List<string> stringList1 = new List<string>();
        stringList1.Add("File");
        stringList1.Add(Line("Path", (object)path));
        stringList1.Add(Line("Format", (object)("imgcv2 " + inspection.Capabilities.DisplayVersion)));
        stringList1.Add(Line("Profile", (object)inspection.Capabilities.ProfileName));
        stringList1.Add(Line("Logical Size", (object)Imgcv2TextReportBuilder.FormatSize(inspection.Header.LogicalImageSizeBytes)));
        stringList1.Add(Line("Block Size", (object)Imgcv2TextReportBuilder.FormatSize((long)inspection.Header.BlockSizeBytes)));
        stringList1.Add(Line("Compression", (object)inspection.Header.CompressionAlgorithm));
        stringList1.Add(Line("State", (object)inspection.Header.CurrentState));
        stringList1.Add(Line("Workflow Compatibility", (object)(inspection.Capabilities.CompatibilityWarning ?? "Current")));
        stringList1.Add(string.Empty);
        stringList1.Add("Session");
        DateTimeOffset? nullable1 = (DateTimeOffset?)inspection.SessionSummary?.StartedUtc;
        stringList1.Add(Line("Started", (object)(nullable1 ?? DateTimeOffset.FromUnixTimeMilliseconds(inspection.Header.SessionStartUnixMilliseconds))));
        nullable1 = (DateTimeOffset?)inspection.SessionSummary?.StoppedUtc;
        stringList1.Add(Line("Stopped", (object)(nullable1 ?? ((object)inspection.Footer != null ? new DateTimeOffset?(DateTimeOffset.FromUnixTimeMilliseconds(inspection.Footer.SessionStopUnixMilliseconds)) : new DateTimeOffset?()))));
        stringList1.Add(Line("Elapsed", (object)inspection.Footer != null ? (object)TimeSpan.FromMilliseconds(inspection.Footer.WallClockElapsedMilliseconds) : (object)null));
        stringList1.Add(Line("Average Speed", (object)inspection.Footer != null ? (object)Imgcv2TextReportBuilder.FormatRate(inspection.Footer.AverageBytesPerSecond) : (object)(string)null));
        Imgcv2CompletionFooterTrailer footer1 = inspection.Footer;
        stringList1.Add(Line("Status", (object)(Imgcv2ContainerState)((object)footer1 != null ? (int)footer1.FinalState : (int)inspection.Header.CurrentState)));
        long? nullable2 = inspection.LatestCheckpoint?.TimestampUnixMilliseconds;
        stringList1.Add(Line("Latest Checkpoint", !nullable2.HasValue ? (object)null : (object)DateTimeOffset.FromUnixTimeMilliseconds(nullable2.GetValueOrDefault())));
        stringList1.Add(Line("Source Start Offset", (object)inspection.Header.SourceStartOffsetBytes));
        stringList1.Add(Line("Target Start Offset", (object)inspection.Header.TargetStartOffsetBytes));
        stringList1.Add(Line("Effective Speed", (object)inspection.Footer != null ? (object)Imgcv2TextReportBuilder.FormatRate(inspection.Footer.EffectiveBytesPerSecond) : (object)(string)null));
        stringList1.Add(string.Empty);
        stringList1.Add("Statistics");
        stringList1.Add(Line("Logical Blocks", (object)inspection.Header.LogicalBlockCount));
        Imgcv2CompletionFooterTrailer footer2 = inspection.Footer;
        long? nullable3;
        if ((object)footer2 == null)
        {
            nullable2 = new long?();
            nullable3 = nullable2;
        }
        else
            nullable3 = new long?(footer2.ZeroBlockCount);
        stringList1.Add(Line("Zero Blocks", (object)nullable3));
        Imgcv2CompletionFooterTrailer footer3 = inspection.Footer;
        long? nullable4;
        if ((object)footer3 == null)
        {
            nullable2 = new long?();
            nullable4 = nullable2;
        }
        else
            nullable4 = new long?(footer3.FillFFBlockCount);
        stringList1.Add(Line("FF Blocks", (object)nullable4));
        Imgcv2CompletionFooterTrailer footer4 = inspection.Footer;
        long? nullable5;
        if ((object)footer4 == null)
        {
            nullable2 = new long?();
            nullable5 = nullable2;
        }
        else
            nullable5 = new long?(footer4.RawBlockCount);
        stringList1.Add(Line("Raw Blocks", (object)nullable5));
        Imgcv2CompletionFooterTrailer footer5 = inspection.Footer;
        long? nullable6;
        if ((object)footer5 == null)
        {
            nullable2 = new long?();
            nullable6 = nullable2;
        }
        else
            nullable6 = new long?(footer5.Lz4BlockCount);
        stringList1.Add(Line("LZ4 Blocks", (object)nullable6));
        Imgcv2Statistics statistics = inspection.Statistics;
        long? nullable7;
        if ((object)statistics == null)
        {
            nullable2 = new long?();
            nullable7 = nullable2;
        }
        else
            nullable7 = statistics.StoredPayloadBytes;
        nullable2 = nullable7;
        stringList1.Add(Line("Stored Payload Bytes", (object)Imgcv2TextReportBuilder.FormatSize(nullable2.GetValueOrDefault())));
        double? compressionRatio = (double?)inspection.Statistics?.CompressionRatio;
        stringList1.Add(Line("Compression Ratio", (object)(!compressionRatio.HasValue ? "-" : compressionRatio.GetValueOrDefault().ToString("0.000"))));
        stringList1.Add(string.Empty);
        stringList1.Add("Source");
        stringList1.Add(Line("Display Name", (object)inspection.SourceInfo?.DisplayName));
        stringList1.Add(Line("Model", (object)inspection.SourceInfo?.Model));
        stringList1.Add(Line("Serial", (object)inspection.SourceInfo?.SerialNumber));
        stringList1.Add(Line("Bus", (object)inspection.SourceInfo?.BusType));
        stringList1.Add(Line("Associated Volumes", (object)inspection.SourceInfo?.AssociatedVolumes));
        stringList1.Add(string.Empty);
        stringList1.Add("Intended Target");
        stringList1.Add(Line("Display Name", (object)inspection.IntendedTargetInfo?.DisplayName));
        stringList1.Add(Line("Model", (object)inspection.IntendedTargetInfo?.Model));
        stringList1.Add(Line("Serial", (object)inspection.IntendedTargetInfo?.SerialNumber));
        stringList1.Add(Line("Bus", (object)inspection.IntendedTargetInfo?.BusType));
        List<string> values = stringList1;
        if ((object)inspection.FinalTargetInfo != null)
        {
            values.Add(string.Empty);
            values.Add("Final Target");
            values.Add(Line("Display Name", (object)inspection.FinalTargetInfo.DisplayName));
            values.Add(Line("Model", (object)inspection.FinalTargetInfo.Model));
            values.Add(Line("Serial", (object)inspection.FinalTargetInfo.SerialNumber));
            values.Add(Line("Bus", (object)inspection.FinalTargetInfo.BusType));
        }
        values.Add(string.Empty);
        values.Add("Hashes");
        values.Add(Line("Enabled", (object)(bool?)inspection.HashPolicy?.Enabled));
        values.Add(Line("Algorithms", (object)inspection.HashPolicy?.Algorithms));
        values.Add(Line("Mode", (object)inspection.HashPolicy?.Mode));
        values.Add(Line("Coverage", (object)inspection.HashPolicy?.Coverage));
        values.Add(Line("Replay On Resume", (object)(bool?)inspection.HashPolicy?.ReplayOnResumeSupported));
        List<string> stringList2 = values;
        Imgcv2HashSummaryMetadata hashSummary1 = inspection.HashSummary;
        long? nullable8;
        if ((object)hashSummary1 == null)
        {
            nullable2 = new long?();
            nullable8 = nullable2;
        }
        else
            nullable8 = hashSummary1.BytesHashed;
        string str1 = Line("Bytes Hashed", (object)nullable8);
        stringList2.Add(str1);
        List<string> stringList3 = values;
        Imgcv2HashSummaryMetadata hashSummary2 = inspection.HashSummary;
        long? nullable9;
        if ((object)hashSummary2 == null)
        {
            nullable2 = new long?();
            nullable9 = nullable2;
        }
        else
            nullable9 = hashSummary2.ReplayedBytes;
        string str2 = Line("Replayed Bytes", (object)nullable9);
        stringList3.Add(str2);
        values.Add(Line("MD5", (object)inspection.HashSummary?.Md5));
        values.Add(Line("SHA-1", (object)inspection.HashSummary?.Sha1));
        values.Add(Line("SHA-256", (object)inspection.HashSummary?.Sha256));
        values.Add(Line("SHA-512", (object)inspection.HashSummary?.Sha512));
        return string.Join(Environment.NewLine, (IEnumerable<string>)values);

        static string Line(string key, object? value) => $"{key}: {value ?? (object)"-"}";
    }

    public static string BuildLatestJobText(Imgcv2InspectionResult inspection)
    {
        if (!inspection.Capabilities.CanExportJobHistory && (object)inspection.LatestJobContext == null)
            return "This imgcv2 image uses an older/basic compatibility profile. Job Tag / Notes history is not available for export from this file.";
        if ((object)inspection.LatestJobContext == null)
            return "No Job Tag or Notes are stored in this imgcv2 image.";
        Imgcv2JobContextEntry latestJobContext = inspection.LatestJobContext;
        List<string> values = new List<string>();
        values.Add($"Latest Revision: {latestJobContext.RevisionNumber}");
        values.Add($"Updated: {latestJobContext.TimestampUtc:yyyy-MM-dd HH:mm:ss zzz}");
        values.Add($"State: {latestJobContext.ContainerState}");
        values.Add($"Source Offset: {latestJobContext.SourceOffsetBytes:N0} bytes");
        values.Add($"Target Offset: {latestJobContext.TargetLogicalOffsetBytes:N0} bytes");
        values.Add(string.Empty);
        values.Add("Job Tag");
        values.Add(string.IsNullOrWhiteSpace(latestJobContext.CurrentTag) ? "(empty)" : latestJobContext.CurrentTag);
        values.Add(string.Empty);
        values.Add("Notes");
        values.Add(string.IsNullOrWhiteSpace(latestJobContext.CurrentNotes) ? "(empty)" : latestJobContext.CurrentNotes);
        return string.Join(Environment.NewLine, (IEnumerable<string>)values);
    }

    public static string BuildAllJobChangesText(
      string path,
      IReadOnlyList<Imgcv2JobContextEntry> history)
    {
        List<string> values = new List<string>()
    {
      "Path: " + path,
      string.Empty
    };
        foreach (Imgcv2JobContextEntry imgcv2JobContextEntry in (IEnumerable<Imgcv2JobContextEntry>)history)
        {
            values.Add($"[{imgcv2JobContextEntry.TimestampUtc:yyyy-MM-dd HH:mm:ss zzz}] Revision {imgcv2JobContextEntry.RevisionNumber}");
            values.Add($"State: {imgcv2JobContextEntry.ContainerState}");
            values.Add($"Source Offset: {imgcv2JobContextEntry.SourceOffsetBytes:N0} bytes");
            values.Add($"Target Offset: {imgcv2JobContextEntry.TargetLogicalOffsetBytes:N0} bytes");
            if ((imgcv2JobContextEntry.ChangeFlags & Imgcv2JobContextChangeFlags.TagChanged) != Imgcv2JobContextChangeFlags.None || (imgcv2JobContextEntry.ChangeFlags & Imgcv2JobContextChangeFlags.InitialState) != Imgcv2JobContextChangeFlags.None)
                values.Add($"Job Tag: '{imgcv2JobContextEntry.PreviousTag}' -> '{imgcv2JobContextEntry.CurrentTag}'");
            else
                values.Add($"Job Tag: '{imgcv2JobContextEntry.CurrentTag}'");
            values.Add("Notes:");
            values.Add(string.IsNullOrWhiteSpace(imgcv2JobContextEntry.CurrentNotes) ? "(empty)" : imgcv2JobContextEntry.CurrentNotes);
            values.Add(string.Empty);
        }
        return string.Join(Environment.NewLine, (IEnumerable<string>)values);
    }

    private static string FormatSize(long bytes)
    {
        if (bytes <= 0L)
            return "0 B";
        string[] strArray = new string[5]
        {
      "B",
      "KB",
      "MB",
      "GB",
      "TB"
        };
        double num = (double)bytes;
        int index;
        for (index = 0; num >= 1024.0 && index < strArray.Length - 1; ++index)
            num /= 1024.0;
        return $"{num:0.0} {strArray[index]}";
    }

    private static string FormatRate(long bytesPerSecond)
    {
        return bytesPerSecond <= 0L ? "0 B/s" : Imgcv2TextReportBuilder.FormatSize(bytesPerSecond) + "/s";
    }
}
