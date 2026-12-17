namespace Embarance.Analysis;

/// <summary>Where a value stands on its page (0..1, origin top left); known only for OCR'd pages.</summary>
public record FieldBox(double X, double Y, double Width, double Height);
