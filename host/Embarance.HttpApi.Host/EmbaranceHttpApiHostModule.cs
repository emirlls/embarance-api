using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Embarance.Claims;
using Embarance.Constants;
using Embarance.Documents;
using Embarance.Emailing;
using Embarance.EntityFrameworkCore;
using Embarance.HealthChecks;
using Embarance.Observability;
using Embarance.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Extensions.DependencyInjection;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.OpenApi;
using OpenIddict.Server.AspNetCore;
using OpenIddict.Validation.AspNetCore;
using Volo.Abp;
using Volo.Abp.Account;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Auditing;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Serilog;
using Volo.Abp.Auditing;
using Volo.Abp.AuditLogging.EntityFrameworkCore;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Autofac;
using Volo.Abp.BlobStoring;
using Volo.Abp.BlobStoring.FileSystem;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.DistributedEvents;
using Volo.Abp.EntityFrameworkCore.PostgreSql;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.EventBus.RabbitMq;
using Volo.Abp.Identity;
using Volo.Abp.Identity.AspNetCore;
using Volo.Abp.Identity.EntityFrameworkCore;
using Volo.Abp.Emailing;
using Volo.Abp.Localization;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;
using Embarance.MultiTenancy;
using Volo.Abp.OpenIddict;
using Volo.Abp.OpenIddict.EntityFrameworkCore;
using Volo.Abp.PermissionManagement;
using Volo.Abp.PermissionManagement.EntityFrameworkCore;
using Volo.Abp.PermissionManagement.HttpApi;
using Volo.Abp.PermissionManagement.Identity;
using Volo.Abp.PermissionManagement.OpenIddict;
using Volo.Abp.SettingManagement.EntityFrameworkCore;
using Volo.Abp.Swashbuckle;
using Volo.Abp.TenantManagement;
using Volo.Abp.TenantManagement.EntityFrameworkCore;
using Volo.Abp.Timing;

namespace Embarance;

[DependsOn(
    typeof(EmbaranceApplicationModule),
    typeof(EmbaranceEntityFrameworkCoreModule),
    typeof(EmbaranceHttpApiModule),
    typeof(AbpAutofacModule),
    typeof(AbpAspNetCoreSerilogModule),
    typeof(AbpSwashbuckleModule),
    typeof(AbpEntityFrameworkCorePostgreSqlModule),
    typeof(AbpBlobStoringFileSystemModule),
    typeof(AbpEventBusRabbitMqModule),
    typeof(AbpAuditLoggingEntityFrameworkCoreModule),
    typeof(AbpAccountApplicationModule),
    typeof(AbpAccountHttpApiModule),
    typeof(AbpIdentityAspNetCoreModule),
    typeof(AbpIdentityEntityFrameworkCoreModule),
    typeof(AbpOpenIddictAspNetCoreModule),
    typeof(AbpOpenIddictEntityFrameworkCoreModule),
    // Platform and tenant administration: tenants, users, roles and permission grants.
    typeof(AbpIdentityApplicationModule),
    typeof(AbpIdentityHttpApiModule),
    typeof(AbpPermissionManagementApplicationModule),
    typeof(AbpPermissionManagementHttpApiModule),
    typeof(AbpPermissionManagementDomainIdentityModule),
    typeof(AbpPermissionManagementDomainOpenIddictModule),
    typeof(AbpPermissionManagementEntityFrameworkCoreModule),
    typeof(AbpSettingManagementEntityFrameworkCoreModule),
    typeof(AbpTenantManagementApplicationModule),
    typeof(AbpTenantManagementHttpApiModule),
    typeof(AbpTenantManagementEntityFrameworkCoreModule)
)]
public class EmbaranceHttpApiHostModule : AbpModule
{
    private const string ApplicationName = "Embarance";
    private const string LiveHealthPath = "/health";
    private const string ReadyHealthPath = "/health/ready";
    private const string ReadinessTag = "ready";

    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();

        PreConfigure<OpenIddictBuilder>(builder =>
        {
            builder.AddValidation(options =>
            {
                options.AddAudiences(AuthConstants.Audience);
                options.UseLocalServer();
                options.UseAspNetCore();
            });
        });

