using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SuporteZap.Application;
using SuporteZap.Domain;
using SuporteZap.Infrastructure;
using SuporteZap.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

// ==========================================
// 1. CONFIGURAÇÃO DOS SERVIÇOS (CONTAINER)
// ==========================================
builder.Services.AddOpenApi();

// Injeção do Banco de Dados SQLite
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite("Data Source=suportezap.db"));

// Injeção de Dependência da Evolution API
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

// Variável global ou constante para garantir que todo o projeto use a mesma instância
const string NomeInstanciaZap = "gustavo"; 

// Rota antiga do monitor de status do WhatsApp
app.MapGet("/api/whatsapp/status", async ([FromServices] IWhatsAppService whatsAppService) =>
{
    var instanceStatus = await whatsAppService.GetCurrentStatusAsync();
    return Results.Ok(new
    {
        instanceName = instanceStatus.InstanceName,
        status = instanceStatus.Status,
        isOnline = instanceStatus.IsOnline
    });
})
.WithName("GetWhatsAppStatus");

// BUSCAR CHATS DIRETAMENTE DA EVOLUTION API
app.MapGet("/api/whatsapp/chats", async ([FromServices] IWhatsAppService whatsAppService) =>
{
    try
    {
        var jsonResult = await whatsAppService.GetChatsAsync(NomeInstanciaZap);
        
        // Retorna com status 200 garantindo o cabeçalho de aplicação JSON
        return Results.Content(jsonResult, "application/json");
    }
    catch (Exception ex)
    {
        return Results.Problem($"Erro interno no Servidor C#: {ex.Message}");
    }
})
.WithName("GetChats");

// ENVIAR MENSAGEM VIA EVOLUTION API
app.MapPost("/api/whatsapp/chats/send", async ([FromBody] SendMessageRequest request, [FromServices] IWhatsAppService whatsAppService) =>
{
    var sucesso = await whatsAppService.SendTextMessageAsync(NomeInstanciaZap, request.ToJid, request.Text);
    
    if (!sucesso)
        return Results.BadRequest(new { message = "Falha ao enviar mensagem via Evolution API." });
        
    return Results.Ok(new { message = "Mensagem enviada com sucesso!" });
})
.WithName("SendMessage");

// BUSCAR MENSAGENS DIRETAMENTE DA EVOLUTION API (Histórico corrigido para repassar os parâmetros)
app.MapGet("/api/whatsapp/chats/{contactJid}/messages", async (string contactJid, [FromServices] IWhatsAppService whatsAppService) =>
{
    // O contactJid chega do React (ex: 5511999999999@s.whatsapp.net) e é repassado ao serviço
    var jsonResult = await whatsAppService.GetChatMessagesAsync(NomeInstanciaZap, contactJid);
    return Results.Content(jsonResult, "application/json");
})
.WithName("GetChatMessages");

app.Run();

// Modelo de dados de entrada para o Login/Cadastro
public record RegisterRequest(string Name, string Email, string Password);
public record LoginRequest(string Email, string Password);
public record SendMessageRequest(string ToJid, string Text);