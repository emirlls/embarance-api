namespace Embarance.Enums;

/// <summary>Roles every tenant starts with; each one is a preset of permissions.</summary>
public enum EmbaranceRole
{
    TenantAdmin = 0,
    ClaimsManager = 1,
    ClaimsAdjuster = 2,
    DocumentOperator = 3,
    Auditor = 4
}
