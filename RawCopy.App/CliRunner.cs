using RawCopy.Core;
using RawCopy.Core.Imgcv2;
using RawCopy.Core.LegacyImgc;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace RawCopy.App;

internal static class CliRunner
{
    public static async Task<int> RunAsync(CliCommandLine options, AppSettingsStore settingsStore)
    {
        try
        {
            int num;
            switch (options.Command)
            {
                case CliCommandKind.Run:
                    num = await CliRunner.RunCopyAsync(options).ConfigureAwait(false);
                    break;
                case CliCommandKind.MakeTestImage:
                    num = await CliRunner.RunMakeTestImageAsync(options).ConfigureAwait(false);
                    break;
                case CliCommandKind.MakeImgcResearchSet:
                    num = await CliRunner.RunMakeImgcResearchSetAsync(options).ConfigureAwait(false);
                    break;
                case CliCommandKind.VerifyImgcResearchSet:
                    num = await CliRunner.RunVerifyImgcResearchSetAsync(options).ConfigureAwait(false);
                    break;
                case CliCommandKind.Inspect:
                    num = await CliRunner.RunInspectAsync(options).ConfigureAwait(false);
                    break;
                case CliCommandKind.Annotate:
                    num = await CliRunner.RunAnnotateAsync(options).ConfigureAwait(false);
                    break;
                default:
                    num = 0;
                    break;
            }
            return num;
        }
        catch (OperationCanceledException ex)
        {
            CliRunner.WriteError("Operation cancelled.");
            return 2;
        }
        catch (Exception ex)
        {
            CliRunner.WriteError(ex.Message);
            return options.Command == CliCommandKind.Run ? 3 : 2;
        }
    }

