using ASC.DataAccess;
using ASC.Solution.Services;
using ASC.Web.Configuration;
using ASC.Web.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ASC.Web.Services
{
    public static class DependencyInjection
    {
        // ================= CONFIG SERVICES =================
        public static IServiceCollection AddConfig(this IServiceCollection services, IConfiguration config)
        {
            // 🔹 Connection string
            var connectionString = config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(connectionString));

            // 🔹 AppSettings
            services.AddOptions();
            services.Configure<ApplicationSettings>(config.GetSection("AppSettings"));

            // 🔹 Authentication + Google
            services.AddAuthentication()
                .AddGoogle(options =>
                {
                    var googleSection = config.GetSection("Authentication:Google");

                    options.ClientId = googleSection["ClientId"];
                    options.ClientSecret = googleSection["ClientSecret"];
                });

            return services;
        }

        // ================= ADD DEPENDENCIES =================
        public static IServiceCollection AddMyDependencyGroup(this IServiceCollection services)
        {
            // 🔹 DbContext
            services.AddScoped<DbContext, ApplicationDbContext>();

            // 🔹 Identity
            services.AddIdentity<IdentityUser, IdentityRole>(options =>
            {
                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

            // 🔹 Services
            services.AddTransient<IEmailSender, AuthMessageSender>();
            services.AddTransient<ISmsSender, AuthMessageSender>();
            services.AddSingleton<IIdentitySeed, IdentitySeed>();
            services.AddScoped<IUnitOfWork, UnitOfWork>();

            // 🔹 Cache + Session
            services.AddDistributedMemoryCache();
            services.AddSession();
            services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
            services.AddSingleton<INavigationCacheOperations, NavigationCacheOperations>();

            // 🔹 MVC + Razor
            services.AddRazorPages();
            services.AddControllersWithViews();
            services.AddDatabaseDeveloperPageExceptionFilter();

            return services;
        }
    }
}