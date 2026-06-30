using RawCopy.Core;
using RawCopy.Core.Imgcv2;
using RawCopy.Core.LegacyImgc;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;

namespace RawCopy.App;

internal sealed class CliFileEndpointStreamFactory : IEndpointStreamFactory
{
    private readonly CliCommandLine options;

    public CliFileEndpointStreamFactory(CliCommandLine options) => this.options = options;

    public CopyCompletionInfo? LastCompletionInfo { get; private set; }

    public Task<ICopyExecutionSession> PrepareAsync(
      CopyPlan plan,
      long totalBytes,
      IProgress<CopyLogEntry>? logProgress,
      CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        CliFileEndpointStreamFactory.ValidateTargetImageSpace(plan, totalBytes);
        return Task.FromResult<ICopyExecutionSession>((ICopyExecutionSession)new CliFileEndpointStreamFactory.CliCopyExecutionSession(plan, totalBytes, logProgress, (Action<CopyCompletionInfo>)(completion => this.LastCompletionInfo = completion)));
    }

    public Task<Stream> OpenSourceReadAsync(
      CopyEndpoint endpoint,
      CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (endpoint.Kind == EndpointKind.ImageFile && CliFileEndpointStreamFactory.IsImgcv2Path(endpoint.Path))
            return !endpoint.AllowDamagedImageAsSource ? CliFileEndpointStreamFactory.OpenImgcv2SourceAsync(endpoint.Path, cancellationToken) : CliFileEndpointStreamFactory.OpenDamagedImgcv2SourceAsync(endpoint.Path, cancellationToken);
        if (endpoint.Kind == EndpointKind.ImageFile && CliFileEndpointStreamFactory.IsLegacyImgcPath(endpoint.Path))
            return CliFileEndpointStreamFactory.OpenLegacyImgcSourceAsync(endpoint.Path, cancellationToken);
        Stream stream = (Stream)new FileStream(endpoint.Path, FileMode.Open, FileAccess.Read, FileShare.Read, 1048576 /*0x100000*/, FileOptions.SequentialScan);
        if (this.options.InjectReadFailureOffsets.Count > 0 || this.options.Inject4kFailureOffsets.Count > 0)
            stream = (Stream)new CliFileEndpointStreamFactory.FaultInjectingReadStream(stream, this.options.InjectReadFailureOffsets, this.options.Inject4kFailureOffsets);
        return Task.FromResult<Stream>(stream);
    }

    public async Task<Stream?> OpenHashReplayAsync(CopyPlan plan, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (plan.ExistingTargetMode != ExistingTargetMode.Resume || plan.Target.Kind != EndpointKind.ImageFile)
            return (Stream)null;
        if (plan.Target.IsCompressedImage)
        {
            FileStream fileStream = new FileStream(plan.Target.Path, FileMode.Open, FileAccess.Read, FileShare.Read, 1048576 /*0x100000*/, FileOptions.SequentialScan);
            object obj;
            int num;
            return (Stream)await Imgcv2ReadStream.CreateCommittedAsync((Stream)fileStream, cancellationToken).ConfigureAwait(false);
        }
        return (Stream)new FileStream(plan.Target.Path, FileMode.Open, FileAccess.Read, FileShare.Read, 1048576 /*0x100000*/, FileOptions.SequentialScan);
    }

