using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using DiscussionBoard.Data;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using Serilog;
using Serilog.Formatting.Compact;
using DiscussionBoard.Authorization;
using Microsoft.AspNetCore.Authorization;
using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace DiscussionBoard
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Get the location of the Logs folder for SeriLog

            string logPath = Path.Combine(
                builder.Environment.ContentRootPath,
                "Logs",
                "discussionboard-.json");

            builder.Configuration["Serilog:WriteTo:1:Args:path"] = logPath;

            builder.Services.AddSerilog((services, configuration) =>
                configuration.ReadFrom.Configuration(builder.Configuration));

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

            builder.Services.AddScoped<ApplicationStatisticsService>();

            builder.Services.AddScoped<DiscussionThreadService>();

            builder.Services.AddScoped<PostService>();

            builder.Services.AddScoped<IUserProfileService, UserProfileService>();

            builder.Services.AddScoped<IApplicationAuthorizationService, ApplicationAuthorizationService>();

            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy(
                    ApplicationAuthorizationPolicies.IsOwnerOrAdmin,
                    policy => policy.Requirements.Add(new IsOwnerOrAdminRequirement())
                );
            });

            builder.Services.AddScoped<IAuthorizationHandler, IsOwnerOrAdminHandler>();

            var knownProxy = builder.Configuration["KnownProxy"];
            if (!string.IsNullOrWhiteSpace(knownProxy))
            {
                builder.Services.Configure<ForwardedHeadersOptions>(options =>
                {
                    options.ForwardedHeaders =
                        ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                    options.KnownProxies.Add(IPAddress.Parse(knownProxy));
                    options.ForwardLimit = 1;
                });
            }

            var app = builder.Build();

            app.Use(async (context, next) =>
            {
                context.Response.Headers["X-Content-Type-Options"] = "nosniff";

                context.Response.Headers["Content-Security-Policy"] =
                    "default-src 'self'; " +
                    "script-src 'self'; " +
                    "style-src 'self'; " +
                    "img-src 'self' data:; " +
                    "font-src 'self'; " +
                    "object-src 'none'; " +
                    "frame-ancestors 'none'; " +
                    "base-uri 'self'; " +
                    "form-action 'self';";

                await next();
            });

            app.UseForwardedHeaders();

            if (app.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
            {
                await using var scope = app.Services.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                await db.Database.MigrateAsync();
                await FirstAdminInitializer.InitializeAsync(scope.ServiceProvider, app.Configuration);
            }


            if (app.Environment.IsDevelopment())
            {
                using var scope = app.Services.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                if (!db.Database.GetPendingMigrations().Any() && !db.Forums.Any())
                {
                    DevelopmentSeedService.SeedAsync(app.Services)
                        .GetAwaiter().GetResult();
                }
            }


            var localHttpOnly = app.Configuration.GetValue<bool>("LocalHttpOnly");

            if (app.Environment.IsDevelopment())
            {
                app.UseMigrationsEndPoint();
            }
            else
            {
                app.UseExceptionHandler("/Error");

                if (!localHttpOnly)
                {
                    app.UseHsts();
                }
            }

            if (!localHttpOnly)
            {
                app.UseHttpsRedirection();
            }

            app.Use(async (context, next) =>
            {
                context.Response.Headers["X-Frame-Options"] = "DENY";
                await next();
            });

            app.UseRouting();


            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();

            app.MapRazorPages()
                .WithStaticAssets();

            app.Run();
        }
    }
}
