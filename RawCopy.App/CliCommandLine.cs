using RawCopy.Core;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;

namespace RawCopy.App;

internal sealed class CliCommandLine
{
    public static string HelpText
    {
        get
        {
            return AppIdentity.CommandLineHelpTitle + "\r\n\r\nGeneral\r\n  /?\r\n  --help\r\n            Show this help and exit.\r\n  --reset-eula\r\n            Clear the saved EULA acceptance so the license agreement is shown again on the next launch.\r\n  --no-elevation\r\n            Run without requesting administrator privileges.\r\n  --accept-eula\r\n            Accept the EULA for this machine and continue.\r\n  --non-interactive\r\n            Never show UI prompts. Fail with an exit code instead.\r\n\r\nFile-only execution\r\n  --run --source <path> [--target <path>] [--target-mode img|imgcv2|readonly]\r\n            Run a file-backed imaging job without opening the GUI. Source files may be .img, .imgcv2, or legacy .imgc.\r\n  --resume\r\n            Resume an existing raw .img or .imgcv2 target.\r\n  --overwrite\r\n            Start a new acquisition and replace the existing target.\r\n  --source-offset <bytes>\r\n  --target-offset <bytes>\r\n            Use explicit byte offsets.\r\n  --hash <md5,sha1,sha256,sha512>\r\n            Enable one or more hashes.\r\n  --job-tag <text>\r\n  --notes-file <path>\r\n  --notes-text <text>\r\n            Initial Job Tag / Notes for .imgcv2 targets only.\r\n  --save-log <path>\r\n            Save the session log to a text file.\r\n  --stop-after-bytes <bytes>\r\n            Stop cleanly for resume later after the specified committed byte count.\r\n  --simulate-physical-source\r\n            Treat the source file as a physical-drive-like source to exercise recovery logic.\r\n  --allow-damaged-imgcv2\r\n            Allow salvage reads from a structurally inconsistent .imgcv2 source. Missing logical tail bytes will be zero-filled.\r\n  --inject-read-failures <offsets>\r\n  --inject-4k-failures <offsets>\r\n            Comma-separated byte offsets for simulated read failures.\r\n\r\nUtilities\r\n  --make-test-image <path> --size <bytes> [--layout mixed|zero|ff|random|patterned|sectortext] [--seed <int>]\r\n            Create a deterministic dummy image file.\r\n  --make-imgc-research-set <dir> [--seed <int>]\r\n            Create a deterministic set of raw .img files tailored for manual conversion to legacy .imgc in v1.\r\n  --verify-imgc-research-set <dir>\r\n            Decode sibling legacy .imgc files in the specified folder and compare them against the raw .img files.\r\n  --inspect <path> [--dump-metadata <path>] [--dump-log <path>] [--dump-job-history <path>] [--dump-latest-job <path>]\r\n            Inspect an .imgcv2 file and optionally export its metadata/log/history.\r\n  --annotate <path> [--job-tag <text>] [--notes-file <path> | --notes-text <text>]\r\n            Apply a Job Tag / Notes change to an existing .imgcv2 file.\r\n  --capture-ui [<dir>]\r\n            Capture PNG screenshots of the main form and key dialogs for layout review.";
        }
    }

    public CliCommandKind Command { get; init; }

    public bool ShowHelp { get; init; }

    public bool ResetEula { get; init; }

    public bool NoElevation { get; init; }

    public bool TestMenu { get; init; }

    public bool AcceptEula { get; init; }

    public bool NonInteractive { get; init; }

    public string? SourcePath { get; init; }

    public string? TargetPath { get; init; }

    public CliTargetMode TargetMode { get; init; }

    public bool Resume { get; init; }

    public bool Overwrite { get; init; }

    public long? SourceOffsetBytes { get; init; }

    public long? TargetOffsetBytes { get; init; }

    public string? HashAlgorithmsText { get; init; }

    public string? JobTag { get; init; }

    public string? NotesFilePath { get; init; }

    public string? NotesText { get; init; }

    public string? SaveLogPath { get; init; }

    public long? StopAfterBytes { get; init; }

    public bool SimulatePhysicalSource { get; init; }

    public bool AllowDamagedImgcv2 { get; init; }

    public IReadOnlyList<long> InjectReadFailureOffsets { get; init; } = (IReadOnlyList<long>)Array.Empty<long>();

    public IReadOnlyList<long> Inject4kFailureOffsets { get; init; } = (IReadOnlyList<long>)Array.Empty<long>();

    public string? TestImagePath { get; init; }

    public long? TestImageSizeBytes { get; init; }

    public CliTestImageLayout TestImageLayout { get; init; }

