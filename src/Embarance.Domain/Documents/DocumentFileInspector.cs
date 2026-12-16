using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using Embarance.Constants;
using Embarance.Enums;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace Embarance.Documents;

/// <summary>
/// Recognises PDF, JPEG and PNG by their magic bytes. The extension must name the same format, so a renamed
/// executable or archive never passes as a document.
/// </summary>
public class DocumentFileInspector : IDocumentFileInspector, ISingletonDependency
{
    private static readonly IReadOnlyList<(DocumentFileType Type, byte[] Signature, string ContentType)> Formats =
    [
        (DocumentFileType.Pdf, "%PDF-"u8.ToArray(), "application/pdf"),
        (DocumentFileType.Jpeg, [0xFF, 0xD8, 0xFF], "image/jpeg"),
        (DocumentFileType.Png, [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A], "image/png")
    ];

    private static readonly IReadOnlyDictionary<string, DocumentFileType> Extensions =
        new Dictionary<string, DocumentFileType>(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = DocumentFileType.Pdf,
            [".jpg"] = DocumentFileType.Jpeg,
            [".jpeg"] = DocumentFileType.Jpeg,
            [".png"] = DocumentFileType.Png
        };

    public InspectedFile Inspect(string fileName, byte[] content)
    {
        Check.NotNull(content, nameof(content));
        EnsureSize(content.LongLength);

        var safeName = GetSafeFileName(fileName);
        if (!Extensions.TryGetValue(Path.GetExtension(safeName), out var expectedType))
        {
            throw new BusinessException(ExceptionCodes.Document.UnsupportedFileType);
        }

        var format = Detect(content);
        if (format is null || format.Value.Type != expectedType)
        {
            throw new BusinessException(ExceptionCodes.Document.UnsupportedFileType);
        }

        return new InspectedFile(safeName, format.Value.Type, format.Value.ContentType, content.LongLength,
            Convert.ToHexStringLower(SHA256.HashData(content)));
    }

    private static void EnsureSize(long size)
    {
        if (size == 0)
        {
            throw new BusinessException(ExceptionCodes.Document.EmptyFile);
        }

        if (size > DocumentConstants.MaxFileSizeBytes)
        {
            throw new BusinessException(ExceptionCodes.Document.FileTooLarge)
                .WithData(ExceptionDataKeys.MaxSizeInMegabytes, DocumentConstants.MaxFileSizeInMegabytes);
        }
    }

    private static (DocumentFileType Type, string ContentType)? Detect(ReadOnlySpan<byte> content)
    {
        foreach (var format in Formats)
        {
            if (content.StartsWith(format.Signature))
            {
                return (format.Type, format.ContentType);
            }
        }

        return null;
    }

    /// <summary>Drops any directory part (either separator, whatever the OS) and control characters.</summary>
    private static string GetSafeFileName(string? fileName)
    {
        var name = fileName ?? string.Empty;
        name = name[(name.LastIndexOfAny(['/', '\\']) + 1)..];
        name = string.Concat(name.Split(Path.GetInvalidFileNameChars())).Trim();

        if (name.Length == 0 || name.Length > DocumentConstants.FileNameMaxLength)
        {
            throw new BusinessException(ExceptionCodes.Document.UnsupportedFileType);
        }

        return name;
    }
}
