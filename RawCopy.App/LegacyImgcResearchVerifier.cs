using RawCopy.Core.LegacyImgc;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace RawCopy.App;

internal static class LegacyImgcResearchVerifier
{
    public static async Task<IReadOnlyList<LegacyImgcVerificationResult>> VerifyDirectoryAsync(
      string directory,
      CancellationToken cancellationToken)
    {
        string root = Path.GetFullPath(directory);
        string outputDirectory = Directory.Exists(root) ? Path.Combine(root, "decoded-imgc-poc") : throw new DirectoryNotFoundException(root);
        Directory.CreateDirectory(outputDirectory);
        string reportPath = Path.Combine(outputDirectory, "verification-report.txt");
        await File.WriteAllTextAsync(reportPath, string.Empty, cancellationToken).ConfigureAwait(false);
        string[] array = ((IEnumerable<string>)Directory.GetFiles(root, "*.imgc", SearchOption.TopDirectoryOnly)).OrderBy<string, string>((Func<string, string>)(path => path), (IComparer<string>)StringComparer.OrdinalIgnoreCase).ToArray<string>();
        List<LegacyImgcVerificationResult> results = array.Length != 0 ? new List<LegacyImgcVerificationResult>(array.Length) : throw new InvalidOperationException("No .imgc files were found in the specified directory.");
        string[] strArray = array;
        for (int index = 0; index < strArray.Length; ++index)
        {
            string str = strArray[index];
            cancellationToken.ThrowIfCancellationRequested();
            string baseName = Path.GetFileNameWithoutExtension(str);
            string rawPath = Path.Combine(root, baseName + ".img");
            string decodedPath = Path.Combine(outputDirectory, baseName + ".decoded.img");
            if (!File.Exists(rawPath))
            {
                LegacyImgcVerificationResult result = new LegacyImgcVerificationResult(baseName, false, 0L, string.Empty, decodedPath, "Matching raw .img file was not found.");
                results.Add(result);
                await LegacyImgcResearchVerifier.AppendReportLineAsync(reportPath, result, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                try
                {
                    await LegacyImgcDecoder.DecodeFileAsync(str, decodedPath, cancellationToken).ConfigureAwait(false);
                    (long, string) rawInfo = await LegacyImgcResearchVerifier.ComputeFileInfoAsync(rawPath, cancellationToken).ConfigureAwait(false);
                    (long, string) valueTuple = await LegacyImgcResearchVerifier.ComputeFileInfoAsync(decodedPath, cancellationToken).ConfigureAwait(false);
                    if (rawInfo.Item1 != valueTuple.Item1)
                    {
                        LegacyImgcVerificationResult result = new LegacyImgcVerificationResult(baseName, false, rawInfo.Item1, rawInfo.Item2, decodedPath, $"Decoded size {valueTuple.Item1:N0} bytes did not match raw size {rawInfo.Item1:N0}.");
                        results.Add(result);
                        await LegacyImgcResearchVerifier.AppendReportLineAsync(reportPath, result, cancellationToken).ConfigureAwait(false);
                        continue;
                    }
                    if (!string.Equals(rawInfo.Item2, valueTuple.Item2, StringComparison.OrdinalIgnoreCase))
                    {
                        LegacyImgcVerificationResult result = new LegacyImgcVerificationResult(baseName, false, rawInfo.Item1, rawInfo.Item2, decodedPath, "Decoded SHA-256 did not match the raw image.");
                        results.Add(result);
                        await LegacyImgcResearchVerifier.AppendReportLineAsync(reportPath, result, cancellationToken).ConfigureAwait(false);
                        continue;
                    }
                    LegacyImgcVerificationResult result1 = new LegacyImgcVerificationResult(baseName, true, rawInfo.Item1, rawInfo.Item2, decodedPath, (string)null);
                    results.Add(result1);
                    await LegacyImgcResearchVerifier.AppendReportLineAsync(reportPath, result1, cancellationToken).ConfigureAwait(false);
                    //rawInfo = ();
                }
                catch (Exception ex)
                {
                    LegacyImgcVerificationResult result = new LegacyImgcVerificationResult(baseName, false, 0L, string.Empty, decodedPath, ex.Message);
                    results.Add(result);
                    await LegacyImgcResearchVerifier.AppendReportLineAsync(reportPath, result, cancellationToken).ConfigureAwait(false);
                }
                baseName = (string)null;
                rawPath = (string)null;
                decodedPath = (string)null;
            }
        }
        strArray = (string[])null;
        return (IReadOnlyList<LegacyImgcVerificationResult>)results;
    }

    private static Task AppendReportLineAsync(
      string reportPath,
      LegacyImgcVerificationResult result,
      CancellationToken cancellationToken)
    {
        string str1;
        if (!result.Success)
            str1 = $"{result.BaseName}: FAILED  {result.ErrorMessage}";
        else
            str1 = $"{result.BaseName}: OK  {result.RawSizeBytes} bytes  SHA-256 {result.RawSha256}";
        string str2 = str1;
        return File.AppendAllTextAsync(reportPath, str2 + Environment.NewLine, cancellationToken);
    }

    private static async Task<(long Length, string Sha256)> ComputeFileInfoAsync(
      string path,
      CancellationToken cancellationToken)
    {
        FileInfo info = new FileInfo(path);
        SHA256 sha256;
        await using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1048576 /*0x100000*/, FileOptions.SequentialScan))
        {
            sha256 = SHA256.Create();
            try
            {
                return (info.Length, Convert.ToHexString(await sha256.ComputeHashAsync((Stream)stream, cancellationToken).ConfigureAwait(false)));
            }
            finally
            {
                sha256?.Dispose();
            }
        }
        throw null;
    }
}