    public int TestImageSeed { get; init; } = 12345;

    public string? ImgcResearchSetDirectory { get; init; }

    public string? VerifyImgcResearchSetDirectory { get; init; }

    public string? InspectPath { get; init; }

    public string? DumpMetadataPath { get; init; }

    public string? DumpLogPath { get; init; }

    public string? DumpJobHistoryPath { get; init; }

    public string? DumpLatestJobPath { get; init; }

    public string? AnnotatePath { get; init; }

    public string? CaptureUiDirectory { get; init; }

    public bool IsCliCommand => this.Command != 0;

    public static bool TryParse(string[] args, out CliCommandLine options, out string? error)
    {
        CliCommandLine.Builder builder = new CliCommandLine.Builder();
        error = (string)null;
        for (int index = 0; index < args.Length; ++index)
        {
            string str1 = args[index];
            string lowerInvariant = str1.ToLowerInvariant();
            if (lowerInvariant != null)
            {
                switch (lowerInvariant.Length)
                {
                    case 2:
                        if (lowerInvariant == "/?")
                            break;
                        goto label_160;
                    case 5:
                        if (lowerInvariant == "--run")
                        {
                            if (!builder.TrySetCommand(CliCommandKind.Run, out error))
                            {
                                options = new CliCommandLine();
                                return false;
                            }
                            continue;
                        }
                        goto label_160;
                    case 6:
                        switch (lowerInvariant[4])
                        {
                            case 'e':
                                if (lowerInvariant == "--seed")
                                {
                                    string s;
                                    int result;
                                    if (!CliCommandLine.TryTakeValue(args, ref index, out s, out error) || !int.TryParse(s, NumberStyles.Integer, (IFormatProvider)CultureInfo.InvariantCulture, out result))
                                    {
                                        if (error == null)
                                            error = $"Invalid seed value '{s}'.";
                                        options = new CliCommandLine();
                                        return false;
                                    }
                                    builder.TestImageSeed = result;
                                    continue;
                                }
                                goto label_160;
                            case 'l':
                                if (lowerInvariant == "--help")
                                    break;
                                goto label_160;
                            case 's':
                                if (lowerInvariant == "--hash")
                                {
                                    string str2;
                                    if (!CliCommandLine.TryTakeValue(args, ref index, out str2, out error))
                                    {
                                        options = new CliCommandLine();
                                        return false;
                                    }
                                    builder.HashAlgorithmsText = str2;
                                    continue;
                                }
                                goto label_160;
                            case 'z':
                                if (lowerInvariant == "--size")
                                {
                                    long num;
                                    if (!CliCommandLine.TryTakeByteValue(args, ref index, out num, out error))
                                    {
                                        options = new CliCommandLine();
                                        return false;
                                    }
                                    builder.TestImageSizeBytes = new long?(num);
                                    continue;
                                }
                                goto label_160;
                            default:
                                goto label_160;
                        }
                        break;
                    case 8:
                        switch (lowerInvariant[2])
                        {
                            case 'l':
                                if (lowerInvariant == "--layout")
                                {
                                    string text;
                                    if (!CliCommandLine.TryTakeValue(args, ref index, out text, out error))
                                    {
                                        options = new CliCommandLine();
                                        return false;
                                    }
                                    CliTestImageLayout layout;
                                    if (!CliCommandLine.TryParseLayout(text, out layout))
                                    {
                                        error = $"Unsupported test image layout '{text}'.";
                                        options = new CliCommandLine();
                                        return false;
                                    }
                                    builder.TestImageLayout = layout;
                                    continue;
                                }
                                goto label_160;
                            case 'r':
                                if (lowerInvariant == "--resume")
                                {
                                    builder.Resume = true;
                                    continue;
                                }
                                goto label_160;
                            case 's':
                                if (lowerInvariant == "--source")
                                {
                                    string str3;
                                    if (!CliCommandLine.TryTakeValue(args, ref index, out str3, out error))
                                    {
                                        options = new CliCommandLine();
                                        return false;
                                    }
                                    builder.SourcePath = str3;
                                    continue;
                                }
                                goto label_160;
                            case 't':
                                if (lowerInvariant == "--target")
                                {
                                    string str4;
                                    if (!CliCommandLine.TryTakeValue(args, ref index, out str4, out error))
                                    {
                                        options = new CliCommandLine();
                                        return false;
                                    }
                                    builder.TargetPath = str4;
                                    continue;
                                }
                                goto label_160;
                            default:
                                goto label_160;
                        }
                    case 9:
                        switch (lowerInvariant[2])
                        {
                            case 'i':
                                if (lowerInvariant == "--inspect")
                                {
                                    if (!builder.TrySetCommand(CliCommandKind.Inspect, out error))
                                    {
                                        options = new CliCommandLine();
                                        return false;
                                    }
                                    string str5;
                                    if (!CliCommandLine.TryTakeValue(args, ref index, out str5, out error))
                                    {
                                        options = new CliCommandLine();
                                        return false;
                                    }
                                    builder.InspectPath = str5;
                                    continue;
                                }
                                goto label_160;
                            case 'j':
                                if (lowerInvariant == "--job-tag")
                                {
                                    string str6;
                                    if (!CliCommandLine.TryTakeValue(args, ref index, out str6, out error))
                                    {
                                        options = new CliCommandLine();
                                        return false;
                                    }
                                    builder.JobTag = str6;
                                    continue;
                                }
                                goto label_160;
                            default:
                                goto label_160;
                        }
                    case 10:
                        switch (lowerInvariant[2])
                        {
                            case 'a':
                                if (lowerInvariant == "--annotate")
                                {
                                    if (!builder.TrySetCommand(CliCommandKind.Annotate, out error))
                                    {
                                        options = new CliCommandLine();
                                        return false;
                                    }
                                    string str7;
                                    if (!CliCommandLine.TryTakeValue(args, ref index, out str7, out error))
                                    {
                                        options = new CliCommandLine();
                                        return false;
                                    }
                                    builder.AnnotatePath = str7;
                                    continue;
                                }
                                goto label_160;
                            case 'd':
                                if (lowerInvariant == "--dump-log")
                                {
                                    string str8;
                                    if (!CliCommandLine.TryTakeValue(args, ref index, out str8, out error))
                                    {
                                        options = new CliCommandLine();
                                        return false;
                                    }
                                    builder.DumpLogPath = str8;
                                    continue;
                                }
                                goto label_160;
                            case 's':
                                if (lowerInvariant == "--save-log")
                                {
                                    string str9;
                                    if (!CliCommandLine.TryTakeValue(args, ref index, out str9, out error))
                                    {
                                        options = new CliCommandLine();
                                        return false;
                                    }
                                    builder.SaveLogPath = str9;
                                    continue;
                                }
                                goto label_160;
                            default:
                                goto label_160;
                        }
                    case 11:
                        switch (lowerInvariant[2])
                        {
                            case 'o':
                                if (lowerInvariant == "--overwrite")
                                {
                                    builder.Overwrite = true;
                                    continue;
                                }
                                goto label_160;
                            default:
                                goto label_160;
                        }
                    case 12:
                        switch (lowerInvariant[9])
                        {
                            case '-':
                                if (lowerInvariant == "--capture-ui")
                                {
                                    if (!builder.TrySetCommand(CliCommandKind.CaptureUi, out error))
                                    {
                                        options = new CliCommandLine();
                                        return false;
                                    }
                                    string str10;
                                    if (CliCommandLine.TryTakeOptionalValue(args, ref index, out str10))
                                    {
                                        builder.CaptureUiDirectory = str10;
                                        continue;
                                    }
                                    continue;
                                }
                                goto label_160;
                            case 'e':
                                if (lowerInvariant == "--notes-text")
                                {
                                    string str11;
                                    if (!CliCommandLine.TryTakeValue(args, ref index, out str11, out error))
                                    {
                                        options = new CliCommandLine();
                                        return false;
                                    }
                                    builder.NotesText = str11;
                                    continue;
                                }
                                goto label_160;
                            case 'i':
                                if (lowerInvariant == "--notes-file")
                                {
                                    string str12;
                                    if (!CliCommandLine.TryTakeValue(args, ref index, out str12, out error))
                                    {
                                        options = new CliCommandLine();
                                        return false;
                                    }
                                    builder.NotesFilePath = str12;
                                    continue;
                                }
                                goto label_160;
                            case 'u':
                                if (lowerInvariant == "--reset-eula")
                                {
                                    builder.ResetEula = true;
                                    continue;
                                }
                                goto label_160;
                            default:
                                goto label_160;
                        }
                    case 13:
                        switch (lowerInvariant[2])
                        {
                            case 'a':
                                if (lowerInvariant == "--accept-eula")
                                {
                                    builder.AcceptEula = true;
                                    continue;
                                }
                                goto label_160;
                            case 't':
                                if (lowerInvariant == "--target-mode")
                                {
                                    string text;
                                    if (!CliCommandLine.TryTakeValue(args, ref index, out text, out error))
                                    {
                                        options = new CliCommandLine();
                                        return false;
                                    }
                                    CliTargetMode mode;
                                    if (!CliCommandLine.TryParseTargetMode(text, out mode))
                                    {
                                        error = $"Unsupported target mode '{text}'.";
                                        options = new CliCommandLine();
                                        return false;
                                    }
                                    builder.TargetMode = mode;
                                    continue;
                                }
                                goto label_160;
                            default:
                                goto label_160;
                        }
                    case 14:
                        if (lowerInvariant == "--no-elevation")
                        {
                            builder.NoElevation = true;
                            continue;
                        }
                        goto label_160;
                    case 15:
                        switch (lowerInvariant[2])
                        {
                            case 'd':
                                if (lowerInvariant == "--dump-metadata")
                                {
                                    string str13;
                                    if (!CliCommandLine.TryTakeValue(args, ref index, out str13, out error))
                                    {
                                        options = new CliCommandLine();
                                        return false;
                                    }
                                    builder.DumpMetadataPath = str13;
                                    continue;
                                }
                                goto label_160;
                            case 's':
                                if (lowerInvariant == "--source-offset")
                                {
                                    long num;
                                    if (!CliCommandLine.TryTakeByteValue(args, ref index, out num, out error))
                                    {
                                        options = new CliCommandLine();
                                        return false;
                                    }
                                    builder.SourceOffsetBytes = new long?(num);
                                    continue;
                                }
                                goto label_160;
                            case 't':
                                if (lowerInvariant == "--target-offset")
                                {
                                    long num;
                                    if (!CliCommandLine.TryTakeByteValue(args, ref index, out num, out error))
                                    {
                                        options = new CliCommandLine();
                                        return false;
                                    }
                                    builder.TargetOffsetBytes = new long?(num);
                                    continue;
                                }
                                goto label_160;
                            default:
                                goto label_160;
                        }
                    case 17:
                        switch (lowerInvariant[2])
                        {
                            case 'd':
                                if (lowerInvariant == "--dump-latest-job")
                                {
                                    string str14;
                                    if (!CliCommandLine.TryTakeValue(args, ref index, out str14, out error))
                                    {
                                        options = new CliCommandLine();
                                        return false;
                                    }
                                    builder.DumpLatestJobPath = str14;
                                    continue;
                                }
                                goto label_160;
                            case 'm':
                                if (lowerInvariant == "--make-test-image")
                                {
                                    if (!builder.TrySetCommand(CliCommandKind.MakeTestImage, out error))
                                    {
                                        options = new CliCommandLine();
                                        return false;
                                    }
                                    string str15;
                                    if (!CliCommandLine.TryTakeValue(args, ref index, out str15, out error))
                                    {
                                        options = new CliCommandLine();
                                        return false;
                                    }
                                    builder.TestImagePath = str15;
                                    continue;
                                }
                                goto label_160;
                            case 'n':
                                if (lowerInvariant == "--non-interactive")
                                {
                                    builder.NonInteractive = true;
                                    continue;
                                }
                                goto label_160;
                            default:
                                goto label_160;
                        }
                    case 18:
                        switch (lowerInvariant[2])
                        {
                            case 'd':
                                if (lowerInvariant == "--dump-job-history")
                                {
                                    string str16;
                                    if (!CliCommandLine.TryTakeValue(args, ref index, out str16, out error))
                                    {
                                        options = new CliCommandLine();
                                        return false;
                                    }
                                    builder.DumpJobHistoryPath = str16;
                                    continue;
                                }
                                goto label_160;
                            case 's':
                                if (lowerInvariant == "--stop-after-bytes")
                                {
                                    long num;
                                    if (!CliCommandLine.TryTakeByteValue(args, ref index, out num, out error))
                                    {
                                        options = new CliCommandLine();
                                        return false;
                                    }
                                    builder.StopAfterBytes = new long?(num);
                                    continue;
                                }
                                goto label_160;
                            default:
                                goto label_160;
                        }
                    case 20:
                        if (lowerInvariant == "--inject-4k-failures")
                        {
                            string text;
                            IReadOnlyList<long> values;
                            if (!CliCommandLine.TryTakeValue(args, ref index, out text, out error) || !CliCommandLine.TryParseOffsetList(text, out values, out error))
                            {
                                options = new CliCommandLine();
                                return false;
                            }
                            builder.Inject4kFailureOffsets = values;
                            continue;
                        }
                        goto label_160;
                    case 22:
                        switch (lowerInvariant[2])
                        {
                            case 'a':
                                if (lowerInvariant == "--allow-damaged-imgcv2")
                                {
                                    builder.AllowDamagedImgcv2 = true;
                                    continue;
                                }
                                goto label_160;
                            case 'i':
                                if (lowerInvariant == "--inject-read-failures")
                                {
                                    string text;
                                    IReadOnlyList<long> values;
                                    if (!CliCommandLine.TryTakeValue(args, ref index, out text, out error) || !CliCommandLine.TryParseOffsetList(text, out values, out error))
                                    {
                                        options = new CliCommandLine();
                                        return false;
                                    }
                                    builder.InjectReadFailureOffsets = values;
                                    continue;
                                }
                                goto label_160;
                            default:
                                goto label_160;
                        }
                    case 24:
                        if (lowerInvariant == "--make-imgc-research-set")
                        {
                            if (!builder.TrySetCommand(CliCommandKind.MakeImgcResearchSet, out error))
                            {
                                options = new CliCommandLine();
                                return false;
                            }
                            string str17;
                            if (!CliCommandLine.TryTakeValue(args, ref index, out str17, out error))
                            {
                                options = new CliCommandLine();
                                return false;
                            }
                            builder.ImgcResearchSetDirectory = str17;
                            continue;
                        }
                        goto label_160;
                    case 26:
                        switch (lowerInvariant[2])
                        {
                            case 's':
                                if (lowerInvariant == "--simulate-physical-source")
                                {
                                    builder.SimulatePhysicalSource = true;
                                    continue;
                                }
                                goto label_160;
                            case 'v':
                                if (lowerInvariant == "--verify-imgc-research-set")
                                {
                                    if (!builder.TrySetCommand(CliCommandKind.VerifyImgcResearchSet, out error))
                                    {
                                        options = new CliCommandLine();
                                        return false;
                                    }
                                    string str18;
                                    if (!CliCommandLine.TryTakeValue(args, ref index, out str18, out error))
                                    {
                                        options = new CliCommandLine();
                                        return false;
                                    }
                                    builder.VerifyImgcResearchSetDirectory = str18;
                                    continue;
                                }
                                goto label_160;
                            default:
                                goto label_160;
                        }
                    default:
                        goto label_160;
                }
                builder.ShowHelp = true;
                continue;
            }
        label_160:
            error = $"Unknown argument '{str1}'.";
            options = new CliCommandLine();
            return false;
        }
        if (!builder.Validate(out error))
        {
            options = new CliCommandLine();
            return false;
        }
        options = builder.Build();
        return true;
    }

