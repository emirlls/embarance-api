using System;
using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Identity;

namespace Embarance.ExceptionHandling;

/// <summary>
/// A password or user name the identity rules refuse is a bad request. The identity errors carry no code, so the
/// default finder answers them like an authorization failure (403).
/// </summary>
[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IHttpExceptionStatusCodeFinder))]
public class IdentityRuleStatusCodeFinder : DefaultHttpExceptionStatusCodeFinder, ITransientDependency
{
    public IdentityRuleStatusCodeFinder(IOptions<AbpExceptionHttpStatusCodeOptions> options) : base(options)
    {
    }

    public override HttpStatusCode GetStatusCode(HttpContext httpContext, Exception exception)
        => exception is AbpIdentityResultException ? HttpStatusCode.BadRequest : base.GetStatusCode(httpContext, exception);
}
