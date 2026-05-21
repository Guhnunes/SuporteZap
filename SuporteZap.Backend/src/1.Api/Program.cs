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


// 🔥 ROTA NOVA: CADASTRO DE USUÁRIO (REGISTER)
app.MapPost("/api/auth/register", async ([FromBody] RegisterRequest request, [FromServices] ApplicationDbContext db) =>
{
    // 1. Valida se o usuário já existe
    var userExists = await db.Users.AnyAsync(u => u.Email == request.Email.ToLower().Trim());
    if (userExists)
    {
        return Results.BadRequest(new { message = "Este e-mail já está cadastrado." });
    }

    // 2. Criptografa a senha usando BCrypt
    string passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

    // 3. Cria a entidade do Domínio e salva no banco
    var newUser = new User(request.Name, request.Email, passwordHash);
    db.Users.Add(newUser);
    await db.SaveChangesAsync();

    return Results.Ok(new { message = "Usuário criado com sucesso!" });
});


// 🔥 ROTA NOVA: LOGIN DE USUÁRIO (AUTENTICAÇÃO)
app.MapPost("/api/auth/login", async ([FromBody] LoginRequest request, [FromServices] ApplicationDbContext db) =>
{
    // 1. Busca o usuário pelo e-mail
    var user = await db.Users.FirstOrDefaultAsync(u => u.Email == request.Email.ToLower().Trim());
    if (user == null)
    {
        return Results.BadRequest(new { message = "E-mail ou senha incorretos." });
    }

    // 2. Verifica se a senha bate com o Hash criptografado no banco
    bool isPasswordValid = BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash);
    if (!isPasswordValid)
    {
        return Results.BadRequest(new { message = "E-mail ou senha incorretos." });
    }

    // 3. Login com sucesso (depois podemos gerar um Token JWT aqui)
    return Results.Ok(new { 
        message = "Login realizado com sucesso!", 
        user = new { id = user.Id, email = user.Email, name = user.Name, isActive = user.IsActive, isAdmin = user.IsAdmin } 
    });
});

app.Run();

// Modelo de dados de entrada para o Login/Cadastro
public record RegisterRequest(string Name, string Email, string Password);
public record LoginRequest(string Email, string Password);