    private static async Task<int> RunCopyAsync(CliCommandLine options)
    {
        CopyEndpoint source = await CliRunner.ResolveSourceEndpointAsync(options).ConfigureAwait(false);
        CopyEndpoint target = await CliRunner.ResolveTargetEndpointAsync(options).ConfigureAwait(false);
        CopyHashAlgorithm hashAlgorithms = CopyHashingSession.ParseAlgorithms(options.HashAlgorithmsText);
        List<string> operatorNotes = new List<string>();
        List<JobContextChangeRequest> stagedJobContextChanges = new List<JobContextChangeRequest>();
        long? nullable = options.SourceOffsetBytes;
        long sourceOffsetBytes = nullable.GetValueOrDefault();
        nullable = options.TargetOffsetBytes;
        long targetOffsetBytes = nullable.GetValueOrDefault();
        ExistingTargetMode existingTargetMode = ExistingTargetMode.CreateNew;
        if (options.SimulatePhysicalSource)
            operatorNotes.Add("CLI simulated physical source mode enabled for file-backed testing.");
        if (source.AllowDamagedImageAsSource)
            operatorNotes.Add("CLI confirmed salvage mode for a damaged imgcv2 source. Missing logical tail bytes will be zero-filled.");
        if (options.TargetMode == CliTargetMode.ReadOnly)
            operatorNotes.Add("CLI selected Read Only mode. No output image will be written.");
        if (target.Kind == EndpointKind.ImageFile && File.Exists(target.Path))
        {
            if (options.Resume)
            {
                if (target.IsCompressedImage)
                {
                    Imgcv2InspectionResult inspection = await Imgcv2MetadataReader.ReadAsync(target.Path).ConfigureAwait(false);
                    if (!inspection.Capabilities.CanResume || (object)inspection.LatestCheckpoint == null)
                        throw new InvalidOperationException(inspection.Capabilities.CompatibilityWarning ?? "The selected .imgcv2 target cannot be resumed by this version of the tool.");
                    string failureReason;
                    if (!Imgcv2ResumeValidator.TryValidateSource(source, inspection, out failureReason))
                        throw new InvalidOperationException(failureReason ?? "The selected source does not match the existing .imgcv2 acquisition state.");
                    CopyHashAlgorithm algorithms = CopyHashingSession.ParseAlgorithms(inspection.HashPolicy?.Algorithms);
                    if (algorithms != hashAlgorithms)
                        throw new InvalidOperationException($"The existing .imgcv2 target was created with hashing selection '{CopyHashingSession.FormatAlgorithms(algorithms)}'. Current selection is '{CopyHashingSession.FormatAlgorithms(hashAlgorithms)}'. Resume requires the same hashing selection.");
                    existingTargetMode = ExistingTargetMode.Resume;
                    sourceOffsetBytes = inspection.LatestCheckpoint.CommittedSourceOffsetBytes;
                    targetOffsetBytes = inspection.LatestCheckpoint.CommittedTargetLogicalOffsetBytes;
                    operatorNotes.Add($"CLI selected Resume for existing imgcv2 target at source offset {sourceOffsetBytes:N0} bytes.");
                }
                else
                {
                    if (source.Kind == EndpointKind.PhysicalDrive)
                        throw new InvalidOperationException("Resuming an existing raw .img target is not supported for physical-drive sources. Use .imgcv2 for resumable physical-drive acquisitions, or start a new raw image with --overwrite.");
                    long length = new FileInfo(target.Path).Length;
                    if (length < 0L || length > source.Identity.SizeBytes)
                        throw new InvalidOperationException("The existing raw image is larger than the selected source and cannot be resumed safely.");
                    existingTargetMode = ExistingTargetMode.Resume;
                    sourceOffsetBytes = length;
                    targetOffsetBytes = length;
                    operatorNotes.Add($"CLI selected Continue for existing raw image target at offset {length:N0} bytes.");
                }
            }
            else
            {
                if (!options.Overwrite)
                    throw new InvalidOperationException("The target already exists. Specify --resume or --overwrite.");
                existingTargetMode = ExistingTargetMode.Overwrite;
                operatorNotes.Add($"CLI selected Start New for existing {(target.IsCompressedImage ? ".imgcv2" : "raw image")} target. Existing target image will be discarded and acquisition will restart from byte offset 0.");
            }
        }
        else if (options.Resume)
            throw new InvalidOperationException("--resume requires an existing target file.");
        if (target.Kind == EndpointKind.ImageFile && target.IsCompressedImage && (!string.IsNullOrWhiteSpace(options.JobTag) || !string.IsNullOrWhiteSpace(options.NotesFilePath) || !string.IsNullOrWhiteSpace(options.NotesText)))
        {
            string str = await CliRunner.ReadNotesAsync(options).ConfigureAwait(false);
            stagedJobContextChanges.Add(new JobContextChangeRequest(DateTimeOffset.UtcNow, options.JobTag ?? string.Empty, str ?? string.Empty, true));
        }
        CopyPlan copyPlan = CopyPlanFactory.Create(source, target, sourceOffsetBytes, targetOffsetBytes, existingTargetMode, operatorNotes: (IReadOnlyList<string>)operatorNotes, stagedJobContextChanges: stagedJobContextChanges.Count == 0 ? (IReadOnlyList<JobContextChangeRequest>)null : (IReadOnlyList<JobContextChangeRequest>)stagedJobContextChanges, hashAlgorithms: hashAlgorithms);
        CliFileEndpointStreamFactory streamFactory = new CliFileEndpointStreamFactory(options);
        CopyEngine copyEngine = new CopyEngine((IEndpointStreamFactory)streamFactory);
        CopyExecutionController controller = new CopyExecutionController();
        List<CopyLogEntry> logEntries = new List<CopyLogEntry>();
        Stopwatch lastProgressWrite = Stopwatch.StartNew();
        long lastPrintedBytes = -1;
        bool stopRequested = false;
        CliRunner.DelegateProgress<CopyLogEntry> delegateProgress1 = new CliRunner.DelegateProgress<CopyLogEntry>((Action<CopyLogEntry>)(entry =>
        {
            logEntries.Add(entry);
            CliRunner.WriteInfo($"{entry.TimestampUtc:yyyy-MM-dd HH:mm:ss zzz}   {entry.Message}");
        }));
        CliRunner.DelegateProgress<CopyProgress> delegateProgress2 = new CliRunner.DelegateProgress<CopyProgress>((Action<CopyProgress>)(value =>
        {
            if (options.StopAfterBytes.HasValue && !stopRequested && value.BytesCompleted >= options.StopAfterBytes.Value)
            {
                stopRequested = true;
                controller.RequestStop();
            }
            if (value.BytesCompleted == lastPrintedBytes && value.BytesCompleted == value.TotalBytes || lastProgressWrite.ElapsedMilliseconds < 500L && value.BytesCompleted < value.TotalBytes)
                return;
            lastProgressWrite.Restart();
            lastPrintedBytes = value.BytesCompleted;
            double num = value.TotalBytes > 0L ? 100.0 * (double)value.BytesCompleted / (double)value.TotalBytes : 0.0;
            TimeSpan? estimatedRemaining = value.EstimatedRemaining;
            string str = !estimatedRemaining.HasValue ? "-" : estimatedRemaining.GetValueOrDefault().ToString();
            CliRunner.WriteInfo($"Progress: {num:0.0}%  {value.BytesCompleted:N0}/{value.TotalBytes:N0} bytes  {value.BytesPerSecond / 1048576.0:0.0} MB/s  ETA {str}");
        }));
        CopyPlan plan = copyPlan;
        CliRunner.DelegateProgress<CopyProgress> delegateProgress3 = delegateProgress2;
        CliRunner.DelegateProgress<CopyLogEntry> logProgress = delegateProgress1;
        CopyExecutionController controller1 = controller;
        CancellationToken none = CancellationToken.None;
        await copyEngine.ExecuteAsync(plan, delegateProgress2, delegateProgress1, controller, CancellationToken.None).ConfigureAwait(false);

        CopyCompletionInfo copyCompletionInfo = streamFactory.LastCompletionInfo ?? throw new InvalidOperationException("Copy completed without a completion record.");

        if (!string.IsNullOrWhiteSpace(options.SaveLogPath))
        {
            CliRunner.WriteAllText(options.SaveLogPath, string.Join(Environment.NewLine, logEntries.Select(CliRunner.FormatLogEntry)) + Environment.NewLine);
        }

        if (copyCompletionInfo.HashSummary != null)
        {
            foreach (CopyHashResult result in copyCompletionInfo.HashSummary.Results)
                CliRunner.WriteInfo($"{CopyHashingSession.FormatAlgorithms(result.Algorithm)}: {result.HexDigest}");
        }
        int num1;
        switch (copyCompletionInfo.Status)
        {
            case CopyCompletionStatus.Completed:
                num1 = 0;
                break;
            case CopyCompletionStatus.Stopped:
                num1 = 4;
                break;
            default:
                num1 = 3;
                break;
        }
        int num2 = num1;
        source = (CopyEndpoint)null;
        target = (CopyEndpoint)null;
        operatorNotes = (List<string>)null;
        stagedJobContextChanges = (List<JobContextChangeRequest>)null;
        streamFactory = (CliFileEndpointStreamFactory)null;
        return num2;
    }

