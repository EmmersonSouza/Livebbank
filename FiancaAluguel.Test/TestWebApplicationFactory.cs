using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Collections.Generic;
using Xunit;
using Livebbank.API.Controllers;


namespace FiancaAluguel.Test;

public class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((context, config) =>
        {
            // Usa as mesmas configurações de produção para garantir compatibilidade
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JwtSettings:SecretKey"] = "Livebbank_Super_Secret_Key_2024_For_JWT_Authentication_At_Least_32_Characters_Long",
                ["JwtSettings:Issuer"] = "Livebbank.API",
                ["JwtSettings:Audience"] = "Livebbank.Clients",
                ["JwtSettings:ExpirationMinutes"] = "60",
                ["ConnectionStrings:DefaultConnection"] = "Host=localhost;Database=test_db;Username=test;Password=test"
            }!);
        });

        builder.UseEnvironment("Testing");
    }
}
