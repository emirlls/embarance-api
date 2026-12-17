using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Embarance.Enums;

namespace Embarance.Processing;

/// <summary>
/// Reads the page texts of a stored file. The implementation is a separate processing service (OCR, PDF text layer);
/// the business code only sees this contract, so the engine can change without touching it.
/// </summary>
public interface IDocumentTextExtractor
{
    /// <exception cref="DocumentProcessingException">The file could not be read; tells whether retrying can help.</exception>
    Task<DocumentTextExtraction> ExtractAsync(string fileName, Stream content, CancellationToken cancellationToken);
}

public sealed record DocumentTextExtraction(
    List<ExtractedPage> Pages,
    IReadOnlyCollection<string> Warnings,
    string EngineName,
    string EngineVersion);

public sealed record ExtractedPage(
    int PageNumber,
    PageExtractionMethod Method,
    string Text,
    double? OcrConfidence,
    List<ExtractedTextBlock> Blocks);

public sealed record ExtractedTextBlock(string Text, double X, double Y, double Width, double Height, double Confidence);

public class DocumentProcessingException : Exception
{
    public DocumentProcessingException(string errorCode, bool isTransient, Exception? innerException = null)
        : base($"Document processing failed: {errorCode}", innerException)
    {
        ErrorCode = errorCode;
        IsTransient = isTransient;
    }

    /// <summary>A stable code (e.g. <c>CorruptFile</c>, <c>Timeout</c>); never contains document content.</summary>
    public string ErrorCode { get; }

    /// <summary><c>true</c> when the same request may succeed later (service down, timeout).</summary>
    public bool IsTransient { get; }
}