        PreConfigure<OpenIddictServerBuilder>(builder =>
        {
            builder.SetAccessTokenLifetime(TimeSpan.FromHours(1));
            builder.SetRefreshTokenLifetime(TimeSpan.FromDays(14));

            // Behind the reverse proxy the request URL is not the public one; tokens name the public address.
            var authority = configuration["AuthServer:Authority"];
            if (!string.IsNullOrWhiteSpace(authority))
            {
                builder.SetIssuer(new Uri(authority));
            }
        });

        // Development certificates live in the user's certificate store and are recreated with the container, which
        // would invalidate every issued token; outside local development a persisted certificate file is used.
        if (!configuration.GetValue<bool>("AuthServer:UseDevelopmentCertificate"))
        {
            var certificatePath = configuration["AuthServer:CertificatePath"]!;
            var passphrase = configuration["AuthServer:CertificatePassPhrase"]!;
            SigningCertificateFile.EnsureExists(certificatePath, passphrase);

            PreConfigure<AbpOpenIddictAspNetCoreOptions>(options => options.AddDevelopmentEncryptionAndSigningCertificate = false);
            PreConfigure<OpenIddictServerBuilder>(builder =>
                builder.AddProductionEncryptionAndSigningCertificate(certificatePath, passphrase));
        }
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();

        Configure<AbpClockOptions>(options => options.Kind = DateTimeKind.Utc);
        Configure<AbpMultiTenancyOptions>(options => options.IsEnabled = true);
        Configure<AbpTenantResolveOptions>(OrganizationMemberTenantResolveContributor.ReplaceCurrentUserContributor);
        Configure<AbpPermissionOptions>(options => options.ValueProviders.Add<PlatformVisitPermissionValueProvider>());
        Configure<AbpLocalizationOptions>(options =>
        {
            options.Languages.Add(new LanguageInfo("tr", "tr", "Türkçe"));
            options.Languages.Add(new LanguageInfo("en", "en", "English"));
        });

        // Larger pages are rejected instead of loading thousands of rows.
        LimitedResultRequestDto.MaxMaxResultCount = PagingConstants.MaxPageSize;

