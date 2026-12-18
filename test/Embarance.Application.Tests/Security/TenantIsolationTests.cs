using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Embarance.Analysis;
using Embarance.Constants;
using Embarance.Dtos.Claims;
using Embarance.Dtos.Documents;
using Embarance.Dtos.Findings;
using Embarance.Dtos.Members;
using Embarance.Dtos.Reviews;
using Embarance.Enums;
using Embarance.Fakes;
using Embarance.Findings;
using Embarance.Identity;
using Embarance.Processing;
using Embarance.Services.Audit;
using Embarance.Services.Claims;
using Embarance.Services.Findings;
using Embarance.Services.Members;
using Embarance.Services.Reviews;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Entities;
using Xunit;

namespace Embarance.Security;

/// <summary>
/// Every endpoint that takes a record id, called by another tenant's claims manager (who holds every claim permission
/// in their own tenant), answers not-found and changes nothing.
/// </summary>
public class TenantIsolationTests : EmbaranceApplicationTestBase
{
    private FakeDocumentTextExtractor Extractor => GetRequiredService<FakeDocumentTextExtractor>();
    private FakeDocumentAnalyzer Analyzer => GetRequiredService<FakeDocumentAnalyzer>();
    private DocumentProcessingJobRunner DocumentRunner => GetRequiredService<DocumentProcessingJobRunner>();
    private ClaimAnalysisRunner ClaimRunner => GetRequiredService<ClaimAnalysisRunner>();
    private IClaimAnalysisAppService AnalysisAppService => GetRequiredService<IClaimAnalysisAppService>();
    private IDocumentReviewAppService ReviewAppService => GetRequiredService<IDocumentReviewAppService>();
    private IClaimNoteAppService NoteAppService => GetRequiredService<IClaimNoteAppService>();
    private IClaimTaskAppService TaskAppService => GetRequiredService<IClaimTaskAppService>();
    private TestClock Clock => GetRequiredService<TestClock>();

    public TenantIsolationTests()
    {
        Extractor.Reset();
        Analyzer.Reset();
        GetRequiredService<FakeClaimSummarizer>().Reset();
        Clock.Offset = TimeSpan.Zero;
    }

    private sealed record TenantAWorld(Guid ClaimId, Guid DocumentId, Guid FindingId, Guid NoteId, Guid TaskId, Guid MembershipId = default);

    private async Task<TenantAWorld> CreateTenantAWorldAsync()
    {
        var claim = await CreateClaimAsync(plate: "34 ABC 123");
        var document = await UploadAsync(claim.Id);
        Extractor.Returns(FakeDocumentTextExtractor.OnePage("Plaka: 34 ABC 128"));
        Analyzer.Returns(FakeDocumentAnalyzer.Result(nameof(DocumentCategory.AccidentReport), 0.9,
            FakeDocumentAnalyzer.Field(FieldKeys.PlateNumber, "34 ABC 128", "Plaka: 34 ABC 128")));
        while (await DocumentRunner.RunDueJobsAsync() > 0)
        {
        }

        Clock.Offset += FindingConstants.AnalysisDelay + TimeSpan.FromSeconds(1);
        while (await ClaimRunner.RunDueAsync() > 0)
        {
        }

        using (LoginAs(TestUsers.Manager))
        {
            var finding = (await AnalysisAppService.GetFindingsAsync(claim.Id)).Items.First();
            var note = await NoteAppService.CreateAsync(claim.Id, new CreateClaimNoteDto { Text = "Ekspertiz bekleniyor" });
            var task = await TaskAppService.CreateAsync(claim.Id,
                new CreateClaimTaskDto { Title = "Ekspertiz iste", AssignedUserId = TestUsers.Adjuster.Id });
            var membershipId = (await GetRequiredService<IOrganizationMembershipRepository>().FindByUserAsync(TestUsers.Adjuster.Id))!.Id;
            return new TenantAWorld(claim.Id, document.Id, finding.Id, note.Id, task.Id, membershipId);
        }
    }

