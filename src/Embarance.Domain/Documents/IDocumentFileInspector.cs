namespace Embarance.Documents;

public interface IDocumentFileInspector
{
    /// <summary>
    /// Accepts a file only when its content is a supported format and its extension names that same format;
    /// otherwise throws a business error.
    /// </summary>
    InspectedFile Inspect(string fileName, byte[] content);
}
