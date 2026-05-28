using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BCrypt.Net;
using SuporteZap.Application;
using SuporteZap.Domain;
using SuporteZap.Infrastructure;
using SuporteZap.Infrastructure.Data;
using System.Text.Json;
using System.Text;
using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;

var builder = WebApplication.CreateBuilder(args);

// ========================================================
// 1. CONFIGURAÇÃO DOS SERVIÇOS (CONTAINER)
// ========================================================
builder.Services.AddOpenApi();

// Injeção do Banco de Dados SQLite
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite("Data Source=suportezap.db"));

builder.Services.AddHttpClient();
builder.Services.AddSignalR();

// Configuração do CORS para o React
// ========================================================
// CONFIGURAÇÃO REFORÇADA DO CORS PARA SIGNALR + REACT
// ========================================================
builder.Services.AddCors(options =>
{
    options.AddPolicy("ReactApp", policy =>
    {
        string reactUrl = builder.Configuration["EvolutionApi:ReactUrl"] ?? "http://localhost:5173";
        policy.WithOrigins(reactUrl, "http://127.0.0.1:5173")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

var app = builder.Build();


// 🟢 CORREÇÃO DO ERRO CS0106: Removido 'static readonly' para compilar perfeitamente no escopo Top-Level
var cacheTokens = new ConcurrentDictionary<string, string>();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    //dbContext.Database.EnsureDeleted();
    dbContext.Database.EnsureCreated(); 
}

// ========================================================
// 2. CONFIGURAÇÃO DO PIPELINE DE REQUISIÇÕES
// ========================================================
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors("ReactApp");
app.MapHub<ChatHub>("/chatHub");

// ========================================================
// ROTA PARA LISTAR TODAS AS INSTÂNCIAS
// ========================================================
app.MapGet("/api/whatsapp/instances", async (HttpClient httpClient, IConfiguration configuration) =>
{
    try
    {
        string apiUrl = configuration["EvolutionApi:BaseUrl"] ?? "http://localhost:8080";
        string globalApiKey = configuration["EvolutionApi:GlobalApiKey"] ?? "MinhaSenhaSuperSegura123";

        // Busca a lista completa na Evolution GO usando a chave mestra
        var request = new HttpRequestMessage(HttpMethod.Get, $"{apiUrl}/instance/all");
        request.Headers.Add("apikey", globalApiKey);
        request.Headers.Add("Authorization", $"Bearer {globalApiKey}");

        var response = await httpClient.SendAsync(request);
        var content = await response.Content.ReadAsStringAsync();

        return Results.Content(content, "application/json", statusCode: (int)response.StatusCode);
    }
    catch (Exception ex)
    {
        return Results.Problem($"Erro ao listar instâncias no backend C#: {ex.Message}");
    }
});

// ========================================================
// PASSO DE CRIAÇÃO / AUTENTICAÇÃO DE INSTÂNCIAS
// ========================================================
app.MapPost("/api/whatsapp/instances", async (CreateInstancePayload payload, HttpClient httpClient, IConfiguration configuration) =>
{
    try
    {
        string apiUrl = configuration["EvolutionApi:BaseUrl"] ?? "http://localhost:8080";
        string globalApiKey = configuration["EvolutionApi:GlobalApiKey"] ?? "MinhaSenhaSuperSegura123";
        string instanceToken = "";

        // PASSO 1: Tentar criar a Instância (POST /instance/create)
        var createRequest = new HttpRequestMessage(HttpMethod.Post, $"{apiUrl}/instance/create");
        createRequest.Headers.Add("apikey", globalApiKey);
        createRequest.Headers.Add("Authorization", $"Bearer {globalApiKey}");
        
        var jsonBody = JsonSerializer.Serialize(new { 
            name = payload.InstanceName,
            instanceId = Guid.NewGuid().ToString(),
            token = Guid.NewGuid().ToString("N")
        });
        createRequest.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

        var createResponse = await httpClient.SendAsync(createRequest);
        var createContent = await createResponse.Content.ReadAsStringAsync();

        Console.WriteLine($"\n[1. CRIACAO] Status: {createResponse.StatusCode} | Retorno: {createContent}");

        if (createResponse.IsSuccessStatusCode)
        {
            using var doc = JsonDocument.Parse(createContent);
            if (doc.RootElement.TryGetProperty("data", out var dataProp) && 
                dataProp.TryGetProperty("token", out var tokenProp))
            {
                instanceToken = tokenProp.GetString() ?? "";
                Console.WriteLine($"🔑 Token capturado com sucesso: {instanceToken}");
            }
        }
        else
        {
            if (!createContent.Contains("exist", StringComparison.OrdinalIgnoreCase))
            {
                return Results.Text($"Erro ao criar instância: {createContent}", statusCode: (int)createResponse.StatusCode);
            }
        }
        
        // PASSO 2: Se já existir (400), busca o Token específico
        if (string.IsNullOrEmpty(instanceToken))
        {
            var getRequest = new HttpRequestMessage(HttpMethod.Get, $"{apiUrl}/instance/get/{payload.InstanceName}");
            getRequest.Headers.Add("apikey", globalApiKey);
            getRequest.Headers.Add("Authorization", $"Bearer {globalApiKey}");

            var getResponse = await httpClient.SendAsync(getRequest);
            var getContent = await getResponse.Content.ReadAsStringAsync();

            Console.WriteLine($"[2. BUSCA TOKEN] Status: {getResponse.StatusCode} | Retorno: {getContent}");

            if (getResponse.IsSuccessStatusCode)
            {
                using var doc = JsonDocument.Parse(getContent);
                if (doc.RootElement.TryGetProperty("instance", out var instProp) && 
                    instProp.TryGetProperty("token", out var tokenProp))
                {
                    instanceToken = tokenProp.GetString() ?? "";
                }
            }
        }

        if (string.IsNullOrEmpty(instanceToken)) instanceToken = globalApiKey;

        // Alimentamos o cache manualmente aqui também para garantir agilidade
        cacheTokens[payload.InstanceName] = instanceToken;

        // PASSO 3: Buscar o QR Code
        var qrRequest = new HttpRequestMessage(HttpMethod.Get, $"{apiUrl}/instance/qr");
        qrRequest.Headers.Add("apikey", instanceToken);
        qrRequest.Headers.Add("Authorization", $"Bearer {instanceToken}");
        qrRequest.Headers.Add("instance", payload.InstanceName);

        var qrResponse = await httpClient.SendAsync(qrRequest);
        var qrContent = await qrResponse.Content.ReadAsStringAsync();

        Console.WriteLine($"[3. QR CODE] Status: {qrResponse.StatusCode} | Retorno: {qrContent}\n");

        return Results.Content(qrContent, "application/json", statusCode: (int)qrResponse.StatusCode);
    }
    catch (Exception ex)
    {
        return Results.Problem($"Erro no motor de autenticação C#: {ex.Message}");
    }
});

// ========================================================
// ROTA PARA VERIFICAR STATUS DA INSTÂNCIA (POLLING)
// ========================================================
app.MapGet("/api/whatsapp/instances/{instanceName}/status", async (string instanceName, HttpClient httpClient, IConfiguration configuration) =>
{
    try
    {
        string apiUrl = configuration["EvolutionApi:BaseUrl"] ?? "http://localhost:8080";
        string globalApiKey = configuration["EvolutionApi:GlobalApiKey"] ?? "MinhaSenhaSuperSegura123";

        var request = new HttpRequestMessage(HttpMethod.Get, $"{apiUrl}/instance/all");
        request.Headers.Add("apikey", globalApiKey);
        request.Headers.Add("Authorization", $"Bearer {globalApiKey}");

        var response = await httpClient.SendAsync(request);
        var content = await response.Content.ReadAsStringAsync();

        if (response.IsSuccessStatusCode)
        {
            using var doc = JsonDocument.Parse(content);
            JsonElement instancesArray;

            if (doc.RootElement.ValueKind == JsonValueKind.Array) 
            {
                instancesArray = doc.RootElement;
            } 
            else if (doc.RootElement.TryGetProperty("data", out var dataArray))  
            {
                instancesArray = dataArray;
            } 
            else 
            {
                return Results.Json(new { data = new { connected = false } });
            }

            foreach (var inst in instancesArray.EnumerateArray())
            {
                if (inst.TryGetProperty("name", out var nameProp) && nameProp.GetString() == instanceName)
                {
                    if (inst.TryGetProperty("connected", out var connectedProp))
                    {
                        return Results.Json(new { data = new { connected = connectedProp.GetBoolean() } });
                    }
                }
            }
        }

        return Results.Json(new { data = new { connected = false } });
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Erro no Polling: {ex.Message}");
        return Results.Json(new { data = new { connected = false } });
    }
});

// ========================================================
// ROTA PARA DESCONECTAR E EXCLUIR INSTÂNCIA
// ========================================================
app.MapDelete("/api/whatsapp/instances/{instanceName}", async (string instanceName, HttpClient httpClient, IConfiguration configuration) =>
{
    try
    {
        string apiUrl = configuration["EvolutionApi:BaseUrl"] ?? "http://localhost:8080";
        string globalApiKey = configuration["EvolutionApi:GlobalApiKey"] ?? "MinhaSenhaSuperSegura123";
        string realUuid = "";

        var listRequest = new HttpRequestMessage(HttpMethod.Get, $"{apiUrl}/instance/all");
        listRequest.Headers.Add("apikey", globalApiKey);
        listRequest.Headers.Add("Authorization", $"Bearer {globalApiKey}");

        var listResponse = await httpClient.SendAsync(listRequest);
        if (listResponse.IsSuccessStatusCode)
        {
            var listContent = await listResponse.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(listContent);
            
            JsonElement instancesArray = doc.RootElement.ValueKind == JsonValueKind.Array 
                ? doc.RootElement 
                : (doc.RootElement.TryGetProperty("data", out var dProp) ? dProp : default);

            if (instancesArray.ValueKind == JsonValueKind.Array)
            {
                foreach (var inst in instancesArray.EnumerateArray())
                {
                    if (inst.TryGetProperty("name", out var nameProp) && nameProp.GetString() == instanceName)
                    {
                        if (inst.TryGetProperty("id", out var idProp))
                        {
                            realUuid = idProp.GetString() ?? "";
                            break;
                        }
                    }
                }
            }
        }

        if (string.IsNullOrEmpty(realUuid)) realUuid = instanceName;
        Console.WriteLine($"[INFO] Nome: {instanceName} -> Usando UUID: {realUuid}");

        var logoutRequest = new HttpRequestMessage(HttpMethod.Post, $"{apiUrl}/instance/logout/{realUuid}");
        logoutRequest.Headers.Add("apikey", globalApiKey);
        logoutRequest.Headers.Add("Authorization", $"Bearer {globalApiKey}");
        
        var logoutResponse = await httpClient.SendAsync(logoutRequest);
        Console.WriteLine($"[LOGOUT AUTOMATICO] Status: {logoutResponse.StatusCode}");

        var deleteRequest = new HttpRequestMessage(HttpMethod.Delete, $"{apiUrl}/instance/delete/{realUuid}");
        deleteRequest.Headers.Add("apikey", globalApiKey);
        deleteRequest.Headers.Add("Authorization", $"Bearer {globalApiKey}");

        var deleteResponse = await httpClient.SendAsync(deleteRequest);
        var deleteContent = await deleteResponse.Content.ReadAsStringAsync();
        Console.WriteLine($"[DELEÇÃO FINAL] Status: {deleteResponse.StatusCode}");

        cacheTokens.TryRemove(instanceName, out _);

        return Results.Content(deleteContent, "application/json", statusCode: (int)deleteResponse.StatusCode);
    }
    catch (Exception ex)
    {
        return Results.Problem($"Erro na esteira de exclusão C#: {ex.Message}");
    }
});

// ========================================================
// 📝 REGISTRO DE USUÁRIO
// ========================================================
app.MapPost("/api/register", async ([FromBody] RegisterRequest model, ApplicationDbContext db) =>
{
    try
    {
        if (string.IsNullOrEmpty(model.Email) || string.IsNullOrEmpty(model.Password) || string.IsNullOrEmpty(model.Name))
        {
            return Results.BadRequest(new { message = "Todos os campos são obrigatórios." });
        }

        var userExists = await db.Users.AnyAsync(u => u.Email.ToLower() == model.Email.ToLower().Trim());
        if (userExists)
        {
            return Results.BadRequest(new { message = "Este e-mail já está em uso." });
        }

        string passwordHash = BCrypt.Net.BCrypt.HashPassword(model.Password);
        var newUser = new User(model.Name, model.Email, passwordHash);

        db.Users.Add(newUser);
        await db.SaveChangesAsync();

        return Results.Ok(new { message = "Cadastro realizado com sucesso!" });
    }
    catch (Exception ex)
    {
        return Results.Problem($"Erro interno ao registrar usuário: {ex.Message}");
    }
});

// ========================================================
// 🔑 LOGIN DE USUÁRIO
// ========================================================
app.MapPost("/api/login", async ([FromBody] LoginRequest model, ApplicationDbContext db) =>
{
    try
    {
        if (string.IsNullOrEmpty(model.Email) || string.IsNullOrEmpty(model.Password))
        {
            return Results.BadRequest(new { message = "E-mail e senha são obrigatórios." });
        }

        var user = await db.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == model.Email.ToLower().Trim());
        if (user == null)
        {
            return Results.BadRequest(new { message = "E-mail ou senha incorretos." });
        }

        bool isPasswordValid = BCrypt.Net.BCrypt.Verify(model.Password, user.PasswordHash);
        if (!isPasswordValid)
        {
            return Results.BadRequest(new { message = "E-mail ou senha incorretos." });
        }

        return Results.Ok(new 
        { 
            message = "Login efetuado com sucesso!",
            token = Guid.NewGuid().ToString(),
            user = new { id = user.Id, name = user.Name, email = user.Email, user.LastSelectedInstance }
        });
    }
    catch (Exception ex)
    {
        return Results.Problem($"Erro interno ao fazer login: {ex.Message}");
    }
});

app.MapPost("/api/users/update-instance", async ([FromBody] UpdateInstanceDto model, ApplicationDbContext db) =>
{
    try
    {
        var user = await db.Users.FindAsync(model.UserId);
        if (user == null) 
        {
            return Results.BadRequest(new { message = "Usuário não encontrado." });
        }

        user.LastSelectedInstance = model.InstanceName;
        await db.SaveChangesAsync();
        Console.WriteLine($"[INFO] Instância '{model.InstanceName}' salva para o usuário '{user.Email}' (ID: {user.Id})");
        return Results.Ok(new { message = "Instância salva no banco com sucesso!" });
    }
    catch (Exception ex)
    {
        return Results.Problem($"Erro ao salvar no banco: {ex.Message}");
    }
});

// ========================================================
// 📡 WEBHOOK REATIVO - CAPTURA AUTOMÁTICA DE INSTANCETOKEN
// ========================================================
app.MapPost("/api/webhooks/evolution", async (HttpContext context, IServiceProvider serviceProvider, [FromServices] Microsoft.AspNetCore.SignalR.IHubContext<ChatHub> hubContext) =>
{
    try
    {
        using var reader = new StreamReader(context.Request.Body);
        var jsonPayload = await reader.ReadToEndAsync();

        using var doc = JsonDocument.Parse(jsonPayload);
        var root = doc.RootElement;

        string eventType = root.GetProperty("event").GetString() ?? "";
        string instanceName = root.GetProperty("instanceName").GetString() ?? "";

        // 🟢 INTERCEPTOR DE TOKEN: Captura automática de tokens das notificações
        if (root.TryGetProperty("instanceToken", out var tokenProp))
        {
            string tokenPescado = tokenProp.GetString() ?? "";
            if (!string.IsNullOrEmpty(tokenPescado) && !string.IsNullOrEmpty(instanceName))
            {
                cacheTokens[instanceName] = tokenPescado;
            }
        }

        // ESCUTA MENSAGENS RECEBIDAS (Message) E ENVIADAS (SendMessage)
        if ((eventType == "Message" || eventType == "SendMessage") && root.TryGetProperty("data", out var dataObj))
        {
            if (dataObj.TryGetProperty("Info", out var infoObj))
            {
                string chatJid = infoObj.GetProperty("Chat").GetString() ?? "";
                string messageId = infoObj.GetProperty("ID").GetString() ?? "";
                string senderJid = infoObj.GetProperty("Sender").GetString() ?? "";
                string pushName = infoObj.TryGetProperty("PushName", out var pName) ? pName.GetString() ?? "Contato" : "Contato";
                bool fromMe = infoObj.GetProperty("IsFromMe").GetBoolean();
                bool isGroup = infoObj.GetProperty("IsGroup").GetBoolean();

                if (chatJid == "status@broadcast") return Results.Ok();

                string textMessage = "Nova mensagem de mídia";
                if (dataObj.TryGetProperty("Message", out var messageObj))
                {
                    if (messageObj.TryGetProperty("conversation", out var convProp))
                        textMessage = convProp.GetString() ?? textMessage;
                    else if (messageObj.TryGetProperty("extendedTextMessage", out var extProp) && extProp.TryGetProperty("text", out var textProp))
                        textMessage = textProp.GetString() ?? textMessage;
                }

                using var scope = serviceProvider.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                // SE FOR MENSAGEM ENVIADA (SendMessage) - Limpa o ID Provisório da Tela
                if (fromMe && eventType == "SendMessage")
                {
                    var limiteTempo = DateTime.UtcNow.AddSeconds(-10);
                    var mensagemTemporaria = await dbContext.Messages
                        .FirstOrDefaultAsync(m => m.ChatId == chatJid 
                                               && m.InstanceName == instanceName 
                                               && m.Content == textMessage 
                                               && m.Id.StartsWith("LOC-")
                                               && m.Timestamp >= limiteTempo);

                    if (mensagemTemporaria != null)
                    {
                        Console.WriteLine($"🔄 [WEBHOOK] Casamento de ID! Substituindo {mensagemTemporaria.Id} por {messageId}");
                        dbContext.Messages.Remove(mensagemTemporaria);
                        await dbContext.SaveChangesAsync();
                    }
                }

                var messageExists = await dbContext.Messages.AnyAsync(m => m.Id == messageId);
                if (!messageExists)
                {
                    var newMessage = new Message
                    {
                        Id = messageId,
                        ChatId = chatJid,
                        InstanceName = instanceName,
                        Sender = senderJid,
                        SenderName = fromMe ? "Operador" : pushName,
                        Content = textMessage,
                        FromMe = fromMe,
                        Timestamp = DateTime.UtcNow
                    };
                    await dbContext.Messages.AddAsync(newMessage);
                }

                var existingChat = await dbContext.Chats.FirstOrDefaultAsync(c => c.Id == chatJid && c.InstanceName == instanceName);
                if (existingChat != null)
                {
                    existingChat.MsgContent = textMessage;
                    existingChat.UpdatedAt = DateTime.UtcNow;
                    dbContext.Chats.Update(existingChat);
                }
                else
                {
                    var newChat = new Chat
                    {
                        Id = chatJid,
                        InstanceName = instanceName,
                        Name = fromMe ? "Contato" : pushName,
                        MsgContent = textMessage,
                        IsGroup = isGroup,
                        UpdatedAt = DateTime.UtcNow
                    };
                    await dbContext.Chats.AddAsync(newChat);
                }

                await dbContext.SaveChangesAsync();
                Console.WriteLine($"💾 [SQLITE SUCCESS] Evento {eventType} processado com sucesso!");

                await hubContext.Clients.All.SendAsync("ReceiveMessage", new {
                    instanceName = instanceName,
                    chatId = chatJid,
                    eventType = eventType, // "Message" ou "SendMessage"
                    message = new {
                        id = messageId,
                        sender = senderJid,
                        senderName = fromMe ? "Operador" : pushName,
                        content = textMessage,
                        fromMe = fromMe,
                        timestamp = DateTime.UtcNow
                    },
                    chatUpdate = new {
                        remoteJid = chatJid,
                        name = fromMe ? "Contato" : pushName,
                        msgContent = textMessage,
                        isGroup = isGroup
                    }
                });
            }
        }
        return Results.Ok(new { status = "success" });
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ [ERRO WEBHOOK]: {ex.Message}");
        return Results.Problem("Erro ao processar webhook.");
    }
});

// ========================================================
// 🔄 ROTA DA SIDEBAR: BUSCA DIRETAMENTE DO BANCO LOCAL SQLITE
// ========================================================
app.MapGet("/api/chats", async (HttpContext context, ApplicationDbContext dbContext) =>
{
    try
    {
        if (!context.Request.Headers.TryGetValue("instance", out var instanceName) || string.IsNullOrEmpty(instanceName))
        {
            return Results.BadRequest(new { message = "O header 'instance' é obrigatório." });
        }

        var listaDeChats = await dbContext.Chats
            .Where(c => c.InstanceName == instanceName.ToString())
            .OrderByDescending(c => c.UpdatedAt)
            .Select(c => new
            {
                remoteJid = c.Id,
                name = c.Name,
                msgContent = c.MsgContent,
                isGroup = c.IsGroup
            })
            .ToListAsync();

        return Results.Ok(listaDeChats);
    }
    catch (Exception ex)
    {
        return Results.Problem($"Erro ao buscar chats locais: {ex.Message}");
    }
});

// ========================================================
// 🔄 HISTÓRICO DE MENSAGENS DE UM CHAT ESPECÍFICO
// ========================================================
app.MapGet("/api/chats/{chatId}/messages", async (string chatId, HttpContext context, ApplicationDbContext dbContext) =>
{
    try
    {
        if (!context.Request.Headers.TryGetValue("instance", out var instanceName))
        {
            return Results.BadRequest(new { message = "O header 'instance' é obrigatório." });
        }

        var historico = await dbContext.Messages
            .Where(m => m.ChatId == chatId && m.InstanceName == instanceName.ToString())
            .OrderBy(m => m.Timestamp)
            .Select(m => new
            {
                id = m.Id,
                sender = m.Sender,
                senderName = m.SenderName,
                content = m.Content,
                fromMe = m.FromMe,
                timestamp = m.Timestamp
            })
            .ToListAsync();

        return Results.Ok(historico);
    }
    catch (Exception ex)
    {
        return Results.Problem($"Erro ao carregar mensagens: {ex.Message}");
    }
});

// ========================================================
// ✉️ ROTA DE ENVIO - CORREÇÃO DE ESCOPO (SEM CONFLITO DE 'RESPONSE')
// ========================================================
app.MapPost("/api/chats/send", async (HttpContext context, HttpClient httpClient, ApplicationDbContext dbContext, IConfiguration configuration) =>
{
    try
    {
        if (!context.Request.Headers.TryGetValue("instance", out var instanceName) || string.IsNullOrEmpty(instanceName))
        {
            return Results.BadRequest(new { message = "O header 'instance' é obrigatório." });
        }

        string apiUrl = configuration["EvolutionApi:BaseUrl"] ?? "http://localhost:8080";
        string globalApiKey = configuration["EvolutionApi:GlobalApiKey"] ?? "MinhaSenhaSuperSegura123";
        string tokenResolvido = "";

        // Busca a lista de todas as instâncias para pescar o token ativo
        var listRequest = new HttpRequestMessage(HttpMethod.Get, $"{apiUrl.TrimEnd('/')}/instance/all");
        listRequest.Headers.Add("apikey", globalApiKey);
        listRequest.Headers.Add("Authorization", $"Bearer {globalApiKey}");

        var listResponse = await httpClient.SendAsync(listRequest);
        if (listResponse.IsSuccessStatusCode)
        {
            var listContent = await listResponse.Content.ReadAsStringAsync();
            using var docLista = JsonDocument.Parse(listContent);
            
            JsonElement instancesArray = docLista.RootElement.ValueKind == JsonValueKind.Array 
                ? docLista.RootElement 
                : (docLista.RootElement.TryGetProperty("data", out var dProp) ? dProp : default);

            if (instancesArray.ValueKind == JsonValueKind.Array)
            {
                foreach (var inst in instancesArray.EnumerateArray())
                {
                    if (inst.TryGetProperty("name", out var nameProp) && nameProp.GetString() == instanceName.ToString())
                    {
                        if (inst.TryGetProperty("token", out var tokenProp))
                        {
                            tokenResolvido = tokenProp.GetString() ?? "";
                            break;
                        }
                    }
                }
            }
        }

        if (string.IsNullOrEmpty(tokenResolvido))
        {
            Console.WriteLine($"⚠️ [AVISO] Instância '{instanceName}' não encontrada na lista geral. Usando chave global.");
            tokenResolvido = globalApiKey;
        }

        using var reader = new StreamReader(context.Request.Body);
        var bodyString = await reader.ReadToEndAsync();
        using var jsonDoc = JsonDocument.Parse(bodyString);
        var root = jsonDoc.RootElement;

        if (!root.TryGetProperty("toJid", out var toJidProp) || !root.TryGetProperty("text", out var textProp))
        {
            return Results.BadRequest(new { message = "Os campos 'toJid' e 'text' são obrigatórios." });
        }

        string toJid = toJidProp.GetString() ?? "";
        string textContent = textProp.GetString() ?? "";
        string numeroPuro = toJid.Split('@')[0];

        string evolutionUrl = $"{apiUrl.TrimEnd('/')}/send/text";

        var evolutionPayload = new
        {
            delay = 0,
            number = numeroPuro,
            text = textContent
        };

        var request = new HttpRequestMessage(HttpMethod.Post, evolutionUrl);
        request.Headers.Add("apikey", tokenResolvido); 
        request.Headers.Add("instance", instanceName.ToString());

        string jsonPayload = JsonSerializer.Serialize(evolutionPayload);
        request.Content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

        // 🟢 PASSO 1: GRAVA O RASCUNHO PROVISÓRIO ANTES PARA O WEBHOOK ENCONTRAR
        string temporarioId = "LOC-" + Guid.NewGuid().ToString().Substring(0, 8);

        var localMessage = new Message
        {
            Id = temporarioId,
            ChatId = toJid,
            InstanceName = instanceName.ToString(),
            Sender = "me", 
            SenderName = "Operador",
            Content = textContent,
            FromMe = true, 
            Timestamp = DateTime.UtcNow
        };
        await dbContext.Messages.AddAsync(localMessage);

        var chat = await dbContext.Chats.FirstOrDefaultAsync(c => c.Id == toJid && c.InstanceName == instanceName.ToString());
        if (chat != null)
        {
            chat.MsgContent = textContent;
            chat.UpdatedAt = DateTime.UtcNow;
            dbContext.Chats.Update(chat);
        }

        await dbContext.SaveChangesAsync();
        Console.WriteLine($"💾 [SQLITE SUCCESS] Rascunho provisório ({temporarioId}) guardado antecipadamente.");
        

        // 🟢 PASSO 2: CHAMA A EVOLUTION COM VARIÁVEL EXCLUSIVA (Sem erro de redefinição)
        Console.WriteLine($"🚀 [DISPARO AUTOMÁTICO] Alvo: {evolutionUrl}");
        
        var evolutionResponse = await httpClient.SendAsync(request);
        var evolutionResponseContent = await evolutionResponse.Content.ReadAsStringAsync();

        Console.WriteLine($"📊 [RESPOSTA GO] Código: {evolutionResponse.StatusCode}");

        if (!evolutionResponse.IsSuccessStatusCode)
        {
            // Se o motor falhar, remove o rascunho criado
            dbContext.Messages.Remove(localMessage);
            await dbContext.SaveChangesAsync();
            
            Console.WriteLine($"❌ [ERRO MOTOR GO]: {evolutionResponseContent}");
            return Results.Content(evolutionResponseContent, "application/json", statusCode: (int)evolutionResponse.StatusCode);
        }

        return Results.Ok(new { status = "success", id = temporarioId });
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ [ERRO CRÍTICO NO ENVIO]: {ex.Message}");
        return Results.Problem($"Erro: {ex.Message}");
    }
});

app.Run();

// Modelos de dados
public record RegisterRequest(string Name, string Email, string Password);
public record LoginRequest(string Email, string Password);
public record CreateInstancePayload(string InstanceName);
public record UpdateInstanceDto(Guid UserId, string InstanceName);
public class ChatHub : Microsoft.AspNetCore.SignalR.Hub 
{
    // Este hub serve como a ponte WebSocket entre o C# e o React
}