using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace RawCopy.App;

internal static class ImgcResearchSetGenerator
{
    private const long StandardCaseSizeBytes = 33554432 /*0x02000000*/;
    private const long OddTailCaseSizeBytes = 33566777;
    private const int LegacyBlockSize = 65536 /*0x010000*/;

    public static async Task<IReadOnlyList<ImgcResearchArtifact>> CreateAsync(
      string outputDirectory,
      int seed,
      CancellationToken cancellationToken)
    {
        string root = Path.GetFullPath(outputDirectory);
        Directory.CreateDirectory(root);
        List<ImgcResearchArtifact> artifacts = new List<ImgcResearchArtifact>();
        List<ImgcResearchArtifact> researchArtifactList = artifacts;
        researchArtifactList.Add(await ImgcResearchSetGenerator.CreateStandardCaseAsync(root, "imgc-research-zero-32MiB.img", 33554432L /*0x02000000*/, CliTestImageLayout.Zero, seed, "All-zero image. Expected to exercise legacy 'omg!' zero-block records only.", cancellationToken).ConfigureAwait(false));
        researchArtifactList = (List<ImgcResearchArtifact>)null;
        researchArtifactList = artifacts;
        researchArtifactList.Add(await ImgcResearchSetGenerator.CreateStandardCaseAsync(root, "imgc-research-ff-32MiB.img", 33554432L /*0x02000000*/, CliTestImageLayout.Ff, seed, "All-0xFF image. Useful for checking whether legacy .imgc emits compressed blocks for highly repetitive non-zero data.", cancellationToken).ConfigureAwait(false));
        researchArtifactList = (List<ImgcResearchArtifact>)null;
        researchArtifactList = artifacts;
        researchArtifactList.Add(await ImgcResearchSetGenerator.CreateStandardCaseAsync(root, "imgc-research-random-32MiB.img", 33554432L /*0x02000000*/, CliTestImageLayout.Random, seed, "Pseudo-random image. Expected to produce incompressible 'lol!' blocks.", cancellationToken).ConfigureAwait(false));
        researchArtifactList = (List<ImgcResearchArtifact>)null;
        researchArtifactList = artifacts;
        ConfiguredTaskAwaitable<ImgcResearchArtifact> configuredTaskAwaitable = ImgcResearchSetGenerator.CreateMixed64kCaseAsync(root, seed, cancellationToken).ConfigureAwait(false);
        researchArtifactList.Add(await configuredTaskAwaitable);
        researchArtifactList = (List<ImgcResearchArtifact>)null;
        researchArtifactList = artifacts;
        configuredTaskAwaitable = ImgcResearchSetGenerator.CreateOddTailCaseAsync(root, seed, cancellationToken).ConfigureAwait(false);
        researchArtifactList.Add(await configuredTaskAwaitable);
        researchArtifactList = (List<ImgcResearchArtifact>)null;
        await File.WriteAllTextAsync(Path.Combine(root, "imgc-research-manifest.txt"), ImgcResearchSetGenerator.BuildManifest((IReadOnlyList<ImgcResearchArtifact>)artifacts, seed), cancellationToken).ConfigureAwait(false);
        IReadOnlyList<ImgcResearchArtifact> async = (IReadOnlyList<ImgcResearchArtifact>)artifacts;
        root = (string)null;
        artifacts = (List<ImgcResearchArtifact>)null;
        return async;
    }

    private static async Task<ImgcResearchArtifact> CreateStandardCaseAsync(
      string root,
      string fileName,
      long sizeBytes,
      CliTestImageLayout layout,
      int seed,
      string purpose,
      CancellationToken cancellationToken)
    {
        string path = Path.Combine(root, fileName);
        await TestImageGenerator.CreateAsync(path, sizeBytes, layout, seed, cancellationToken).ConfigureAwait(false);
        ImgcResearchArtifact standardCaseAsync = await ImgcResearchSetGenerator.FinalizeArtifactAsync(path, purpose, cancellationToken).ConfigureAwait(false);
        path = (string)null;
        return standardCaseAsync;
    }