    private static async Task<int> RunMakeTestImageAsync(CliCommandLine options)
    {
        await TestImageGenerator.CreateAsync(options.TestImagePath, options.TestImageSizeBytes.Value, options.TestImageLayout, options.TestImageSeed, CancellationToken.None).ConfigureAwait(false);
        CliRunner.WriteInfo($"Created test image '{options.TestImagePath}' ({options.TestImageSizeBytes.Value:N0} bytes, layout {options.TestImageLayout}, seed {options.TestImageSeed}).");
        return 0;
    }

    private static async Task<int> RunMakeImgcResearchSetAsync(CliCommandLine options)
    {
        IReadOnlyList<ImgcResearchArtifact> researchArtifactList = await ImgcResearchSetGenerator.CreateAsync(options.ImgcResearchSetDirectory, options.TestImageSeed, CancellationToken.None).ConfigureAwait(false);
        CliRunner.WriteInfo($"Created legacy .imgc research set in '{options.ImgcResearchSetDirectory}'.");
        foreach (ImgcResearchArtifact researchArtifact in (IEnumerable<ImgcResearchArtifact>)researchArtifactList)
            CliRunner.WriteInfo($"{Path.GetFileName(researchArtifact.Path)}  {researchArtifact.SizeBytes:N0} bytes  SHA-256 {researchArtifact.Sha256}");
        CliRunner.WriteInfo("Manifest: " + Path.Combine(Path.GetFullPath(options.ImgcResearchSetDirectory), "imgc-research-manifest.txt"));
        return 0;
    }

