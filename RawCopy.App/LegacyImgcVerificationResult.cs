namespace RawCopy.App;

internal sealed record LegacyImgcVerificationResult(
  string BaseName,
  bool Success,
  long RawSizeBytes,
  string RawSha256,
  string DecodedPath,
  string? ErrorMessage)
;
