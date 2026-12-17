using System;
using System.Collections.Generic;
using Embarance.Enums;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Embarance.Processing;

/// <summary>
/// The extracted text of one page of a document version, with the positions of its OCR lines. Extraction results are
/// what later stages (classification, field extraction) cite as their source, so a page is never edited: reprocessing
/// replaces the pages of the version.
/// </summary>
public class DocumentPage : BasicAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid ClaimDocumentId { get; private set; }
    public Guid DocumentVersionId { get; private set; }
    public int PageNumber { get; private set; }
    public PageExtractionMethod Method { get; private set; }
    public string Text { get; private set; } = default!;
    public double? OcrConfidence { get; private set; }
    public List<PageTextBlock> Blocks { get; private set; } = [];

    protected DocumentPage()
    {
    }

    internal DocumentPage(Guid id, Guid tenantId, Guid claimDocumentId, Guid documentVersionId, ExtractedPage page)
        : base(id)
    {
        TenantId = tenantId;
        ClaimDocumentId = claimDocumentId;
        DocumentVersionId = documentVersionId;
        PageNumber = Check.Range(page.PageNumber, nameof(page.PageNumber), 1, int.MaxValue);
        Method = page.Method;
        Text = page.Text;
        OcrConfidence = page.OcrConfidence;
        Blocks = page.Blocks
            .ConvertAll(b => new PageTextBlock(b.Text, b.X, b.Y, b.Width, b.Height, b.Confidence));
    }
}

/// <summary>A line of OCR text; the box is normalized to the page (0..1, origin top left).</summary>
public class PageTextBlock
{
    public string Text { get; private set; } = default!;
    public double X { get; private set; }
    public double Y { get; private set; }
    public double Width { get; private set; }
    public double Height { get; private set; }
    public double Confidence { get; private set; }

    protected PageTextBlock()
    {
    }

    public PageTextBlock(string text, double x, double y, double width, double height, double confidence)
    {
        Text = text;
        X = x;
        Y = y;
        Width = width;
        Height = height;
        Confidence = confidence;
    }
}
