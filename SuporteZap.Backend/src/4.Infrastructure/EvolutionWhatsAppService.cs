using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using SuporteZap.Application;
using SuporteZap.Domain;

namespace SuporteZap.Infrastructure
{
    public class EvolutionWhatsAppService : IWhatsAppService
    {
        private readonly HttpClient _httpClient;
        private const string ApiToken = "MinhaSenhaSuperSegura123"; // Substitua pelo seu token

        public EvolutionWhatsAppService(HttpClient httpClient)
        {
            _httpClient = httpClient;
            // ⚠️ Verifique se a sua porta da v2 no Docker é a 8080 ou 443/outra
            _httpClient.BaseAddress = new Uri("http://localhost:8080/"); 
            _httpClient.DefaultRequestHeaders.Add("apikey", ApiToken);
        }

        public async Task<WhatsAppStatus> GetCurrentStatusAsync()
        {
            return new WhatsAppStatus { InstanceName = "gustavo", Status = "open", IsOnline = true };
        }

        // 1. BUSCAR HISTÓRICO DE MENSAGENS (POST com Instância na URL + Payload v2)
        // 1. BUSCAR HISTÓRICO DE MENSAGENS (Filtragem Estrita por Chat para evitar vazamento de Grupo)
        public async Task<string> GetChatMessagesAsync(string instanceName, string contactJid)
        {
            try
            {
                // Mudamos para a rota oficial de query de mensagens da v2
                var endpoint = $"chat/findMessages/{instanceName}";
                
                // Forçamos a Evolution a buscar estritamente mensagens onde o canal de conversa 
                // seja o JID selecionado, isolando do histórico global da conta
                var payload = new
                {
                    where = new
                    {
                        remoteJid = contactJid
                    },
                    limit = 50, // Aumentamos um pouco o limite para garantir o histórico recente
                    offset = 0
                };

                var json = JsonSerializer.Serialize(payload);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync(endpoint, content);
                
                if (!response.IsSuccessStatusCode)
                {
                    var erroStr = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"❌ Erro ao buscar mensagens na Evolution v2: {erroStr}");
                    return "[]";
                }
                
                var rawResult = await response.Content.ReadAsStringAsync();
                
                // Se a API por algum motivo retornar nulo ou vazio, previne quebra
                if (string.IsNullOrEmpty(rawResult)) return "[]";

                return rawResult;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Falha interna ao buscar histórico: {ex.Message}");
                return "[]";
            }
        }

        // 2. BUSCAR CHATS/CONTATOS REAIS COM TRADUÇÃO DE LID AUTOMÁTICA
        public async Task<string> GetChatsAsync(string instanceName)
        {
            try
            {
                var endpoint = $"chat/findChats/{instanceName}";
                
                var payload = new
                {
                    where = new { },
                    limit = 40,
                    offset = 0
                };
                
                var json = JsonSerializer.Serialize(payload);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync(endpoint, content);
                
                // Se o findChats vier vazio, tenta o findContacts
                if (response.StatusCode == System.Net.HttpStatusCode.NotFound || response.Content.ReadAsStringAsync().Result.Contains("\"records\":[]"))
                {
                    endpoint = $"chat/findContacts/{instanceName}";
                    response = await _httpClient.PostAsync(endpoint, content);
                }

                if (!response.IsSuccessStatusCode)
                {
                    var erroDetail = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"❌ Erro Evolution v2 ao listar chats: {erroDetail}");
                    return "[]"; 
                }

                var rawJson = await response.Content.ReadAsStringAsync();

                // 🔥 NORMALIZAÇÃO SEM RISCO: 
                // Se a API devolver um Array puro (comum no findContacts), envolvemos num objeto "response.records" 
                // para o React ler uniformemente, sem fazer nenhuma requisição HTTP extra de tradução.
                using var doc = JsonDocument.Parse(rawJson);
                if (doc.RootElement.ValueKind == JsonValueKind.Array)
                {
                    var novoPayload = new { response = new { message = "Chats found successfully", records = JsonSerializer.Deserialize<List<object>>(rawJson) } };
                    return JsonSerializer.Serialize(novoPayload);
                }

                return rawJson;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Falha ao conectar ou tratar dados na Evolution v2: {ex.Message}");
                return "[]";
            }
        }

        // 3. ENVIAR MENSAGEM DE TEXTO (Padrão v2 Oficial)
        public async Task<bool> SendTextMessageAsync(string instanceName, string toJid, string text)
        {
            try
            {
                var endpoint = $"message/sendText/{instanceName}";
                string numeroLimpo = toJid.Contains("@") ? toJid.Split('@')[0] : toJid;

                var payload = new
                {
                    number = numeroLimpo,
                    text = text,
                    delay = 1200, 
                    linkPreview = true
                };

                var json = JsonSerializer.Serialize(payload);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync(endpoint, content);
                
                if (!response.IsSuccessStatusCode)
                {
                    var erroStr = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"❌ Erro Evolution v2.2.3: {erroStr}");
                }

                return response.IsSuccessStatusCode;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Falha de Conexão C# -> Evolution: {ex.Message}");
                return false;
            }
        }

        // 4. CONVERSOR DE IDENTIDADE TÉCNICA BLINDADO (@lid -> @s.whatsapp.net)
        public async Task<string> TraduzirLidParaNumeroReal(string instanceName, string lidJid)
        {
            if (!lidJid.Contains("@lid")) return lidJid;

            try
            {
                var endpoint = $"chat/findContacts/{instanceName}";
                var payload = new { where = new { jid = lidJid } };

                var response = await _httpClient.PostAsJsonAsync(endpoint, payload);
                if (response.IsSuccessStatusCode)
                {
                    var resultStr = await response.Content.ReadAsStringAsync();
                    using var doc = JsonDocument.Parse(resultStr);
                    
                    JsonElement recordsProp = default;
                    bool encontrouRecords = false;

                    // 🔥 PARSER INTELIGENTE NA TRADUÇÃO TAMBÉM: Verifica se a API retornou Array ou Object
                    if (doc.RootElement.ValueKind == JsonValueKind.Array)
                    {
                        recordsProp = doc.RootElement;
                        encontrouRecords = true;
                    }
                    else if (doc.RootElement.ValueKind == JsonValueKind.Object && 
                             doc.RootElement.TryGetProperty("response", out var resProp) && 
                             resProp.TryGetProperty("records", out var innerRecords) && 
                             innerRecords.ValueKind == JsonValueKind.Array)
                    {
                        recordsProp = innerRecords;
                        encontrouRecords = true;
                    }
                    
                    if (encontrouRecords && recordsProp.GetArrayLength() > 0)
                    {
                        var primeiroContato = recordsProp[0];
                        if (primeiroContato.TryGetProperty("id", out var realJid))
                        {
                            return realJid.GetString() ?? lidJid;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️ Falha na tradução interna do JID: {ex.Message}");
            }
            return lidJid;
        }
    }
}