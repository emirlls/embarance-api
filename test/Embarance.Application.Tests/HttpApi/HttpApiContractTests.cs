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

    /// <summary>
    /// The only endpoints a visitor may call without signing in: opening an organization and asking whether that is
    /// allowed. Adding to this list is a security decision.
    /// </summary>
    private static readonly string[] PublicControllers = ["OrganizationSignUpController"];
    private static readonly string[] PublicServices = ["OrganizationSignUpAppService"];

    /// <summary>
    /// Endpoints any signed-in account may call whatever its organizations: listing its own organizations and opening
    /// another one. They act on the caller's own account only. Adding to this list is a security decision.
    /// </summary>
    private static readonly string[] AccountControllers = ["MyOrganizationController"];
    private static readonly string[] AccountServices = ["MyOrganizationAppService"];

    [Fact]
    public void Every_controller_action_requires_a_permission()
    {
        var controllers = HttpApiAssembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract && !PublicControllers.Contains(t.Name)
                        && !AccountControllers.Contains(t.Name))
            .ToList();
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
            .Where(t => t.IsClass && !t.IsAbstract && typeof(IApplicationService).IsAssignableFrom(t) && !PublicServices.Contains(t.Name)
                        && !AccountServices.Contains(t.Name))
            .ToList();
        services.ShouldNotBeEmpty();

        services.Where(t => t.GetCustomAttribute<AuthorizeAttribute>()?.Policy is null)
            .Select(t => t.Name)
            .ShouldBeEmpty();
    }

    [Fact]
    public void The_public_endpoints_exist_and_allow_anonymous_callers()
    {
        HttpApiAssembly.GetTypes().Single(t => t.Name == PublicControllers[0])
            .GetCustomAttribute<AllowAnonymousAttribute>().ShouldNotBeNull();
        typeof(EmbaranceApplicationModule).Assembly.GetTypes().Single(t => t.Name == PublicServices[0])
            .GetCustomAttribute<AllowAnonymousAttribute>().ShouldNotBeNull();
    }

    [Fact]
    public void The_account_endpoints_need_a_signed_in_caller()
    {
        foreach (var type in AccountControllers.Select(name => HttpApiAssembly.GetTypes().Single(t => t.Name == name))
                     .Concat(AccountServices.Select(name => typeof(EmbaranceApplicationModule).Assembly.GetTypes().Single(t => t.Name == name))))
        {
            type.GetCustomAttribute<AuthorizeAttribute>().ShouldNotBeNull(type.Name);
            type.GetCustomAttribute<AllowAnonymousAttribute>().ShouldBeNull(type.Name);
            type.GetMethods().Where(m => m.GetCustomAttribute<AllowAnonymousAttribute>() is not null).ShouldBeEmpty(type.Name);
        }
    }

    [Fact]
    public void A_closed_sign_up_is_forbidden_and_a_taken_code_is_a_conflict()
    {
        EmbaranceHttpStatusCodes.All[ExceptionCodes.SignUp.Disabled].ShouldBe(HttpStatusCode.Forbidden);
        EmbaranceHttpStatusCodes.All[ExceptionCodes.SignUp.OrganizationCodeTaken].ShouldBe(HttpStatusCode.Conflict);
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

    [Fact]
    public void Every_application_service_is_reachable_over_http()
    {
        // Controllers are written by hand; a service without one has no endpoint at all.
        var services = typeof(Services.Platform.IPlatformUserAppService).Assembly.GetTypes()
            .Where(t => t.IsInterface && typeof(IApplicationService).IsAssignableFrom(t))
            .ToList();
        var exposed = HttpApiAssembly.GetTypes()
            .Where(t => typeof(ControllerBase).IsAssignableFrom(t))
            .SelectMany(t => t.GetInterfaces())
            .ToHashSet();

        services.Where(s => !exposed.Contains(s)).Select(s => s.Name).ShouldBeEmpty();
    }
}
