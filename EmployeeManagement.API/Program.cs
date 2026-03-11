using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using EmployeeManagement.API.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

// Add controllers
builder.Services.AddControllers();

// Database
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ================= OKTA AUTHENTICATION =================
JwtSecurityTokenHandler.DefaultInboundClaimTypeMap.Clear();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = "https://trial-7670269.okta.com/oauth2/default";
        options.Audience = "api://default";
        // options.TokenValidationParameters.RoleClaimType = "groups";
        options.RequireHttpsMetadata = true; // Always true when using HTTPS

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = "https://trial-7670269.okta.com/oauth2/default",

            ValidateAudience = true,
            ValidAudience = "api://default",

            ValidateLifetime = true,
            RoleClaimType = "groups"
            // RoleClaimType = "roles"
        };

        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = context =>
            {
                Console.WriteLine("Authentication Failed: " + context.Exception);
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

// ================= SWAGGER CONFIGURATION =================

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Employee API",
        Version = "v1"
    });

    options.AddSecurityDefinition("oauth2", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.OAuth2,
        Flows = new OpenApiOAuthFlows
        {
            AuthorizationCode = new OpenApiOAuthFlow
            {
                AuthorizationUrl = new Uri("https://trial-7670269.okta.com/oauth2/default/v1/authorize"),
                TokenUrl = new Uri("https://trial-7670269.okta.com/oauth2/default/v1/token"),
                Scopes = new Dictionary<string, string>
                {
                    { "openid", "OpenID" },
                    { "profile", "Profile" },
                    { "email", "Email" },
                    { "api.read", "Read access to API" },
                    { "api://default", "Access API" }
                }
            }
        }
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "oauth2"
                }
            },
            new[] { "openid", "profile", "email" , "api.read", "api://default"}
        }
    });
});
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll",
        policy =>
        {
            policy.AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowAnyOrigin();
        });
});

var app = builder.Build();

// ================= SWAGGER UI =================

if (app.Environment.IsDevelopment())
{
    
    app.UseSwagger();

    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Employee API V1");

        // SPA Client ID from Okta
        c.OAuthClientId("0oa10my80r45peYUS698");

        c.OAuthAppName("EmployeeManagementApp");
        c.OAuthUsePkce();

        // Optional but helpful if port issues occur
        c.OAuth2RedirectUrl("https://localhost:7000/swagger/oauth2-redirect.html");
    });
}
app.UseCors("AllowAll");

app.UseHttpsRedirection();

app.UseAuthentication();

// 🔎 DEBUG: Print all user claims
app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true)
    {
        Console.WriteLine("---- USER CLAIMS ----");
        foreach (var claim in context.User.Claims)
        {
            Console.WriteLine($"{claim.Type} : {claim.Value}");
        }
        Console.WriteLine("---------------------");
    }

    await next();
});

app.UseAuthorization();

app.MapControllers();

app.Run();