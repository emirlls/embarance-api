namespace Embarance.Enums;

/// <summary>The steps of document processing, run one after another as separate jobs.</summary>
public enum ProcessingStage
{
    /// <summary>Page texts from the PDF text layer or OCR.</summary>
    TextExtraction = 1,

    /// <summary>Classification and field extraction from the page texts.</summary>
    Analysis = 2
}