    private static async Task<int> RunVerifyImgcResearchSetAsync(CliCommandLine options)
    {
        IReadOnlyList<LegacyImgcVerificationResult> source = await LegacyImgcResearchVerifier.VerifyDirectoryAsync(options.VerifyImgcResearchSetDirectory, CancellationToken.None).ConfigureAwait(false);
        foreach (LegacyImgcVerificationResult verificationResult in (IEnumerable<LegacyImgcVerificationResult>)source)
        {
            if (verificationResult.Success)
                CliRunner.WriteInfo($"{verificationResult.BaseName}: OK  {verificationResult.RawSizeBytes:N0} bytes  SHA-256 {verificationResult.RawSha256}");
            else
                CliRunner.WriteError($"{verificationResult.BaseName}: FAILED  {verificationResult.ErrorMessage}");
        }
        return source.All<LegacyImgcVerificationResult>((Func<LegacyImgcVerificationResult, bool>)(result => result.Success)) ? 0 : 2;
    }

    private static async Task<int> RunInspectAsync(CliCommandLine options)
    {
        Imgcv2InspectionResult inspection = await Imgcv2MetadataReader.ReadAsync(options.InspectPath).ConfigureAwait(false);
        string text = Imgcv2TextReportBuilder.BuildSummaryText(options.InspectPath, inspection);
        CliRunner.WriteInfo(text);
        if (!string.IsNullOrWhiteSpace(inspection.Capabilities.CompatibilityWarning))
        {
            CliRunner.WriteInfo(string.Empty);
            CliRunner.WriteInfo("Compatibility");
            CliRunner.WriteInfo(inspection.Capabilities.CompatibilityWarning);
        }
        if (!string.IsNullOrWhiteSpace(options.DumpMetadataPath))
            CliRunner.WriteAllText(options.DumpMetadataPath, text);
        if (!string.IsNullOrWhiteSpace(options.DumpLogPath))
            CliRunner.WriteAllText(options.DumpLogPath, string.IsNullOrWhiteSpace(inspection.LogText) ? "No embedded log found." : inspection.LogText);
        if (!string.IsNullOrWhiteSpace(options.DumpLatestJobPath))
            CliRunner.WriteAllText(options.DumpLatestJobPath, Imgcv2TextReportBuilder.BuildLatestJobText(inspection));
        if (!string.IsNullOrWhiteSpace(options.DumpJobHistoryPath))
            CliRunner.WriteAllText(options.DumpJobHistoryPath, Imgcv2TextReportBuilder.BuildAllJobChangesText(options.InspectPath, await Imgcv2MetadataReader.ReadJobContextHistoryAsync(options.InspectPath).ConfigureAwait(false)));
        return 0;
    }