    /// <summary>Every id-taking app service method, keyed "IService.Method", called with tenant A's ids.</summary>
    private Dictionary<string, Func<Task>> IdCalls(TenantAWorld a)
    {
        var claims = ClaimAppService;
        var documents = DocumentAppService;
        return new Dictionary<string, Func<Task>>
        {
            [$"{nameof(IClaimFileAppService)}.{nameof(IClaimFileAppService.GetAsync)}"] = () => claims.GetAsync(a.ClaimId),
            [$"{nameof(IClaimFileAppService)}.{nameof(IClaimFileAppService.UpdateAsync)}"] = () =>
                claims.UpdateAsync(a.ClaimId, new UpdateClaimFileDto { PolicyNumber = "X", PlateNumber = "06 X 1" }),
            [$"{nameof(IClaimFileAppService)}.{nameof(IClaimFileAppService.AssignAsync)}"] = () =>
                claims.AssignAsync(a.ClaimId, new AssignClaimFileDto { UserId = TestUsers.OtherTenantManager.Id }),
            [$"{nameof(IClaimFileAppService)}.{nameof(IClaimFileAppService.ChangeStatusAsync)}"] = () =>
                claims.ChangeStatusAsync(a.ClaimId, new ChangeClaimStatusDto { Status = ClaimStatus.InReview }),
            [$"{nameof(IClaimFileAppService)}.{nameof(IClaimFileAppService.GetTimelineAsync)}"] = () => claims.GetTimelineAsync(a.ClaimId),

            [$"{nameof(Services.Documents.IClaimDocumentAppService)}.UploadAsync"] = () =>
                documents.UploadAsync(a.ClaimId, new UploadClaimDocumentDto { File = File(OtherPdfContent) }),
            [$"{nameof(Services.Documents.IClaimDocumentAppService)}.UploadVersionAsync"] = () =>
                documents.UploadVersionAsync(a.DocumentId, new UploadDocumentVersionDto { File = File(OtherPdfContent) }),
            [$"{nameof(Services.Documents.IClaimDocumentAppService)}.GetListAsync"] = () => documents.GetListAsync(a.ClaimId),
            [$"{nameof(Services.Documents.IClaimDocumentAppService)}.GetAsync"] = () => documents.GetAsync(a.DocumentId),
            [$"{nameof(Services.Documents.IClaimDocumentAppService)}.DownloadAsync"] = () => documents.DownloadAsync(a.DocumentId, null),
            [$"{nameof(Services.Documents.IClaimDocumentAppService)}.ChangeCategoryAsync"] = () =>
                documents.ChangeCategoryAsync(a.DocumentId, new ChangeDocumentCategoryDto { Category = DocumentCategory.Invoice }),
            [$"{nameof(Services.Documents.IClaimDocumentAppService)}.RejectAsync"] = () =>
                documents.RejectAsync(a.DocumentId, new RejectDocumentDto { Reason = "Okunmuyor" }),
            [$"{nameof(Services.Documents.IClaimDocumentAppService)}.ArchiveAsync"] = () => documents.ArchiveAsync(a.DocumentId),
            [$"{nameof(Services.Documents.IClaimDocumentAppService)}.GetPagesAsync"] = () => documents.GetPagesAsync(a.DocumentId, null),
            [$"{nameof(Services.Documents.IClaimDocumentAppService)}.ReprocessAsync"] = () => documents.ReprocessAsync(a.DocumentId),
            [$"{nameof(Services.Documents.IClaimDocumentAppService)}.GetAnalysisAsync"] = () => documents.GetAnalysisAsync(a.DocumentId, null),
            [$"{nameof(Services.Documents.IClaimDocumentAppService)}.GetClaimExtractedFieldsAsync"] = () =>
                documents.GetClaimExtractedFieldsAsync(a.ClaimId),

            [$"{nameof(IClaimAnalysisAppService)}.{nameof(IClaimAnalysisAppService.GetAsync)}"] = () => AnalysisAppService.GetAsync(a.ClaimId),
            [$"{nameof(IClaimAnalysisAppService)}.{nameof(IClaimAnalysisAppService.AnalyzeAsync)}"] = () => AnalysisAppService.AnalyzeAsync(a.ClaimId),
            [$"{nameof(IClaimAnalysisAppService)}.{nameof(IClaimAnalysisAppService.GetFindingsAsync)}"] = () =>
                AnalysisAppService.GetFindingsAsync(a.ClaimId, includeRetired: true),
            [$"{nameof(IClaimAnalysisAppService)}.{nameof(IClaimAnalysisAppService.ReviewFindingAsync)}"] = () =>
                AnalysisAppService.ReviewFindingAsync(a.FindingId, new ReviewFindingDto { Status = FindingReviewStatus.Dismissed, Note = "Yok" }),

            [$"{nameof(IClaimNoteAppService)}.{nameof(IClaimNoteAppService.GetListAsync)}"] = () => NoteAppService.GetListAsync(a.ClaimId),
            [$"{nameof(IClaimNoteAppService)}.{nameof(IClaimNoteAppService.CreateAsync)}"] = () =>
                NoteAppService.CreateAsync(a.ClaimId, new CreateClaimNoteDto { Text = "Not" }),
            [$"{nameof(IClaimNoteAppService)}.{nameof(IClaimNoteAppService.DeleteAsync)}"] = () => NoteAppService.DeleteAsync(a.NoteId),

            [$"{nameof(IClaimTaskAppService)}.{nameof(IClaimTaskAppService.GetListAsync)}"] = () => TaskAppService.GetListAsync(a.ClaimId),
            [$"{nameof(IClaimTaskAppService)}.{nameof(IClaimTaskAppService.CreateAsync)}"] = () =>
                TaskAppService.CreateAsync(a.ClaimId, new CreateClaimTaskDto { Title = "Görev" }),
            [$"{nameof(IClaimTaskAppService)}.{nameof(IClaimTaskAppService.UpdateAsync)}"] = () =>
                TaskAppService.UpdateAsync(a.TaskId, new UpdateClaimTaskDto { Title = "Değişti" }),
            [$"{nameof(IClaimTaskAppService)}.{nameof(IClaimTaskAppService.CompleteAsync)}"] = () => TaskAppService.CompleteAsync(a.TaskId),
            [$"{nameof(IClaimTaskAppService)}.{nameof(IClaimTaskAppService.CancelAsync)}"] = () => TaskAppService.CancelAsync(a.TaskId),

            [$"{nameof(IDocumentReviewAppService)}.{nameof(IDocumentReviewAppService.GetAsync)}"] = () => ReviewAppService.GetAsync(a.DocumentId),
            [$"{nameof(IDocumentReviewAppService)}.{nameof(IDocumentReviewAppService.DecideFieldAsync)}"] = () =>
                ReviewAppService.DecideFieldAsync(a.DocumentId,
                    new DecideFieldDto { FieldKey = FieldKeys.PlateNumber, Kind = FieldDecisionKind.Confirmed }),
            [$"{nameof(IDocumentReviewAppService)}.{nameof(IDocumentReviewAppService.CompleteAsync)}"] = () => ReviewAppService.CompleteAsync(a.DocumentId),

            // Claims managers do not manage members; the other organization's administrator does.
            [$"{nameof(IMemberAppService)}.{nameof(IMemberAppService.ChangeRoleAsync)}"] = () =>
                AsOtherTenantAdmin(members => members.ChangeRoleAsync(a.MembershipId, new MemberRoleDto { Role = EmbaranceRole.Auditor })),
            [$"{nameof(IMemberAppService)}.{nameof(IMemberAppService.DeactivateAsync)}"] = () =>
                AsOtherTenantAdmin(members => members.DeactivateAsync(a.MembershipId)),
            [$"{nameof(IMemberAppService)}.{nameof(IMemberAppService.ActivateAsync)}"] = () =>
                AsOtherTenantAdmin(members => members.ActivateAsync(a.MembershipId, new MemberRoleDto { Role = EmbaranceRole.Auditor })),

            // Claims managers do not read the audit log; the other tenant's auditor does.
            [$"{nameof(IAuditLogAppService)}.{nameof(IAuditLogAppService.GetClaimChangesAsync)}"] = async () =>
            {
                using (LoginAs(TestUsers.OtherTenantAuditor))
                {
                    await GetRequiredService<IAuditLogAppService>().GetClaimChangesAsync(a.ClaimId);
                }
            },
        };
    }

