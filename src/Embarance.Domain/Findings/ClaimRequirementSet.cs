using System;
using System.Collections.Generic;
using System.Linq;
using Embarance.Analysis;
using Embarance.Constants;
using Embarance.Enums;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Embarance.Findings;

/// <summary>
/// The tenant's checklist: which documents a claim needs and which fields each must give (spec §4.7). One per tenant
/// for now; claim types or products would each get their own.
/// </summary>
public class ClaimRequirementSet : AuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public List<DocumentRequirement> Documents { get; private set; } = [];

    protected ClaimRequirementSet()
    {
    }

    private ClaimRequirementSet(Guid id, Guid tenantId) : base(id)
    {
        TenantId = tenantId;
    }

    /// <summary>A motor accident claim's usual papers.</summary>
    public static ClaimRequirementSet CreateDefault(Guid id, Guid tenantId)
    {
        var set = new ClaimRequirementSet(id, tenantId);
        set.Replace(
        [
            new DocumentRequirement(DocumentCategory.AccidentReport, [FieldKeys.IncidentDate, FieldKeys.IncidentLocation, FieldKeys.PlateNumber]),
            new DocumentRequirement(DocumentCategory.VehicleRegistration, [FieldKeys.PlateNumber, FieldKeys.ChassisNumber]),
            new DocumentRequirement(DocumentCategory.DriverLicense, [FieldKeys.FullName]),
            new DocumentRequirement(DocumentCategory.PolicyDocument, [FieldKeys.PolicyNumber, FieldKeys.PlateNumber])
        ]);
        return set;
    }

    public void Replace(IReadOnlyCollection<DocumentRequirement> documents)
    {
        var valid = documents.Select(d => d.Category).Distinct().Count() == documents.Count
                    && documents.All(d => d.Category != DocumentCategory.Unknown
                                          && d.RequiredFields.Distinct().Count() == d.RequiredFields.Count
                                          && d.RequiredFields.All(key => DocumentFieldSchemas.Find(d.Category, key) is not null));
        if (!valid)
        {
            throw new BusinessException(ExceptionCodes.Finding.InvalidRequirement);
        }

        Documents = documents.Select(d => new DocumentRequirement(d.Category, d.RequiredFields.ToList())).ToList();
    }
}

public sealed record DocumentRequirement(DocumentCategory Category, IReadOnlyList<string> RequiredFields);
