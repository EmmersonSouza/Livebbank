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
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// Make Program accessible to tests
public partial class Program { }