    private async Task AsOtherTenantAdmin(Func<IMemberAppService, Task> call)
    {
        using (LoginAs(TestUsers.OtherTenantAdmin))
        {
            await call(GetRequiredService<IMemberAppService>());
        }
    }

    [Fact]
    public void The_sweep_covers_every_app_service_method_that_takes_a_record_id()
    {
        var idMethods = typeof(IClaimFileAppService).Assembly.GetTypes()
            .Where(t => t.IsInterface && typeof(IApplicationService).IsAssignableFrom(t))
            // The platform admin's services read every organization by design; PlatformAccessTests covers them.
            .Where(t => t.Namespace != typeof(Services.Platform.IPlatformUserAppService).Namespace)
            .SelectMany(t => t.GetMethods().Select(m => (Service: t, Method: m)))
            .Where(x => x.Method.GetParameters().Any(p => p.ParameterType == typeof(Guid)))
            .Select(x => $"{x.Service.Name}.{x.Method.Name}")
            .ToHashSet();
        var swept = IdCalls(new TenantAWorld(Guid.Empty, Guid.Empty, Guid.Empty, Guid.Empty, Guid.Empty)).Keys.ToHashSet();

        idMethods.Except(swept).ShouldBeEmpty("a new endpoint takes an id: add it to the tenant isolation sweep");
        swept.Except(idMethods).ShouldBeEmpty();
    }