    private static bool TryTakeValue(
      string[] args,
      ref int index,
      out string value,
      out string? error)
    {
        if (index + 1 >= args.Length)
        {
            value = string.Empty;
            error = $"Missing value for '{args[index]}'.";
            return false;
        }
        ++index;
        value = args[index];
        error = (string)null;
        return true;
    }

    private static bool TryTakeOptionalValue(string[] args, ref int index, out string? value)
    {
        value = (string)null;
        if (index + 1 >= args.Length)
            return false;
        string str = args[index + 1];
        if (str.StartsWith('-') || str == "/?")
            return false;
        ++index;
        value = args[index];
        return true;
    }

    private static bool TryTakeByteValue(
      string[] args,
      ref int index,
      out long value,
      out string? error)
    {
        value = 0L;
        string text;
        if (!CliCommandLine.TryTakeValue(args, ref index, out text, out error))
            return false;
        if (CliCommandLine.TryParseByteSize(text, out value))
            return true;
        error = $"Invalid byte value '{text}'.";
        return false;
    }

    private static bool TryParseTargetMode(string text, out CliTargetMode mode)
    {
        switch (text.Trim().ToLowerInvariant())
        {
            case "img":
            case "raw":
                mode = CliTargetMode.Img;
                return true;
            case "imgcv2":
                mode = CliTargetMode.Imgcv2;
                return true;
            case "readonly":
            case "read-only":
            case "read_only":
                mode = CliTargetMode.ReadOnly;
                return true;
            default:
                mode = CliTargetMode.Unspecified;
                return false;
        }
    }

