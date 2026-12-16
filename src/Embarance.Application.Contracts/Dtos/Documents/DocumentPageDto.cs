using System.Collections.Generic;
using Embarance.Enums;

namespace Embarance.Dtos.Documents;

public class DocumentPageDto
{
    public int PageNumber { get; set; }
    public PageExtractionMethod Method { get; set; }
    public string Text { get; set; } = default!;

    /// <summary>Mean OCR confidence (0..1); <c>null</c> for pages read from a PDF text layer.</summary>
    public double? OcrConfidence { get; set; }

    public List<DocumentTextBlockDto> Blocks { get; set; } = [];
}

/// <summary>An OCR line; the box is relative to the page (0..1, origin top left).</summary>
public class DocumentTextBlockDto
{
    public string Text { get; set; } = default!;
    public double X { get; set; }
    public double Y { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
    public double Confidence { get; set; }
}