    private static async Task<int> RunAnnotateAsync(CliCommandLine options)
    {
        Imgcv2InspectionResult inspection = await Imgcv2MetadataReader.ReadAsync(options.AnnotatePath).ConfigureAwait(false);
        Imgcv2JobContextEntry latest = inspection.LatestJobContext;
        string tag = options.JobTag ?? latest?.CurrentTag ?? string.Empty;
        Imgcv2JobContextEntry imgcv2JobContextEntry = await Imgcv2JobContextEditor.ApplyChangeAsync(options.AnnotatePath, new JobContextChangeRequest(DateTimeOffset.UtcNow, tag, await CliRunner.ReadNotesAsync(options).ConfigureAwait(false) ?? latest?.CurrentNotes ?? string.Empty, IsPostCompletionAnnotation: inspection.Header.CurrentState == Imgcv2ContainerState.Completed, StateAtCommit: inspection.Header.CurrentState), CancellationToken.None).ConfigureAwait(false);
        if ((object)imgcv2JobContextEntry == null)
        {
            CliRunner.WriteInfo("No Job Tag / Notes change was needed.");
            return 0;
        }
        CliRunner.WriteInfo($"Updated Job Tag / Notes revision {imgcv2JobContextEntry.RevisionNumber} in '{options.AnnotatePath}'.");
        return 0;
    }

    private static async Task<CopyEndpoint> ResolveSourceEndpointAsync(CliCommandLine options)
    {
        string sourcePath = Path.GetFullPath(options.SourcePath);
        if (!File.Exists(sourcePath))
            throw new FileNotFoundException("Source file was not found.", sourcePath);
        if (string.Equals(Path.GetExtension(sourcePath), ".imgcv2", StringComparison.OrdinalIgnoreCase))
        {
            if (options.SimulatePhysicalSource)
                throw new InvalidOperationException("--simulate-physical-source is only supported for raw source files, not .imgcv2 sources.");
            bool allowDamagedSource = false;
            Imgcv2InspectionResult inspection;
            try
            {
                Imgcv2ResumableFixedHeader resumableFixedHeader = await Imgcv2MetadataReader.ValidateStructureAsync(sourcePath).ConfigureAwait(false);
                inspection = await Imgcv2MetadataReader.ReadAsync(sourcePath).ConfigureAwait(false);
            }
            catch (InvalidDataException ex) when (options.AllowDamagedImgcv2)
            {
                Imgcv2DamagedSourceInfo damagedSourceInfo = await Imgcv2MetadataReader.InspectDamagedSourceAsync(sourcePath).ConfigureAwait(false);
                CliRunner.WriteInfo(ex.Message);
                CliRunner.WriteInfo(damagedSourceInfo.DamageDescription);
                inspection = await Imgcv2MetadataReader.ReadAsync(sourcePath).ConfigureAwait(false);
                allowDamagedSource = true;
            }
            if (!inspection.Capabilities.CanReadAsSource)
                throw new InvalidOperationException(inspection.Capabilities.CompatibilityWarning ?? "This imgcv2 image cannot be used as a source.");
            if (!string.IsNullOrWhiteSpace(inspection.Capabilities.CompatibilityWarning))
                CliRunner.WriteInfo(inspection.Capabilities.CompatibilityWarning);
            Imgcv2SourceInfo sourceInfo = inspection.SourceInfo;
            return new CopyEndpoint(EndpointKind.ImageFile, sourcePath, new DeviceIdentity(sourceInfo?.Model ?? Path.GetFileName(sourcePath), sourceInfo?.Firmware ?? string.Empty, sourceInfo?.SerialNumber ?? string.Empty, inspection.Header.LogicalImageSizeBytes, (int?)sourceInfo?.SectorSize ?? 512 /*0x0200*/, sourceInfo?.BusType ?? "IMAGE-IMGCV2", (int?)sourceInfo?.MaximumTransferBytes ?? 1048576 /*0x100000*/, ((bool?)sourceInfo?.Removable).GetValueOrDefault()), true, sourceInfo?.AssociatedVolumes, AllowDamagedImageAsSource: allowDamagedSource);
        }
        if (string.Equals(Path.GetExtension(sourcePath), ".imgc", StringComparison.OrdinalIgnoreCase))
        {
            if (options.SimulatePhysicalSource)
                throw new InvalidOperationException("--simulate-physical-source is only supported for raw source files, not legacy .imgc sources.");
            LegacyImgcInspectionResult inspectionResult = await LegacyImgcContainerReader.InspectAsync(sourcePath).ConfigureAwait(false);
            return new CopyEndpoint(EndpointKind.ImageFile, sourcePath, new DeviceIdentity(Path.GetFileName(sourcePath), string.Empty, string.Empty, inspectionResult.LogicalBytesFromRecords, 512 /*0x0200*/, "IMAGE-IMGC", 1048576 /*0x100000*/, false), false);
        }
        FileInfo fileInfo = new FileInfo(sourcePath);
        int Kind = options.SimulatePhysicalSource ? 0 : 1;
        string BusType = options.SimulatePhysicalSource ? "SIMULATED-PHYSICAL" : "IMAGE-RAW";
        string str = options.SimulatePhysicalSource ? "SIMULATED" : (string)null;
        DeviceIdentity deviceIdentity = new DeviceIdentity(Path.GetFileName(sourcePath), string.Empty, string.Empty, fileInfo.Length, 512 /*0x0200*/, BusType, 1048576 /*0x100000*/, false);
        string path = sourcePath;
        DeviceIdentity Identity = deviceIdentity;
        string AssociatedVolumes = str;
        return new CopyEndpoint((EndpointKind)Kind, path, Identity, false, AssociatedVolumes);
    }

