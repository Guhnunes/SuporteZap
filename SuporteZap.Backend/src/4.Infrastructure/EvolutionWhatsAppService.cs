using System;
using System.Net.Http;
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
        public async Task<string> GetChatMessagesAsync(string instanceName, string contactJid)
        {
            try
            {
                // 🔥 Rota correta v2.2.3: Instância inserida diretamente no caminho da URL
                var endpoint = $"chat/findMessages/{instanceName}";
                
                // Na v2, a paginação e os filtros de busca vão no corpo do POST
                var payload = new
                {
                    where = new
                    {
                        remoteJid = contactJid
                    },
                    limit = 30, // Quantidade de mensagens do histórico a buscar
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
                
                return await response.Content.ReadAsStringAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Falha interna ao buscar histórico: {ex.Message}");
                return "[]";
            }
        }

        // 2. BUSCAR CHATS/CONTATOS REAIS (POST com Instância na URL + Payload v2)
        public async Task<string> GetChatsAsync(string instanceName)
        {
            try
            {
                // 🔥 Rota correta v2.2.3: Instância inserida diretamente no caminho da URL
                var endpoint = $"chat/findChats/{instanceName}";
                
                // A Evolution v2 exige as propriedades de limite e filtros estruturadas
                var payload = new
                {
                    where = new { },
                    limit = 40,
                    offset = 0
                };
                
                var json = JsonSerializer.Serialize(payload);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync(endpoint, content);
                
                // Se o cache de chats estiver vazio, faz o pivô automático para a lista de contatos salvos na mesma rota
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

                return await response.Content.ReadAsStringAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Falha ao conectar na Evolution v2: {ex.Message}");
                return "[]";
            }
        }
        // 3. ENVIAR MENSAGEM DE TEXTO (Padrão v2 Oficial)
        public async Task<bool> SendTextMessageAsync(string instanceName, string toJid, string text)
        {
            try
            {
                // Rota oficial da v2 para envio de texto
                var endpoint = $"message/sendText/{instanceName}";
                
                // ⚠️ NA V2 O PADRÃO EXIGE: 
                // - 'number': contendo o número com ou sem o sufixo (vamos mandar limpo por segurança)
                // - 'text': a string da mensagem
                string numeroLimpo = toJid.Contains("@") ? toJid.Split('@')[0] : toJid;

                var payload = new
                {
                    number = numeroLimpo,
                    text = text,
                    delay = 1200, // Simula digitação por 1.2 segundos (Evita Ban no WhatsApp)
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
    }
}