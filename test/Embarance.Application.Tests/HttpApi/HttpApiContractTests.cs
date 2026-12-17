using System.Linq;
using System.Net;
using System.Reflection;
using Embarance.Constants;
using Embarance.ExceptionHandling;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shouldly;
using Volo.Abp.Application.Services;
using Volo.Abp.Reflection;
using Xunit;

namespace Embarance.HttpApi;

public class HttpApiContractTests
{
    private static readonly Assembly HttpApiAssembly = typeof(EmbaranceHttpApiModule).Assembly;

    [Fact]
    public void Every_controller_action_requires_a_permission()
    {
        var controllers = HttpApiAssembly.GetTypes().Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract).ToList();
        controllers.ShouldNotBeEmpty();

        var unprotected = controllers
            .SelectMany(c => c.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Select(m => (Controller: c, Method: m)))
            .Where(x => x.Method.GetCustomAttribute<AllowAnonymousAttribute>() is not null
                        || (x.Controller.GetCustomAttribute<AuthorizeAttribute>()?.Policy is null
                            && x.Method.GetCustomAttribute<AuthorizeAttribute>()?.Policy is null))
            .Select(x => $"{x.Controller.Name}.{x.Method.Name}")
            .ToList();

        unprotected.ShouldBeEmpty();
    }

    [Fact]
    public void Every_application_service_requires_a_permission()
    {
        // The service is the last gate: a controller added later, or a call from a consumer, still meets the check.
        var services = typeof(EmbaranceApplicationModule).Assembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && typeof(IApplicationService).IsAssignableFrom(t))
            .ToList();
        services.ShouldNotBeEmpty();

        services.Where(t => t.GetCustomAttribute<AuthorizeAttribute>()?.Policy is null)
            .Select(t => t.Name)
            .ShouldBeEmpty();
    }

    [Fact]
    public void Every_error_code_has_an_http_status()
    {
        var codes = ReflectionHelper.GetPublicConstantsRecursively(typeof(ExceptionCodes))
            .Where(code => code != ExceptionCodes.Namespace);

        codes.ShouldAllBe(code => EmbaranceHttpStatusCodes.All.ContainsKey(code));
    }

    [Fact]
    public void Records_outside_the_callers_reach_answer_not_found()
    {
        EmbaranceHttpStatusCodes.All[ExceptionCodes.Claim.NotFound].ShouldBe(HttpStatusCode.NotFound);
        EmbaranceHttpStatusCodes.All[ExceptionCodes.Document.NotFound].ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public void State_conflicts_answer_conflict_and_bad_files_unsupported_media_type()
    {
        EmbaranceHttpStatusCodes.All[ExceptionCodes.Claim.InvalidStatusTransition].ShouldBe(HttpStatusCode.Conflict);
        EmbaranceHttpStatusCodes.All[ExceptionCodes.Document.DuplicateVersion].ShouldBe(HttpStatusCode.Conflict);
        EmbaranceHttpStatusCodes.All[ExceptionCodes.Document.UnsupportedFileType].ShouldBe(HttpStatusCode.UnsupportedMediaType);
        EmbaranceHttpStatusCodes.All[ExceptionCodes.Document.FileTooLarge].ShouldBe(HttpStatusCode.RequestEntityTooLarge);
    }
}