    private static async Task<CopyEndpoint> ResolveTargetEndpointAsync(CliCommandLine options)
    {
        if (options.TargetMode == CliTargetMode.ReadOnly)
            return new CopyEndpoint(EndpointKind.ReadOnlyTarget, "Read Only", new DeviceIdentity("Read Only", string.Empty, string.Empty, 0L, 512 /*0x0200*/, "READ-ONLY", 1048576 /*0x100000*/, false), false);
        string fullPath = Path.GetFullPath(options.TargetPath);
        bool IsCompressedImage = options.TargetMode == CliTargetMode.Imgcv2 || string.Equals(Path.GetExtension(fullPath), ".imgcv2", StringComparison.OrdinalIgnoreCase);
        long length = File.Exists(fullPath) ? new FileInfo(fullPath).Length : 0L;
        DeviceIdentity Identity = new DeviceIdentity(Path.GetFileName(fullPath), string.Empty, string.Empty, length, 512 /*0x0200*/, IsCompressedImage ? "IMAGE-IMGCV2" : "IMAGE-RAW", 1048576 /*0x100000*/, false);
        return new CopyEndpoint(EndpointKind.ImageFile, fullPath, Identity, IsCompressedImage);
    }

    private static async Task<string?> ReadNotesAsync(CliCommandLine options)
    {
        if (!string.IsNullOrWhiteSpace(options.NotesText))
            return options.NotesText;
        return !string.IsNullOrWhiteSpace(options.NotesFilePath) ? await File.ReadAllTextAsync(options.NotesFilePath).ConfigureAwait(false) : (string)null;
    }

    private static void WriteAllText(string path, string text)
    {
        string fullPath = Path.GetFullPath(path);
        string directoryName = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrWhiteSpace(directoryName))
            Directory.CreateDirectory(directoryName);
        File.WriteAllText(fullPath, text);
    }

    private static string FormatLogEntry(CopyLogEntry entry)
    {
        return $"{entry.TimestampUtc:yyyy-MM-dd HH:mm:ss zzz}   {entry.Message}";
    }

    private static void WriteInfo(string text) => Console.WriteLine(text);

    private static void WriteError(string text) => Console.Error.WriteLine(text);

    private sealed class DelegateProgress<T> : IProgress<T>
    {
        private readonly Action<T> handler;

        public DelegateProgress(Action<T> handler) => this.handler = handler;

        public void Report(T value) => this.handler(value);
    }
}
