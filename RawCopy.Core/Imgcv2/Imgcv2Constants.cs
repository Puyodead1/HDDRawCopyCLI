using System;
using System.Text;

namespace RawCopy.Core.Imgcv2
{
    public static class Imgcv2Constants
    {
        // "IMGCV2\0\0"
        public static ReadOnlyMemory<byte> HeaderMagic { get; } =
            new byte[] { 0x49, 0x4D, 0x47, 0x43, 0x56, 0x32, 0x00, 0x00 };

        // "BLK2"
        public static ReadOnlyMemory<byte> BlockRecordMagic { get; } =
            new byte[] { 0x42, 0x4C, 0x4B, 0x32 };

        // "REC2"
        public static ReadOnlyMemory<byte> CommonRecordMagic { get; } =
            new byte[] { 0x52, 0x45, 0x43, 0x32 };

        // "IMGCV2FT"
        public static ReadOnlyMemory<byte> FooterMagic { get; } =
            new byte[] { 0x49, 0x4D, 0x47, 0x43, 0x56, 0x32, 0x46, 0x54 };

        // "IMGCV2E!"
        public static ReadOnlyMemory<byte> FooterEndMagic { get; } =
            new byte[] { 0x49, 0x4D, 0x47, 0x43, 0x56, 0x32, 0x45, 0x21 };

        // "IMG2DONE"
        public static ReadOnlyMemory<byte> CompletionFooterMagic { get; } =
            new byte[] { 0x49, 0x4D, 0x47, 0x32, 0x44, 0x4F, 0x4E, 0x45 };

        // "IMG2END!"
        public static ReadOnlyMemory<byte> CompletionFooterEndMagic { get; } =
            new byte[] { 0x49, 0x4D, 0x47, 0x32, 0x45, 0x4E, 0x44, 0x21 };

        public const ushort PublicFormatMajorVersion = 2;
        public const ushort LegacyDraftFormatMajorVersion = 4;
        public const ushort BasicFormatMinorVersion = 0;
        public const ushort CurrentFormatMinorVersion = 2;
        public const string BasicProfileName = "2.0 Basic";
        public const string CurrentProfileName = "2.2";
        public const ushort FormatMajorVersion = 2;
        public const ushort FormatMinorVersion = 0;
        public const ushort ResumableFormatMajorVersion = 2;
        public const ushort ResumableFormatMinorVersion = 2;
        public const int FixedHeaderSize = 128;
        public const int ResumableFixedHeaderSize = 208;
        public const int MetadataContainerHeaderSize = 32;
        public const int MetadataDirectoryEntrySize = 32;
        public const int BlockRecordHeaderSize = 32;
        public const int CommonRecordHeaderSize = 32;
        public const int ResumableBlockRecordPayloadHeaderSize = 32;
        public const int CheckpointRecordPayloadSize = 96;
        public const int SessionEventRecordPayloadSize = 72;
        public const int JobContextRecordPrefixSize = 80;
        public const int FooterTrailerSize = 112;
        public const int CompletionFooterTrailerSize = 136;
        public const int DefaultBlockSize = 16777216;
        public const int DefaultProgressCheckpointIntervalBlocks = 8;
        public const ushort DefaultZeroPrecheckBytes = 128;
        public const ushort DefaultSampleSizeBytes = 128;
        public const ushort DefaultSampleCompressedThresholdBytes = 100;
        public const ushort DefaultCompressionFallbackThresholdPercent = 5;
        public static readonly Encoding TextEncoding = new UTF8Encoding(false);
    }
}