    private static bool TryParseLayout(string text, out CliTestImageLayout layout)
    {
        string lowerInvariant = text.Trim().ToLowerInvariant();
        if (lowerInvariant != null)
        {
            switch (lowerInvariant.Length)
            {
                case 2:
                    if (lowerInvariant == "ff")
                    {
                        layout = CliTestImageLayout.Ff;
                        return true;
                    }
                    goto label_18;
                case 4:
                    if (lowerInvariant == "zero")
                    {
                        layout = CliTestImageLayout.Zero;
                        return true;
                    }
                    goto label_18;
                case 5:
                    if (lowerInvariant == "mixed")
                    {
                        layout = CliTestImageLayout.Mixed;
                        return true;
                    }
                    goto label_18;
                case 6:
                    switch (lowerInvariant[0])
                    {
                        case 'r':
                            if (lowerInvariant == "random")
                            {
                                layout = CliTestImageLayout.Random;
                                return true;
                            }
                            goto label_18;
                        case 's':
                            if (lowerInvariant == "sector")
                                goto label_17;
                            goto label_18;
                        default:
                            goto label_18;
                    }
                case 7:
                    if (lowerInvariant == "pattern")
                        break;
                    goto label_18;
                case 9:
                    if (lowerInvariant == "patterned")
                        break;
                    goto label_18;
                case 10:
                    if (lowerInvariant == "sectortext")
                        goto label_17;
                    goto label_18;
                case 11:
                    if (lowerInvariant == "sector-text")
                        goto label_17;
                    goto label_18;
                default:
                    goto label_18;
            }
            layout = CliTestImageLayout.Patterned;
            return true;
        label_17:
            layout = CliTestImageLayout.SectorText;
            return true;
        }
    label_18:
        layout = CliTestImageLayout.Mixed;
        return false;
    }

