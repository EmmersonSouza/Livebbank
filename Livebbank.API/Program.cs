using System.Text;
using FiancaAluguel.DataAccess;
using FiancaAluguel.Repository;
using FiancaAluguel.Service;
using Livebbank.API.Configuration;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using FiancaAluguel.Models.Models.Scoring;
using FiancaAluguel.Service;


var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

// Configure PostgreSQL
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Configure JWT Settings
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection(JwtSettings.SectionName));

// Configure Assertiva Settings
builder.Services.Configure<AssertivaSettings>(builder.Configuration.GetSection("Assertiva"));

// Configure Clicksign Settings
builder.Services.Configure<ClicksignSettings>(builder.Configuration.GetSection("Clicksign"));

// Configure JWT Authentication
var jwtSettings = builder.Configuration.GetSection(JwtSettings.SectionName);
var secretKey = jwtSettings["SecretKey"] ?? throw new InvalidOperationException("JWT SecretKey not configured");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.ASCII.GetBytes(secretKey)),
            ValidateIssuer = true,
            ValidIssuer = jwtSettings["Issuer"],
            ValidateAudience = true,
            ValidAudience = jwtSettings["Audience"],
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });

// Register Repository Pattern & Unit of Work
builder.Services.AddScoped<IRealStateAgencyRepository, RealStateAgencyRepository>();
builder.Services.AddScoped<IClientRepository, ClientRepository>();
builder.Services.AddScoped<IAnaliseScoreRepository, AnaliseScoreRepository>();
builder.Services.AddScoped<IPlanoFiancaRepository, PlanoFiancaRepository>();
builder.Services.AddScoped<IRepository<Requisitante>, Repository<Requisitante>>();
builder.Services.AddScoped<IRepository<DadosComplementaresImovel>, Repository<DadosComplementaresImovel>>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

// Register Services
builder.Services.AddScoped<IRealStateAgencyService, RealStateAgencyService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IClientService, ClientService>();
builder.Services.AddScoped<IAssertivaService, AssertivaService>();
builder.Services.AddScoped<IScoringService, ScoringService>();
builder.Services.AddScoped<IClicksignService, ClicksignService>();

// Register HttpClient for Assertiva API
builder.Services.AddHttpClient<IAssertivaService, AssertivaService>((sp, client) =>
{
    var settings = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<AssertivaSettings>>().Value;
    var baseUrl = settings.ApiBaseUrl ?? "https://api.assertivasolucoes.com.br";
    client.BaseAddress = new Uri(baseUrl);
    client.DefaultRequestHeaders.Add("Accept", "application/json");
});

// HttpClient for Clicksign
builder.Services.AddHttpClient<IClicksignService, ClicksignService>((sp, client) =>
{
    var settings = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<ClicksignSettings>>().Value;
    var baseUrl = settings.BaseUrl ?? "https://sandbox.clicksign.com";
    client.BaseAddress = new Uri(baseUrl);
    client.DefaultRequestHeaders.Add("Accept", "application/vnd.api+json");
});

builder.Services.AddControllers();

// Add Health Checks
builder.Services.AddHealthChecks()
    .AddNpgSql(builder.Configuration.GetConnectionString("DefaultConnection") ?? "");

// Configure Swagger/OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Livebbank API",
        Version = "v1.0",
        Description = "API SaaS Multi-Tenant para gerenciamento de imobiliárias e análise de crédito para fiança de aluguel",
        Contact = new Microsoft.OpenApi.Models.OpenApiContact
        {
            Name = "Livebbank Support",
            Email = "support@livebbank.com"
        }
    });

    // Include XML comments
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }

    // Add JWT Authentication to Swagger
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Enter 'Bearer' [space] and then your token in the text input below.\n\nExample: \"Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...\"",
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });

    // Group endpoints by tags
    options.TagActionsBy(api => new[] { api.GroupName ?? api.ActionDescriptor.RouteValues["controller"] ?? "Default" });
    options.DocInclusionPredicate((name, api) => true);
});

var app = builder.Build();

// Configure the HTTP request pipeline.
// Enable Swagger in all environments (can be restricted via configuration)
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Livebbank API v1");
    options.RoutePrefix = "swagger";
    options.DocumentTitle = "Livebbank API Documentation";
    options.DocExpansion(Swashbuckle.AspNetCore.SwaggerUI.DocExpansion.None);
    options.DisplayRequestDuration();
    options.EnableDeepLinking();
    options.EnableFilter();
    options.ShowExtensions();
});

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

// Map Health Checks
app.MapHealthChecks("/health");
app.MapHealthChecks("/health/ready");
app.MapHealthChecks("/health/live");

app.MapControllers();

app.Run();

// Make Program accessible to tests
public partial class Program { }
