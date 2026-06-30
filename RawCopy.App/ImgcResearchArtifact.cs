namespace RawCopy.App;

internal sealed record ImgcResearchArtifact(
  string Path,
  long SizeBytes,
  string Sha256,
  string Purpose)
;