    [Fact]
    public async Task Another_tenant_gets_not_found_for_every_record_and_changes_nothing()
    {
        var a = await CreateTenantAWorldAsync();
        ClaimFileDetailDto before;
        using (LoginAs(TestUsers.Manager))
        {
            before = await ClaimAppService.GetAsync(a.ClaimId);
        }

        var leaks = new List<string>();
        foreach (var (name, call) in IdCalls(a))
        {
            using (LoginAs(TestUsers.OtherTenantManager))
            {
                try
                {
                    await call();
                    leaks.Add($"{name}: succeeded");
                }
                catch (BusinessException exception) when (exception.Code?.EndsWith(":NotFound") == true)
                {
                }
                catch (EntityNotFoundException)
                {
                }
                catch (Exception exception)
                {
                    leaks.Add($"{name}: {exception.GetType().Name} {(exception as BusinessException)?.Code}");
                }
            }
        }

        leaks.ShouldBeEmpty();
        using (LoginAs(TestUsers.Manager))
        {
            var after = await ClaimAppService.GetAsync(a.ClaimId);
            (after.Status, after.PlateNumber, after.AssignedUserId).ShouldBe((before.Status, before.PlateNumber, before.AssignedUserId));
            (await DocumentAppService.GetListAsync(a.ClaimId)).Items.Single().Status.ShouldNotBe(DocumentStatus.Rejected);
            (await NoteAppService.GetListAsync(a.ClaimId)).Items.Count.ShouldBe(1);
            (await TaskAppService.GetListAsync(a.ClaimId)).Items.Single().Status.ShouldBe(ClaimTaskStatus.Open);
            var adjuster = (await GetRequiredService<IOrganizationMembershipRepository>().GetAsync(a.MembershipId));
            (adjuster.Role, adjuster.IsActive).ShouldBe((EmbaranceRole.ClaimsAdjuster, true));
            (await AnalysisAppService.GetFindingsAsync(a.ClaimId)).Items.Single(f => f.Id == a.FindingId).ReviewStatus
                .ShouldBe(FindingReviewStatus.Open);
        }
    }

    [Fact]
    public async Task Another_tenants_lists_show_none_of_the_records()
    {
        await CreateTenantAWorldAsync();

        using (LoginAs(TestUsers.OtherTenantManager))
        {
            (await ClaimAppService.GetListAsync(new ClaimFileListInput())).TotalCount.ShouldBe(0);
            (await AnalysisAppService.GetReviewQueueAsync(new PagedResultRequestDto())).TotalCount.ShouldBe(0);
            (await TaskAppService.GetMyListAsync(new GetMyTasksInput())).TotalCount.ShouldBe(0);
        }
    }
}