        ConfigureDatabase(context);
        ConfigureAuthentication(context, configuration);
        ConfigureForwardedHeaders(context, configuration);
        ConfigureDocumentStorage(configuration);
        ConfigureEventBus();
        ConfigureAuditing();
        ConfigureEmailing(context, configuration);
        ConfigureDataProtection(context, configuration);
        ConfigureSwagger(context);
        ConfigureCors(context, configuration);
        ConfigureHealthChecks(context);
        context.Services.AddEmbaranceRequestProtection(configuration);
        context.Services.AddEmbaranceTelemetry(configuration);
    }

    private static void ConfigureDatabase(ServiceConfigurationContext context)
    {
        context.Services.AddAbpDbContext<EmbaranceHttpApiHostDbContext>(options =>
            options.AddDefaultRepositories(includeAllEntities: true));

        context.Services.Configure<AbpDbContextOptions>(options => options.UseNpgsql(npgsql =>
            npgsql.MigrationsHistoryTable(DatabaseConstants.MigrationHistoryTable, DatabaseConstants.MigrationHistorySchema)));
    }

    private static void ConfigureAuthentication(ServiceConfigurationContext context, IConfiguration configuration)
    {
        context.Services.ForwardIdentityAuthenticationForBearer(OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme);

        // This host has no login page: an API caller without a valid token gets 401, a caller without permission 403,
        // instead of the Identity cookie's redirect to a page that does not exist.
        context.Services.ConfigureApplicationCookie(options =>
        {
            options.Events.OnRedirectToLogin = redirect =>
            {
                redirect.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = redirect =>
            {
                redirect.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });

        if (!configuration.GetValue<bool>("AuthServer:RequireHttpsMetadata"))
        {
            context.Services.Configure<OpenIddictServerAspNetCoreOptions>(options => options.DisableTransportSecurityRequirement = true);
        }
    }

    /// <summary>TLS ends at the reverse proxy; these headers give the API the original scheme and client address.</summary>
    private static void ConfigureForwardedHeaders(ServiceConfigurationContext context, IConfiguration configuration)
    {
        if (!configuration.GetValue<bool>("App:BehindReverseProxy"))
        {
            return;
        }

        context.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });
    }

    /// <summary>
    /// Documents live on the server's disk (a mounted volume), one file per version, never overwritten. The domain only
    /// sees ABP BlobStoring, so an S3-compatible store can replace this without touching business code.
    /// </summary>
    private void ConfigureDocumentStorage(IConfiguration configuration)
    {
        var basePath = configuration["DocumentStorage:BasePath"];
        if (string.IsNullOrWhiteSpace(basePath))
        {
            basePath = Path.Combine(AppContext.BaseDirectory, "data", "documents");
        }

        Configure<AbpBlobStoringOptions>(options =>
        {
            options.Containers.Configure<ClaimDocumentContainer>(container =>
                container.UseFileSystem(fileSystem => fileSystem.BasePath = basePath));
        });
    }

    /// <summary>
    /// Events are written to the outbox in the business transaction and sent to RabbitMQ afterwards, so a stored
    /// document is never left without its processing message. The inbox makes consumers idempotent.
    /// RabbitMQ itself is configured from the "RabbitMQ" section.
    /// </summary>
    private void ConfigureEventBus()
    {
        Configure<AbpDistributedEventBusOptions>(options =>
        {
            options.Outboxes.Configure(outbox => outbox.UseDbContext<EmbaranceHttpApiHostDbContext>());
            options.Inboxes.Configure(inbox => inbox.UseDbContext<EmbaranceHttpApiHostDbContext>());
        });
    }

    /// <summary>
    /// Requests and changes to claims and documents are kept in the audit_logs tables. Request bodies are not stored
    /// as such; ABP records action parameters, and the upload streams are not serialized.
    /// </summary>
    private void ConfigureAuditing()
    {
        Configure<AbpAuditingOptions>(options =>
        {
            options.ApplicationName = ApplicationName;
            // Reading a claim or opening a document is personal-data access and must leave a trace (spec: audit of
            // upload and access).
            options.IsEnabledForGetRequests = true;
            options.EntityHistorySelectors.Add(new NamedTypeSelector("EmbaranceClaims",
                type => type == typeof(ClaimFile) || type == typeof(ClaimDocument) || type == typeof(DocumentVersion)));
        });
        // These requests carry a password reset token (and the new password) in their body; an audit entry would keep
        // a working link in the database.
        Configure<AbpAspNetCoreAuditingOptions>(options =>
        {
            options.IgnoredUrls.Add("/api/account/verify-password-reset-token");
            options.IgnoredUrls.Add("/api/account/reset-password");
        });
    }

    /// <summary>
    /// Mail links lead to the web client (App:ClientUrl). Without an SMTP host (local development) mails are not sent;
    /// ABP's null sender logs them instead.
    /// </summary>
    private static void ConfigureEmailing(ServiceConfigurationContext context, IConfiguration configuration)
    {
        EmbaranceEmailing.Configure(context.Services, configuration["App:ClientUrl"]!);
        context.Services.Configure<MailSendLimitOptions>(configuration.GetSection("Mail"));
        if (string.IsNullOrWhiteSpace(configuration["Settings:Abp.Mailing.Smtp.Host"]))
        {
            context.Services.Replace(ServiceDescriptor.Singleton<IEmailSender, NullEmailSender>());
        }
    }

    private static void ConfigureDataProtection(ServiceConfigurationContext context, IConfiguration configuration)
    {
        var dataProtection = context.Services.AddDataProtection().SetApplicationName(ApplicationName);
        var keysPath = configuration["DataProtection:KeysPath"];
        if (!string.IsNullOrWhiteSpace(keysPath))
        {
            dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keysPath));
        }
    }

    private static void ConfigureSwagger(ServiceConfigurationContext context)
    {
        const string securitySchemeName = "oauth2";

        context.Services.AddAbpSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo { Title = "Embarance API", Version = "v1" });
            options.DocInclusionPredicate((_, description) => !description.RelativePath!.StartsWith("api/abp/"));
            options.CustomSchemaIds(type => type.FullName);

            options.AddSecurityDefinition(securitySchemeName, new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.OAuth2,
                Description = "Sign in with user name or e-mail and password (send the __tenant header for a tenant user).",
                Flows = new OpenApiOAuthFlows
                {
                    Password = new OpenApiOAuthFlow
                    {
                        TokenUrl = new Uri("/connect/token", UriKind.Relative),
                        Scopes = new Dictionary<string, string> { [AuthConstants.Scope] = "Embarance API" }
                    }
                }
            });
            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                { new OpenApiSecuritySchemeReference(securitySchemeName, document), [AuthConstants.Scope] }
            });

            foreach (var xmlFile in Directory.GetFiles(AppContext.BaseDirectory, "Embarance.*.xml"))
            {
                options.IncludeXmlComments(xmlFile, includeControllerXmlComments: true);
            }
        });
    }

    /// <summary>Exact origins only; the client sends a bearer header, so credentials stay disallowed.</summary>
    private static void ConfigureCors(ServiceConfigurationContext context, IConfiguration configuration)
    {
        context.Services.AddCors(options => options.AddDefaultPolicy(builder => builder
            .WithOrigins(configuration["App:CorsOrigins"]?
                .Split(",", StringSplitOptions.RemoveEmptyEntries)
                .Select(origin => origin.Trim().RemovePostFix("/"))
                .ToArray() ?? [])
            .WithAbpExposedHeaders()
            .AllowAnyHeader()
            .AllowAnyMethod()
            .SetPreflightMaxAge(TimeSpan.FromHours(2))));
    }

    /// <summary><c>/health</c>: the process and its database. <c>/health/ready</c>: also the document storage.</summary>
    private static void ConfigureHealthChecks(ServiceConfigurationContext context)
    {
        context.Services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>("database")
            .AddCheck<DocumentStorageHealthCheck>("document-storage", tags: [ReadinessTag]);
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        var app = context.GetApplicationBuilder();
        var env = context.GetEnvironment();
        var configuration = context.GetConfiguration();

        if (configuration.GetValue<bool>("App:BehindReverseProxy"))
        {
            app.UseForwardedHeaders();
        }

        // After the forwarded headers: the limits are per client address.
        app.UseEmbaranceRequestProtection();
        // Before routing and authentication: scrapers have no token; only internal addresses are answered.
        app.UseEmbaranceMetricsEndpoint();

        if (env.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }

        app.UseAbpRequestLocalization();
        app.UseCorrelationId();
        app.UseRouting();
        app.UseCors();
        app.UseAuthentication();
        app.UseAbpOpenIddictValidation();
        app.UseMultiTenancy();
        app.UseMiddleware<OrganizationMemberClaimsMiddleware>();
        app.UseUnitOfWork();
        app.UseDynamicClaims();
        app.UseAuthorization();

        // The API reference is a development aid; production does not advertise its surface.
        if (env.IsDevelopment())
        {
            app.UseSwagger();
            app.UseAbpSwaggerUI(options =>
            {
                options.SwaggerEndpoint("/swagger/v1/swagger.json", "Embarance API");
                options.OAuthClientId(configuration[AuthConstants.SwaggerClientIdKey] ?? AuthConstants.DefaultSwaggerClientId);
                options.OAuthScopes(AuthConstants.Scope, "offline_access");
            });
        }

        app.UseAuditing();
        app.UseAbpSerilogEnrichers();
        app.UseConfiguredEndpoints(endpoints =>
        {
            endpoints.MapHealthChecks(LiveHealthPath, new HealthCheckOptions
            {
                Predicate = registration => !registration.Tags.Contains(ReadinessTag)
            });
            endpoints.MapHealthChecks(ReadyHealthPath);
        });
    }
}
