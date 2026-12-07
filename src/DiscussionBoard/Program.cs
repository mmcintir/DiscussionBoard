using DiscussionBoard.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using DiscussionBoard.Data;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using Microsoft.AspNetCore.Authorization;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;
using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace DiscussionBoard
{
    public class Program
    {
        public async static Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Get the location of the Logs folder for SeriLog
            string logPath = Path.Combine(builder.Environment.ContentRootPath, "Logs",  "discussionboard-.json");

            builder.Services.AddSerilog((services, configuration) => configuration
                .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
                .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
                .WriteTo.Console()
                .WriteTo.Async(a=> a.File(
                    new RenderedCompactJsonFormatter(),
                    logPath,
                    rollingInterval: RollingInterval.Day,
                    shared: true))
            );

            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ??
                                   throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlite(connectionString));

            builder.Services.AddDatabaseDeveloperPageExceptionFilter();

            builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
                    options.SignIn.RequireConfirmedAccount = !builder.Environment.IsDevelopment())
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>();
            builder.Services.AddRazorPages(options =>
            {
                options.Conventions.AuthorizeFolder("/Forums");
                options.Conventions.AuthorizeFolder("/Discussions");
                options.Conventions.AuthorizePage("/MyProfile");
            });

            builder.Services.AddSingleton<ILogReader, JsonLogReader>();
            builder.Services.AddScoped<ForumService>();
            builder.Services.AddScoped<DiscussionThreadService>();
            builder.Services.AddScoped<PostService>();
            builder.Services.AddScoped<IUserProfileService, UserProfileService>();
            builder.Services.AddScoped<IApplicationAuthorizationService,  ApplicationAuthorizationService>();

            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy(ApplicationAuthorizationPolicies.IsOwnerOrAdmin, policy =>
                    policy.AddRequirements(new IsOwnerOrAdminRequirement()));
            });

            builder.Services.AddScoped<IAuthorizationHandler, IsOwnerOrAdminHandler>();

            string knownProxy = builder.Configuration.GetValue<string?>("KnownProxy") ?? "172.30.50.10";

            builder.Services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders =
                    ForwardedHeaders.XForwardedFor |
                    ForwardedHeaders.XForwardedProto;
                options.KnownProxies.Add(IPAddress.Parse(knownProxy));
                options.ForwardLimit = 1;
            });


            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseMigrationsEndPoint();
                // await DevelopmentSeedService.SeedAsync(app.Services);
            }
            else
            {
                app.UseExceptionHandler("/Error");
            }

            app.UseForwardedHeaders();

            app.UseCsp(options => options
                .DefaultSources(s => s.Self())
                .ScriptSources(s => s.Self())
                .StyleSources(s => s.Self())
                .ImageSources(s => s.Self().CustomSources("data:"))
                .ObjectSources(s => s.None())
                .FrameAncestors(s => s.None())
                .FormActions(s => s.Self())
            );

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();

            app.MapRazorPages()
                .WithStaticAssets();

            if (args.Contains("--bootstrap-admin", StringComparer.Ordinal))
            {
                if (!app.Environment.IsDevelopment())
                {
                    throw new InvalidOperationException("This bootstrap tool is Development-only.");
                }
                await AdminBootstrapper.BootstrapAsync(
                    app.Services,
                    app.Configuration["BootstrapAdmin:Email"]
                );
                return;
            }
            using (var scope = app.Services.CreateScope())
            {
                try
                {
                    var db = scope.ServiceProvider
                        .GetRequiredService<ApplicationDbContext>();
                    db.Database.Migrate();
                    app.Logger.LogInformation("Database migrations applied");
                }
                catch (Exception ex)
                {
                    app.Logger.LogCritical(ex, "Database migration failed");
                    throw;
                }

                try
                {
                    var roles = scope.ServiceProvider
                        .GetRequiredService<RoleManager<IdentityRole>>();
                    if (!roles.RoleExistsAsync(ApplicationRoles.Admin)
                            .GetAwaiter().GetResult())
                    {
                        var result = roles.CreateAsync(
                                new IdentityRole(ApplicationRoles.Admin))
                            .GetAwaiter().GetResult();
                        if (!result.Succeeded)
                            throw new InvalidOperationException(
                                "Unable to create Admin role");
                    }
                }
                catch (Exception ex)
                {
                    app.Logger.LogCritical(ex, "Role initialization failed");
                    throw;
                }
                try
                {
                    var email = app.Configuration["AdminAccount:Email"];
                    var password = app.Configuration["AdminAccount:Password"];
                    if (email is not null || password is not null)
                    {
                        if (string.IsNullOrWhiteSpace(email) ||
                            string.IsNullOrWhiteSpace(password) ||
                            !new System.ComponentModel.DataAnnotations
                                .EmailAddressAttribute().IsValid(email))
                            throw new InvalidOperationException(
                                "Invalid administrator configuration");

                        var users = scope.ServiceProvider
                            .GetRequiredService<UserManager<ApplicationUser>>();
                        var admin = users.FindByEmailAsync(email)
                            .GetAwaiter().GetResult();
                        if (admin is null)
                        {
                            admin = new ApplicationUser
                            {
                                UserName = email,
                                Email = email,
                                EmailConfirmed = true
                            };
                            var created = users.CreateAsync(admin, password)
                                .GetAwaiter().GetResult();
                            if (!created.Succeeded)
                                throw new InvalidOperationException(
                                    "Administrator creation failed");
                            var assigned = users.AddToRoleAsync(admin,
                                ApplicationRoles.Admin).GetAwaiter().GetResult();
                            if (!assigned.Succeeded)
                            {
                                var removed = users.DeleteAsync(admin)
                                    .GetAwaiter().GetResult();
                                if (!removed.Succeeded)
                                    throw new InvalidOperationException(
                                        "Administrator cleanup failed; seek help");
                                throw new InvalidOperationException(
                                    "Administrator role assignment failed");
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    app.Logger.LogCritical(ex, "Administrator seeding failed");
                    throw;
                }

            }

            app.Run();
        }
    }
}
