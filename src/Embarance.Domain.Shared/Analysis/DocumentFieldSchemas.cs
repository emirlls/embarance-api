using System.Collections.Generic;
using System.Linq;
using Embarance.Enums;

namespace Embarance.Analysis;

public sealed record FieldDefinition(string Key, FieldType Type, string Description, bool IsSensitive = false);

/// <summary>
/// Which fields are read from which document type. Kept small on purpose: a small local model is more accurate with
/// few fields per document. Descriptions are Turkish because the documents are.
/// </summary>
public static class DocumentFieldSchemas
{
    private static readonly FieldDefinition Plate = new(FieldKeys.PlateNumber, FieldType.PlateNumber, "Aracın plakası");
    private static readonly FieldDefinition Policy = new(FieldKeys.PolicyNumber, FieldType.Identifier, "Sigorta poliçe numarası");
    private static readonly FieldDefinition FullName = new(FieldKeys.FullName, FieldType.Text, "Belgedeki kişinin adı soyadı");
    private static readonly FieldDefinition NationalId =
        new(FieldKeys.NationalIdNumber, FieldType.NationalId, "T.C. kimlik numarası (11 hane)", IsSensitive: true);
    private static readonly FieldDefinition Currency = new(FieldKeys.Currency, FieldType.Currency, "Tutarların para birimi");

    public static readonly IReadOnlyDictionary<DocumentCategory, IReadOnlyList<FieldDefinition>> ByCategory =
        new Dictionary<DocumentCategory, IReadOnlyList<FieldDefinition>>
        {
            [DocumentCategory.AccidentReport] =
            [
                new(FieldKeys.IncidentDate, FieldType.Date, "Kazanın olduğu tarih"),
                new(FieldKeys.IncidentTime, FieldType.Time, "Kazanın olduğu saat"),
                new(FieldKeys.IncidentLocation, FieldType.Text, "Kazanın olduğu yer (il, ilçe, cadde)"),
                new(FieldKeys.IncidentDescription, FieldType.Text, "Kazanın kısa anlatımı, sürücü beyanından"),
                new(FieldKeys.ReportNumber, FieldType.Identifier, "Tutanak numarası"),
                Plate, Policy
            ],
            [DocumentCategory.VehicleRegistration] =
            [
                Plate,
                new(FieldKeys.Make, FieldType.Text, "Aracın markası"),
                new(FieldKeys.Model, FieldType.Text, "Aracın ticari adı / modeli"),
                new(FieldKeys.ModelYear, FieldType.Year, "Model yılı"),
                new(FieldKeys.ChassisNumber, FieldType.Vin, "Şasi numarası (17 karakter)"),
                FullName, NationalId
            ],
            [DocumentCategory.DriverLicense] =
            [
                FullName, NationalId,
                new(FieldKeys.DriverLicenseNumber, FieldType.Identifier, "Sürücü belgesi numarası")
            ],
            [DocumentCategory.PolicyDocument] =
            [
                Policy, Plate, FullName,
                new(FieldKeys.DeductibleAmount, FieldType.Money, "Muafiyet tutarı"), Currency
            ],
            [DocumentCategory.ExpertReport] =
            [
                new(FieldKeys.ReportNumber, FieldType.Identifier, "Eksper rapor numarası"),
                Plate,
                new(FieldKeys.IncidentDate, FieldType.Date, "Hasar / kaza tarihi"),
                new(FieldKeys.EstimatedRepairCost, FieldType.Money, "Tespit edilen toplam hasar / onarım tutarı"), Currency
            ],
            [DocumentCategory.RepairEstimate] =
            [
                Plate,
                new(FieldKeys.EstimatedRepairCost, FieldType.Money, "Teklifin toplam onarım tutarı"), Currency
            ],
            [DocumentCategory.Invoice] =
            [
                new(FieldKeys.InvoiceAmount, FieldType.Money, "Faturanın genel toplamı (vergiler dahil)"), Currency, Plate
            ],
            [DocumentCategory.IdentityDocument] = [FullName, NationalId]
        };

    public static IReadOnlyList<FieldDefinition> For(DocumentCategory category)
        => ByCategory.TryGetValue(category, out var fields) ? fields : [];

    public static FieldDefinition? Find(DocumentCategory category, string key)
        => For(category).FirstOrDefault(f => f.Key == key);
}
