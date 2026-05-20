using Microsoft.AspNetCore.Mvc;
using SuporteZap.Application;
using SuporteZap.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// ==========================================
// 1. CONFIGURAÇÃO DOS SERVIÇOS (CONTAINER)
// ==========================================
builder.Services.AddOpenApi();

// Injeção de Dependência centralizada: Amarramos a Interface da Application com a implementação da Infra
builder.Services.AddHttpClient<IWhatsAppService, EvolutionWhatsAppService>();

// Configuração do CORS para o React
builder.Services.AddCors(options =>
{
    options.AddPolicy("ReactApp", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// ==========================================
// 2. CONFIGURAÇÃO DO PIPELINE DE REQUISIÇÕES
// ==========================================
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors("ReactApp");

// ==========================================
// 3. ROTAS DA API (MINIMAL APIs)
// ==========================================

// Rota para checar o status do WhatsApp (O React vai bater aqui)
app.MapGet("/api/whatsapp/status", async ([FromServices] IWhatsAppService whatsAppService) =>
{
    var instanceStatus = await whatsAppService.GetCurrentStatusAsync();

    // Mapeia o resultado do Domínio para o formato que o React espera
    var dto = new
    {
        instanceName = instanceStatus.InstanceName,
        status = instanceStatus.Status,
        isOnline = instanceStatus.IsOnline
    };

    return Results.Ok(dto);
})
.WithName("GetWhatsAppStatus");

app.Run();