    public static bool TryParseByteSize(string text, out long value)
    {
        value = 0L;
        if (string.IsNullOrWhiteSpace(text))
            return false;
        string s = text.Trim().Replace(",", string.Empty, StringComparison.Ordinal).Replace("_", string.Empty, StringComparison.Ordinal);
        long num1 = 1;
        string str1 = s;
        if (char.IsLetter(str1[str1.Length - 1]))
        {
            string str2 = s;
            char upperInvariant = char.ToUpperInvariant(str2[str2.Length - 1]);
            string str3 = s;
            s = str3.Substring(0, str3.Length - 1);
            long num2;
            switch (upperInvariant)
            {
                case 'G':
                    num2 = 1073741824L /*0x40000000*/;
                    break;
                case 'K':
                    num2 = 1024L /*0x0400*/;
                    break;
                case 'M':
                    num2 = 1048576L /*0x100000*/;
                    break;
                case 'T':
                    num2 = 1099511627776L /*0x010000000000*/;
                    break;
                default:
                    num2 = -1L;
                    break;
            }
            num1 = num2;
            if (num1 < 0L)
                return false;
        }
        long result;
        if (long.TryParse(s, NumberStyles.Integer, (IFormatProvider)CultureInfo.InvariantCulture, out result))
        {
            if (result >= 0L)
            {
                try
                {
                    value = checked(result * num1);
                    return true;
                }
                catch (OverflowException ex)
                {
                    return false;
                }
            }
        }
        return false;
    }