    private static async Task<ImgcResearchArtifact> CreateMixed64kCaseAsync(
      string root,
      int seed,
      CancellationToken cancellationToken)
    {
        string path = Path.Combine(root, "imgc-research-mixed-64KiB-32MiB.img");
        byte[] block = new byte[65536 /*0x010000*/];
        Random random = new Random(seed ^ 23063);
        await using (FileStream stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None, 1048576 /*0x100000*/, FileOptions.SequentialScan))
        {
            for (int blockIndex = 0; blockIndex < 512 /*0x0200*/; ++blockIndex)
            {
                cancellationToken.ThrowIfCancellationRequested();
                ImgcResearchSetGenerator.FillMixedLegacyBlock((Span<byte>)block, (long)blockIndex, random, seed);
                await stream.WriteAsync((ReadOnlyMemory<byte>)block, cancellationToken).ConfigureAwait(false);
            }
            await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
        }
        return await ImgcResearchSetGenerator.FinalizeArtifactAsync(path, "Alternating 64 KiB legacy-style blocks: zero, 0xFF, deterministic pattern, pseudo-random. Useful for inspecting per-block .imgc record behavior against the old 64 KiB block size.", cancellationToken).ConfigureAwait(false);
    }

    private static async Task<ImgcResearchArtifact> CreateOddTailCaseAsync(
      string root,
      int seed,
      CancellationToken cancellationToken)
    {
        string path = Path.Combine(root, "imgc-research-odd-tail-sectortext.img");
        await TestImageGenerator.CreateAsync(path, 33566777L, CliTestImageLayout.SectorText, seed, cancellationToken).ConfigureAwait(false);
        ImgcResearchArtifact oddTailCaseAsync = await ImgcResearchSetGenerator.FinalizeArtifactAsync(path, "Sector-text image with a non-64 KiB tail (+12,345 bytes). Useful for validating final partial-block handling in legacy .imgc.", cancellationToken).ConfigureAwait(false);
        path = (string)null;
        return oddTailCaseAsync;
    }

    private static void FillMixedLegacyBlock(
      Span<byte> block,
      long blockIndex,
      Random random,
      int seed)
    {
        switch (blockIndex % 4L)
        {
            case 0:
                block.Clear();
                break;
            case 1:
                block.Fill(byte.MaxValue);
                break;
            case 2:
                ImgcResearchSetGenerator.FillPattern(block, blockIndex, seed);
                break;
            default:
                random.NextBytes(block);
                break;
        }
    }

    private static void FillPattern(Span<byte> buffer, long blockIndex, int seed)
    {
        for (int index = 0; index < buffer.Length; ++index)
            buffer[index] = (byte)((index + seed + (int)(blockIndex % 251L)) % 251);
    }

    private static async Task<ImgcResearchArtifact> FinalizeArtifactAsync(
      string path,
      string purpose,
      CancellationToken cancellationToken)
    {
        string Sha256 = await ImgcResearchSetGenerator.ComputeSha256Async(path, cancellationToken).ConfigureAwait(false);
        return new ImgcResearchArtifact(Path.GetFullPath(path), new FileInfo(path).Length, Sha256, purpose);
    }

    private static async Task<string> ComputeSha256Async(
      string path,
      CancellationToken cancellationToken)
    {
        SHA256 sha256;
        await using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1048576 /*0x100000*/, FileOptions.SequentialScan))
        {
            sha256 = SHA256.Create();
            try
            {
                return Convert.ToHexString(await sha256.ComputeHashAsync((Stream)stream, cancellationToken).ConfigureAwait(false));
            }
            finally
            {
                sha256?.Dispose();
            }
        }
        sha256 = (SHA256)null;
        throw null;
    }

    private static string BuildManifest(IReadOnlyList<ImgcResearchArtifact> artifacts, int seed)
    {
        StringBuilder stringBuilder1 = new StringBuilder();
        stringBuilder1.AppendLine("Legacy .imgc research set");
        StringBuilder stringBuilder2 = stringBuilder1;
        StringBuilder stringBuilder3 = stringBuilder2;
        StringBuilder.AppendInterpolatedStringHandler interpolatedStringHandler1 = new StringBuilder.AppendInterpolatedStringHandler(11, 1, stringBuilder2);
        interpolatedStringHandler1.AppendLiteral("Generated: ");
        interpolatedStringHandler1.AppendFormatted<DateTimeOffset>(DateTimeOffset.Now, "yyyy-MM-dd HH:mm:ss zzz");
        ref StringBuilder.AppendInterpolatedStringHandler local1 = ref interpolatedStringHandler1;
        stringBuilder3.AppendLine(ref local1);
        StringBuilder stringBuilder4 = stringBuilder1;
        StringBuilder stringBuilder5 = stringBuilder4;
        interpolatedStringHandler1 = new StringBuilder.AppendInterpolatedStringHandler(6, 1, stringBuilder4);
        interpolatedStringHandler1.AppendLiteral("Seed: ");
        interpolatedStringHandler1.AppendFormatted(seed.ToString((IFormatProvider)CultureInfo.InvariantCulture));
        ref StringBuilder.AppendInterpolatedStringHandler local2 = ref interpolatedStringHandler1;
        stringBuilder5.AppendLine(ref local2);
        stringBuilder1.AppendLine();
        stringBuilder1.AppendLine("Manual next step:");
        stringBuilder1.AppendLine("1. Open each .img file in legacy HDD Raw Copy Tool v1.");
        stringBuilder1.AppendLine("2. Save it as a .imgc target.");
        stringBuilder1.AppendLine("3. Keep the generated .img alongside the resulting .imgc for byte-for-byte comparison.");
        stringBuilder1.AppendLine();
        foreach (ImgcResearchArtifact artifact in (IEnumerable<ImgcResearchArtifact>)artifacts)
        {
            stringBuilder1.AppendLine(Path.GetFileName(artifact.Path));
            StringBuilder stringBuilder6 = stringBuilder1;
            StringBuilder stringBuilder7 = stringBuilder6;
            StringBuilder.AppendInterpolatedStringHandler interpolatedStringHandler2 = new StringBuilder.AppendInterpolatedStringHandler(14, 1, stringBuilder6);
            interpolatedStringHandler2.AppendLiteral("  Size bytes: ");
            interpolatedStringHandler2.AppendFormatted(artifact.SizeBytes.ToString((IFormatProvider)CultureInfo.InvariantCulture));
            ref StringBuilder.AppendInterpolatedStringHandler local3 = ref interpolatedStringHandler2;
            stringBuilder7.AppendLine(ref local3);
            StringBuilder stringBuilder8 = stringBuilder1;
            StringBuilder stringBuilder9 = stringBuilder8;
            interpolatedStringHandler2 = new StringBuilder.AppendInterpolatedStringHandler(11, 1, stringBuilder8);
            interpolatedStringHandler2.AppendLiteral("  SHA-256: ");
            interpolatedStringHandler2.AppendFormatted(artifact.Sha256);
            ref StringBuilder.AppendInterpolatedStringHandler local4 = ref interpolatedStringHandler2;
            stringBuilder9.AppendLine(ref local4);
            StringBuilder stringBuilder10 = stringBuilder1;
            StringBuilder stringBuilder11 = stringBuilder10;
            interpolatedStringHandler2 = new StringBuilder.AppendInterpolatedStringHandler(11, 1, stringBuilder10);
            interpolatedStringHandler2.AppendLiteral("  Purpose: ");
            interpolatedStringHandler2.AppendFormatted(artifact.Purpose);
            ref StringBuilder.AppendInterpolatedStringHandler local5 = ref interpolatedStringHandler2;
            stringBuilder11.AppendLine(ref local5);
            stringBuilder1.AppendLine();
        }
        return stringBuilder1.ToString();
    }
}
