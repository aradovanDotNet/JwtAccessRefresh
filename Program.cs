using System.Text;
using JwtAccessRefresh.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// ──────────────────────────────────────────────
// 1. Register application services
// ──────────────────────────────────────────────
builder.Services.AddSingleton<UserService>();           // in-memory user store
builder.Services.AddSingleton<RefreshTokenService>();   // in-memory refresh token store
builder.Services.AddSingleton<JwtService>();            // JWT generation & validation

// ──────────────────────────────────────────────
// 2. Configure JWT authentication middleware
//    Mirrors Spring's SecurityConfiguration +
//    JwtAuthFilter pipeline.
// ──────────────────────────────────────────────
var jwtConfig = builder.Configuration.GetSection("Jwt");
var secret     = jwtConfig["Secret"]!;
var issuer     = jwtConfig["Issuer"]!;
var audience   = jwtConfig["Audience"]!;

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme    = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = false;   // set to true in production
        options.SaveToken            = true;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey         = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
            ValidateIssuer           = true,
            ValidIssuer              = issuer,
            ValidateAudience         = true,
            ValidAudience            = audience,
            ValidateLifetime         = true,
            ClockSkew                = TimeSpan.Zero    // no leeway — token expires exactly on time
        };

        // Friendly error messages when the token is missing or invalid
        options.Events = new JwtBearerEvents
        {
            OnChallenge = context =>
            {
                context.HandleResponse();
                context.Response.StatusCode  = 401;
                context.Response.ContentType = "application/json";
                return context.Response.WriteAsync(
                    "{\"message\":\"Unauthorized — provide a valid Bearer access token.\"}");
            },
            OnForbidden = context =>
            {
                context.Response.StatusCode  = 403;
                context.Response.ContentType = "application/json";
                return context.Response.WriteAsync(
                    "{\"message\":\"Forbidden — you do not have permission.\"}");
            }
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddControllers();

// ──────────────────────────────────────────────
// 3. CORS — allow Angular dev server (port 4200)
//    Same origin as Spring's @CrossOrigin config
// ──────────────────────────────────────────────
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularDev", policy =>
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod());
});

var app = builder.Build();

// ──────────────────────────────────────────────
// 4. Middleware pipeline
//    Order matters: CORS → Auth → Authz → Controllers
// ──────────────────────────────────────────────
app.UseCors("AllowAngularDev");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Print startup info
Console.WriteLine("=======================================================");
Console.WriteLine("  JWT Access + Refresh Token Demo (.NET 9)");
Console.WriteLine("=======================================================");
Console.WriteLine("  Endpoints:");
Console.WriteLine("    POST /auth/api/v1/login         (public)");
Console.WriteLine("    POST /auth/api/v1/refreshToken  (public)");
Console.WriteLine("    POST /auth/api/v1/logout        (requires access token)");
Console.WriteLine("    GET  /bugtracking               (requires access token)");
Console.WriteLine("    GET  /bugtracking/{id}          (requires access token)");
Console.WriteLine("    POST /bugtracking               (requires access token)");
Console.WriteLine("    PUT  /bugtracking/{id}          (requires access token)");
Console.WriteLine("    DELETE /bugtracking/{id}        (requires access token)");
Console.WriteLine();
Console.WriteLine("  Test users:");
Console.WriteLine("    admin / admin123  (roles: ADMIN, USER)");
Console.WriteLine("    user  / user123   (roles: USER)");
Console.WriteLine("=======================================================");

app.Run();
