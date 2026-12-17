using Embarance.Enums;

namespace Embarance.Documents;

/// <summary>An uploaded file that passed inspection: safe name, recognised format, size and content hash.</summary>
public sealed record InspectedFile(
    string FileName,
    DocumentFileType FileType,
    string ContentType,
    long SizeInBytes,
    string Sha256
);