    private static bool TryParseOffsetList(
      string text,
      out IReadOnlyList<long> values,
      out string? error)
    {
        values = (IReadOnlyList<long>)Array.Empty<long>();
        error = (string)null;
        if (string.IsNullOrWhiteSpace(text))
            return true;
        List<long> longList = new List<long>();
        foreach (string text1 in text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            long num;
            if (!CliCommandLine.TryParseByteSize(text1, out num))
            {
                error = $"Invalid offset value '{text1}'.";
                return false;
            }
            longList.Add(num);
        }
        values = (IReadOnlyList<long>)longList;
        return true;
    }

    private static string? NormalizePathValue(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !OperatingSystem.IsWindows())
            return path;
        string str1 = path.Replace('/', '\\');
        if (str1.Length < 7 || !str1.StartsWith("\\mnt\\", StringComparison.OrdinalIgnoreCase) || !char.IsLetter(str1[5]) || str1[6] != '\\')
            return path;
        return char.ToUpperInvariant(str1[5]) + ":" + str1.Substring(6);
    }

    private sealed class Builder
    {
        public CliCommandKind Command { get; set; }

        public bool ShowHelp { get; set; }

        public bool ResetEula { get; set; }

        public bool NoElevation { get; set; }

        public bool TestMenu { get; set; }

        public bool AcceptEula { get; set; }

        public bool NonInteractive { get; set; }

        public string? SourcePath { get; set; }

        public string? TargetPath { get; set; }

        public CliTargetMode TargetMode { get; set; }

        public bool Resume { get; set; }

        public bool Overwrite { get; set; }

        public long? SourceOffsetBytes { get; set; }

        public long? TargetOffsetBytes { get; set; }

        public string? HashAlgorithmsText { get; set; }

        public string? JobTag { get; set; }

        public string? NotesFilePath { get; set; }

        public string? NotesText { get; set; }

        public string? SaveLogPath { get; set; }

        public long? StopAfterBytes { get; set; }

        public bool SimulatePhysicalSource { get; set; }

        public bool AllowDamagedImgcv2 { get; set; }

        public IReadOnlyList<long> InjectReadFailureOffsets { get; set; } = (IReadOnlyList<long>)Array.Empty<long>();

        public IReadOnlyList<long> Inject4kFailureOffsets { get; set; } = (IReadOnlyList<long>)Array.Empty<long>();

        public string? TestImagePath { get; set; }

        public long? TestImageSizeBytes { get; set; }

        public CliTestImageLayout TestImageLayout { get; set; }

        public int TestImageSeed { get; set; } = 12345;

        public string? ImgcResearchSetDirectory { get; set; }

        public string? VerifyImgcResearchSetDirectory { get; set; }

        public string? InspectPath { get; set; }

        public string? DumpMetadataPath { get; set; }

        public string? DumpLogPath { get; set; }

        public string? DumpJobHistoryPath { get; set; }

        public string? DumpLatestJobPath { get; set; }

        public string? AnnotatePath { get; set; }

        public string? CaptureUiDirectory { get; set; }

        public bool TrySetCommand(CliCommandKind command, out string? error)
        {
            if (this.Command != CliCommandKind.None && this.Command != command)
            {
                error = "Only one primary CLI command can be used at a time.";
                return false;
            }
            this.Command = command;
            error = (string)null;
            return true;
        }

        public bool Validate(out string? error)
        {
            error = (string)null;
            if (!string.IsNullOrWhiteSpace(this.NotesFilePath) && !string.IsNullOrWhiteSpace(this.NotesText))
            {
                error = "Use either --notes-file or --notes-text, not both.";
                return false;
            }
            if (!string.IsNullOrWhiteSpace(this.HashAlgorithmsText) && CopyHashingSession.ParseAlgorithms(this.HashAlgorithmsText) == CopyHashAlgorithm.None)
            {
                error = "At least one valid hash algorithm must be specified when using --hash.";
                return false;
            }
            if (this.Resume && this.Overwrite)
            {
                error = "Use either --resume or --overwrite, not both.";
                return false;
            }
            if ((this.InjectReadFailureOffsets.Count > 0 || this.Inject4kFailureOffsets.Count > 0) && string.IsNullOrWhiteSpace(this.SourcePath))
            {
                error = "Fault injection requires --source.";
                return false;
            }
            if (this.InjectReadFailureOffsets.Count > 0 || this.Inject4kFailureOffsets.Count > 0)
                this.SimulatePhysicalSource = true;
            switch (this.Command)
            {
                case CliCommandKind.None:
                    return true;
                case CliCommandKind.Run:
                    if (string.IsNullOrWhiteSpace(this.SourcePath))
                    {
                        error = "--run requires --source <path>.";
                        return false;
                    }
                    CliTargetMode cliTargetMode = this.TargetMode;
                    if (cliTargetMode == CliTargetMode.Unspecified)
                        cliTargetMode = !string.IsNullOrWhiteSpace(this.TargetPath) ? (!string.Equals(Path.GetExtension(this.TargetPath), ".imgcv2", StringComparison.OrdinalIgnoreCase) ? CliTargetMode.Img : CliTargetMode.Imgcv2) : CliTargetMode.ReadOnly;
                    this.TargetMode = cliTargetMode;
                    long? nullable;
                    if (this.TargetMode == CliTargetMode.ReadOnly)
                    {
                        if (!string.IsNullOrWhiteSpace(this.TargetPath))
                        {
                            error = "Read Only mode does not use --target.";
                            return false;
                        }
                        if (this.Resume || this.Overwrite)
                        {
                            error = "Read Only mode does not support --resume or --overwrite.";
                            return false;
                        }
                        nullable = this.StopAfterBytes;
                        if (nullable.HasValue)
                        {
                            error = "Read Only mode does not support --stop-after-bytes because there is no resumable target.";
                            return false;
                        }
                    }
                    else if (string.IsNullOrWhiteSpace(this.TargetPath))
                    {
                        error = "A target path is required unless --target-mode readonly is used.";
                        return false;
                    }
                    if (this.TargetMode != CliTargetMode.Imgcv2 && (!string.IsNullOrWhiteSpace(this.JobTag) || !string.IsNullOrWhiteSpace(this.NotesFilePath) || !string.IsNullOrWhiteSpace(this.NotesText)))
                    {
                        error = "Job Tag / Notes are supported only for .imgcv2 targets.";
                        return false;
                    }
                    if (this.TargetMode == CliTargetMode.Imgcv2)
                    {
                        nullable = this.TargetOffsetBytes;
                        if (nullable.GetValueOrDefault() != 0L)
                        {
                            error = ".imgcv2 targets do not support an explicit --target-offset.";
                            return false;
                        }
                    }
                    return true;
                case CliCommandKind.MakeTestImage:
                    if (!string.IsNullOrWhiteSpace(this.TestImagePath))
                    {
                        long? testImageSizeBytes = this.TestImageSizeBytes;
                        if (testImageSizeBytes.HasValue)
                        {
                            testImageSizeBytes = this.TestImageSizeBytes;
                            long num = 0;
                            if (!(testImageSizeBytes.GetValueOrDefault() <= num & testImageSizeBytes.HasValue))
                                return true;
                        }
                    }
                    error = "--make-test-image requires an output path and --size <bytes>.";
                    return false;
                case CliCommandKind.MakeImgcResearchSet:
                    if (!string.IsNullOrWhiteSpace(this.ImgcResearchSetDirectory))
                        return true;
                    error = "--make-imgc-research-set requires an output directory path.";
                    return false;
                case CliCommandKind.VerifyImgcResearchSet:
                    if (!string.IsNullOrWhiteSpace(this.VerifyImgcResearchSetDirectory))
                        return true;
                    error = "--verify-imgc-research-set requires a directory path.";
                    return false;
                case CliCommandKind.Inspect:
                    if (!string.IsNullOrWhiteSpace(this.InspectPath))
                        return true;
                    error = "--inspect requires a path.";
                    return false;
                case CliCommandKind.Annotate:
                    if (string.IsNullOrWhiteSpace(this.AnnotatePath))
                    {
                        error = "--annotate requires a path.";
                        return false;
                    }
                    if (!string.IsNullOrWhiteSpace(this.JobTag) || !string.IsNullOrWhiteSpace(this.NotesFilePath) || !string.IsNullOrWhiteSpace(this.NotesText))
                        return true;
                    error = "--annotate requires --job-tag and/or notes content.";
                    return false;
                case CliCommandKind.CaptureUi:
                    return true;
                default:
                    error = "Unsupported CLI command.";
                    return false;
            }
        }

        public CliCommandLine Build()
        {
            return new CliCommandLine()
            {
                Command = this.Command,
                ShowHelp = this.ShowHelp,
                ResetEula = this.ResetEula,
                NoElevation = this.NoElevation,
                TestMenu = this.TestMenu,
                AcceptEula = this.AcceptEula,
                NonInteractive = this.NonInteractive,
                SourcePath = CliCommandLine.NormalizePathValue(this.SourcePath),
                TargetPath = CliCommandLine.NormalizePathValue(this.TargetPath),
                TargetMode = this.TargetMode,
                Resume = this.Resume,
                Overwrite = this.Overwrite,
                SourceOffsetBytes = this.SourceOffsetBytes,
                TargetOffsetBytes = this.TargetOffsetBytes,
                HashAlgorithmsText = this.HashAlgorithmsText,
                JobTag = this.JobTag,
                NotesFilePath = CliCommandLine.NormalizePathValue(this.NotesFilePath),
                NotesText = this.NotesText,
                SaveLogPath = CliCommandLine.NormalizePathValue(this.SaveLogPath),
                StopAfterBytes = this.StopAfterBytes,
                SimulatePhysicalSource = this.SimulatePhysicalSource,
                AllowDamagedImgcv2 = this.AllowDamagedImgcv2,
                InjectReadFailureOffsets = this.InjectReadFailureOffsets,
                Inject4kFailureOffsets = this.Inject4kFailureOffsets,
                TestImagePath = CliCommandLine.NormalizePathValue(this.TestImagePath),
                TestImageSizeBytes = this.TestImageSizeBytes,
                TestImageLayout = this.TestImageLayout,
                TestImageSeed = this.TestImageSeed,
                ImgcResearchSetDirectory = CliCommandLine.NormalizePathValue(this.ImgcResearchSetDirectory),
                VerifyImgcResearchSetDirectory = CliCommandLine.NormalizePathValue(this.VerifyImgcResearchSetDirectory),
                InspectPath = CliCommandLine.NormalizePathValue(this.InspectPath),
                DumpMetadataPath = CliCommandLine.NormalizePathValue(this.DumpMetadataPath),
                DumpLogPath = CliCommandLine.NormalizePathValue(this.DumpLogPath),
                DumpJobHistoryPath = CliCommandLine.NormalizePathValue(this.DumpJobHistoryPath),
                DumpLatestJobPath = CliCommandLine.NormalizePathValue(this.DumpLatestJobPath),
                AnnotatePath = CliCommandLine.NormalizePathValue(this.AnnotatePath),
                CaptureUiDirectory = CliCommandLine.NormalizePathValue(this.CaptureUiDirectory)
            };
        }
    }
}