    private static async Task<Stream> OpenImgcv2SourceAsync(
      string path,
      CancellationToken cancellationToken)
    {
        FileStream fileStream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1048576 /*0x100000*/, FileOptions.SequentialScan);
        object obj;
        Stream stream;
        int num;
        Imgcv2ResumableFixedHeader resumableFixedHeader = await Imgcv2MetadataReader.ValidateStructureAsync((Stream)fileStream, cancellationToken).ConfigureAwait(false);
        fileStream.Seek(0L, SeekOrigin.Begin);
        stream = (Stream)await Imgcv2ReadStream.CreateAsync((Stream)fileStream, cancellationToken).ConfigureAwait(false);
        goto label_10;
    label_10:
        return stream;
    }

    private static async Task<Stream> OpenDamagedImgcv2SourceAsync(
      string path,
      CancellationToken cancellationToken)
    {
        FileStream fileStream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1048576 /*0x100000*/, FileOptions.SequentialScan);
        object obj;
        Stream stream;
        int num;
        stream = (Stream)await Imgcv2ReadStream.CreateDamagedAsync((Stream)fileStream, cancellationToken).ConfigureAwait(false);
        goto label_9;
    label_9:
        return stream;
    }

    private static async Task<Stream> OpenLegacyImgcSourceAsync(
      string path,
      CancellationToken cancellationToken)
    {
        FileStream fileStream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1048576 /*0x100000*/, FileOptions.SequentialScan);
        object obj;
        Stream stream;
        int num;
        stream = (Stream)await LegacyImgcReadStream.CreateAsync((Stream)fileStream, path, cancellationToken).ConfigureAwait(false);
        goto label_9;
    label_9:
        return stream;
    }

    private static bool IsImgcv2Path(string path)
    {
        return string.Equals(Path.GetExtension(path), ".imgcv2", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsLegacyImgcPath(string path)
    {
        return string.Equals(Path.GetExtension(path), ".imgc", StringComparison.OrdinalIgnoreCase);
    }

    private static void ValidateTargetImageSpace(CopyPlan plan, long totalBytes)
    {
        if (plan.Target.Kind != EndpointKind.ImageFile || totalBytes <= 0L)
            return;
        string pathRoot = Path.GetPathRoot(Path.GetFullPath(plan.Target.Path));
        DriveInfo driveInfo = !string.IsNullOrWhiteSpace(pathRoot) ? new DriveInfo(pathRoot) : throw new InvalidOperationException("Unable to resolve the target image volume.");
        if (!driveInfo.IsReady)
            throw new IOException($"Target volume '{driveInfo.Name}' is not ready.");
        if (driveInfo.AvailableFreeSpace < totalBytes)
            throw new IOException($"Target volume '{driveInfo.Name}' does not have enough free space for the output image. Required: {CliFileEndpointStreamFactory.FormatSize(totalBytes)}, available: {CliFileEndpointStreamFactory.FormatSize(driveInfo.AvailableFreeSpace)}.");
    }

    private static string FormatSize(long bytes)
    {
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

    private sealed class CliCopyExecutionSession : ICopyExecutionSession, IAsyncDisposable
    {
        private readonly CopyPlan plan;
        private readonly long totalBytes;
        private readonly IProgress<CopyLogEntry>? logProgress;
        private readonly Action<CopyCompletionInfo> onCompleted;
        private readonly List<CopyLogEntry> pendingLogEntries = new List<CopyLogEntry>();
        private readonly string? finalImagePath;
        private readonly string? stagingImagePath;
        private Stream? targetStream;
        private bool completed;
        private Func<CopyTimingSnapshot>? timingSnapshotProvider;

        public CliCopyExecutionSession(
          CopyPlan plan,
          long totalBytes,
          IProgress<CopyLogEntry>? logProgress,
          Action<CopyCompletionInfo> onCompleted)
        {
            this.plan = plan;
            this.totalBytes = totalBytes;
            this.logProgress = logProgress;
            this.onCompleted = onCompleted;
            if (plan.Target.Kind != EndpointKind.ImageFile)
                return;
            this.finalImagePath = Path.GetFullPath(plan.Target.Path);
            this.stagingImagePath = CliFileEndpointStreamFactory.CliCopyExecutionSession.CreateStagingImagePath(this.finalImagePath);
        }

        public Task<Stream> OpenTargetWriteAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (this.targetStream != null)
                throw new InvalidOperationException("Target stream has already been opened for this copy session.");
            Stream stream;
            switch (this.plan.Target.Kind)
            {
                case EndpointKind.ImageFile:
                    if (this.plan.ExistingTargetMode == ExistingTargetMode.Resume && this.plan.Target.IsCompressedImage)
                    {
                        stream = (Stream)null;
                        break;
                    }
                    if (this.plan.ExistingTargetMode == ExistingTargetMode.Resume)
                    {
                        stream = CliFileEndpointStreamFactory.CliCopyExecutionSession.OpenTargetImageForResume(this.finalImagePath);
                        break;
                    }
                    if (this.stagingImagePath != null && this.plan.Target.IsCompressedImage)
                    {
                        stream = (Stream)null;
                        break;
                    }
                    if (this.stagingImagePath != null)
                    {
                        stream = CliFileEndpointStreamFactory.CliCopyExecutionSession.OpenTargetImage(this.stagingImagePath);
                        break;
                    }
                    goto default;
                case EndpointKind.ReadOnlyTarget:
                    stream = Stream.Null;
                    break;
                default:
                    throw new NotSupportedException("CLI file mode does not support physical-drive targets.");
            }
            this.targetStream = stream;
            return this.targetStream == null ? this.OpenImgcv2TargetAsync(cancellationToken) : Task.FromResult<Stream>(this.targetStream);
        }

        public void AddLogEntry(CopyLogEntry entry)
        {
            this.logProgress?.Report(entry);
            if (this.targetStream is Imgcv2WriteStream targetStream)
                targetStream.AddLogEntry(entry);
            else
                this.pendingLogEntries.Add(entry);
        }

        public void SetTimingSnapshotProvider(Func<CopyTimingSnapshot> provider)
        {
            this.timingSnapshotProvider = provider;
            if (!(this.targetStream is Imgcv2WriteStream targetStream))
                return;
            targetStream.SetTimingSnapshotProvider(provider);
        }

        public void AttachExecutionController(CopyExecutionController controller)
        {
            Imgcv2WriteStream imgcv2Writer = this.targetStream as Imgcv2WriteStream;
            if (imgcv2Writer != null)
                controller.SetJobContextUpdater((Func<JobContextChangeRequest, CancellationToken, Task>)((request, cancellationToken) => imgcv2Writer.ApplyJobContextChangeAsync(request, cancellationToken)));
            else
                controller.SetJobContextUpdater((Func<JobContextChangeRequest, CancellationToken, Task>)null);
        }

        public async Task CompleteAsync(
          CopyCompletionInfo completion,
          CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (this.completed)
                return;
            if (this.targetStream is Imgcv2WriteStream targetStream)
                await targetStream.FinalizeAsync(completion, cancellationToken).ConfigureAwait(false);
            if (this.targetStream != null)
            {
                await this.targetStream.DisposeAsync().ConfigureAwait(false);
                this.targetStream = (Stream)null;
            }
            if (this.plan.Target.Kind == EndpointKind.ImageFile && this.stagingImagePath != null && this.finalImagePath != null)
            {
                bool flag1 = this.plan.ExistingTargetMode != ExistingTargetMode.Resume;
                if (flag1)
                {
                    bool flag2;
                    switch (completion.Status)
                    {
                        case CopyCompletionStatus.Completed:
                        case CopyCompletionStatus.Stopped:
                            flag2 = true;
                            break;
                        default:
                            flag2 = false;
                            break;
                    }
                    flag1 = flag2;
                }
                if (flag1)
                    File.Move(this.stagingImagePath, this.finalImagePath, true);
            }
            bool flag;
            switch (completion.Status)
            {
                case CopyCompletionStatus.Completed:
                case CopyCompletionStatus.Stopped:
                    flag = true;
                    break;
                default:
                    flag = false;
                    break;
            }
            this.completed = flag;
            this.onCompleted(completion);
        }

        public async ValueTask DisposeAsync()
        {
            if (this.targetStream != null)
            {
                await this.targetStream.DisposeAsync().ConfigureAwait(false);
                this.targetStream = (Stream)null;
            }
            if (this.completed || this.stagingImagePath == null || !File.Exists(this.stagingImagePath) || this.plan.ExistingTargetMode == ExistingTargetMode.Resume)
                return;
            File.Delete(this.stagingImagePath);
        }

        private async Task<Stream> OpenImgcv2TargetAsync(CancellationToken cancellationToken)
        {
            if (this.plan.ExistingTargetMode == ExistingTargetMode.Resume)
            {
                Stream resumeFileStream = this.finalImagePath != null ? CliFileEndpointStreamFactory.CliCopyExecutionSession.OpenTargetImageForResume(this.finalImagePath) : throw new InvalidOperationException("imgcv2 final target path is not available.");
                this.targetStream = (Stream)await Imgcv2WriteStream.ResumeAsync(resumeFileStream, this.plan, this.totalBytes + this.plan.SourceOffsetBytes, cancellationToken).ConfigureAwait(false);
                this.ReplayPendingStateToImgcv2Writer((Imgcv2WriteStream)this.targetStream);
            }
            Stream fileStream = this.stagingImagePath != null ? CliFileEndpointStreamFactory.CliCopyExecutionSession.OpenTargetImage(this.stagingImagePath) : throw new InvalidOperationException("imgcv2 staging path is not available.");
            this.targetStream = (Stream)await Imgcv2WriteStream.CreateAsync(fileStream, this.plan, this.totalBytes, cancellationToken).ConfigureAwait(false);
            this.ReplayPendingStateToImgcv2Writer((Imgcv2WriteStream)this.targetStream);
            return this.targetStream;
        }

        private void ReplayPendingStateToImgcv2Writer(Imgcv2WriteStream writer)
        {
            if (this.timingSnapshotProvider != null)
                writer.SetTimingSnapshotProvider(this.timingSnapshotProvider);
            foreach (CopyLogEntry pendingLogEntry in this.pendingLogEntries)
                writer.AddLogEntry(pendingLogEntry);
            this.pendingLogEntries.Clear();
        }

        private static string CreateStagingImagePath(string finalPath)
        {
            string path1 = Path.GetDirectoryName(finalPath);
            string fileName = Path.GetFileName(finalPath);
            if (path1 == null)
                path1 = string.Empty;
            return Path.Combine(path1, $".{fileName}.rawcopy-{Guid.NewGuid():N}.partial");
        }

        private static Stream OpenTargetImage(string path)
        {
            string directoryName = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(directoryName))
                Directory.CreateDirectory(directoryName);
            return (Stream)new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1048576 /*0x100000*/, FileOptions.SequentialScan);
        }

        private static Stream OpenTargetImageForResume(string path)
        {
            return (Stream)new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None, 1048576 /*0x100000*/, FileOptions.SequentialScan);
        }
    }

    private sealed class FaultInjectingReadStream : Stream
    {
        private readonly Stream inner;
        private readonly HashSet<long> largeReadFailureOffsets;
        private readonly HashSet<long> fourKFailureOffsets;

        public FaultInjectingReadStream(
          Stream inner,
          IReadOnlyList<long> largeReadFailureOffsets,
          IReadOnlyList<long> fourKFailureOffsets)
        {
            this.inner = inner;
            this.largeReadFailureOffsets = largeReadFailureOffsets.ToHashSet<long>();
            this.fourKFailureOffsets = fourKFailureOffsets.ToHashSet<long>();
        }

        public override bool CanRead => this.inner.CanRead;

        public override bool CanSeek => this.inner.CanSeek;

        public override bool CanWrite => false;

        public override long Length => this.inner.Length;

        public override long Position
        {
            get => this.inner.Position;
            set => this.inner.Position = value;
        }

        public override void Flush() => this.inner.Flush();

        public override Task FlushAsync(CancellationToken cancellationToken)
        {
            return this.inner.FlushAsync(cancellationToken);
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            throw new NotSupportedException();
        }

        public override long Seek(long offset, SeekOrigin origin) => this.inner.Seek(offset, origin);

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count)
        {
            throw new NotSupportedException();
        }

        public override async ValueTask<int> ReadAsync(
          Memory<byte> buffer,
          CancellationToken cancellationToken = default(CancellationToken))
        {
            long position = this.inner.Position;
            if (buffer.Length > 4096 /*0x1000*/)
            {
                long end = position + (long)buffer.Length;
                if (this.largeReadFailureOffsets.Any<long>((Func<long, bool>)(offset => offset >= position && offset < end)) || this.fourKFailureOffsets.Any<long>((Func<long, bool>)(offset => offset >= position && offset < end)))
                    throw new IOException("Simulated large-block read failure.");
            }
            else if (this.fourKFailureOffsets.Contains(position))
                throw new IOException("Simulated 4K read failure.");
            return await this.inner.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
        }

        public override async ValueTask DisposeAsync()
        {
            await this.inner.DisposeAsync().ConfigureAwait(false);
            await base.DisposeAsync().ConfigureAwait(false);
        }
    }
}
