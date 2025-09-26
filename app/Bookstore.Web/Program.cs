
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Http;
using System.Data.Entity;
using Newtonsoft.Json;

namespace Bookstore.Web
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add configuration settings from Web.config
            builder.Configuration.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);
            builder.Configuration.AddEnvironmentVariables();

            // Add connection string from Web.config
            var connectionString = builder.Configuration.GetConnectionString("BookstoreDatabaseConnection") ??
                "Server=(localdb)\\MSSQLLocalDB;Initial Catalog=BookStoreClassic;MultipleActiveResultSets=true;Integrated Security=SSPI;";

            // Add app settings from Web.config
            builder.Configuration["ClientValidationEnabled"] = "true";
            builder.Configuration["Environment"] = builder.Configuration["Environment"] ?? "Development";
            builder.Configuration["Services/Authentication"] = builder.Configuration["Services/Authentication"] ?? "local";
            builder.Configuration["Services/Database"] = builder.Configuration["Services/Database"] ?? "local";
            builder.Configuration["Services/FileService"] = builder.Configuration["Services/FileService"] ?? "local";
            builder.Configuration["Services/ImageValidationService"] = builder.Configuration["Services/ImageValidationService"] ?? "local";
            builder.Configuration["Services/LoggingService"] = builder.Configuration["Services/LoggingService"] ?? "local";

            // Add services to the container
            builder.Services.AddControllersWithViews()
                .AddNewtonsoftJson(options => {
                    options.SerializerSettings.ReferenceLoopHandling = ReferenceLoopHandling.Ignore;
                });
            builder.Services.AddRazorPages();

            // Add areas support
            builder.Services.AddMvc()
                .AddMvcOptions(options => {
                    // Configure MVC options if needed
                });

            // Add session if needed
            builder.Services.AddDistributedMemoryCache();
            builder.Services.AddSession(options => {
                options.IdleTimeout = TimeSpan.FromMinutes(20);
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
            });

            // Configure logging
            builder.Logging.ClearProviders();
            builder.Logging.AddConsole();
            builder.Logging.AddDebug();

            // Register EntityFramework 6
            Database.DefaultConnectionFactory = new System.Data.Entity.Infrastructure.LocalDbConnectionFactory("mssqllocaldb");

            var app = builder.Build();

            // Configure the HTTP request pipeline
            if (app.Environment.IsDevelopment() || app.Configuration["Environment"] == "Development")
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            // Global error handling
            app.UseExceptionHandler(errorApp => {
                errorApp.Run(async context => {
                    var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
                    var exceptionHandlerPathFeature = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerPathFeature>();
                    var exception = exceptionHandlerPathFeature?.Error;

                    logger.LogError(exception, "Unhandled exception");

                    context.Response.StatusCode = 500;
                    await context.Response.WriteAsync("An unexpected error occurred.");
                });
            });

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            // Configure routing
            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();
            app.UseSession();

            app.UseEndpoints(endpoints =>
            {
                // Register routes (equivalent to RouteConfig.RegisterRoutes)
                endpoints.MapControllerRoute(
                    name: "default",
                    pattern: "{controller=Home}/{action=Index}/{id?}");

                // Register areas (equivalent to AreaRegistration.RegisterAllAreas)
                endpoints.MapControllerRoute(
                    name: "areas",
                    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

                endpoints.MapRazorPages();
            });

            app.Run();
        }
    }
}
