using Microsoft.Extensions.Configuration;
using Newtonsoft.Json.Linq;
using System;
using System.Net.Http;
using System.Threading.Tasks;
using SuporteZap.Application;
using SuporteZap.Domain;

namespace SuporteZap.Infrastructure
{
    public class EvolutionWhatsAppService : IWhatsAppService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        public EvolutionWhatsAppService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
        }

        public async Task<InstanceStatus> GetCurrentStatusAsync()
        {
            var baseUrl = _configuration["EvolutionApi:BaseUrl"] ?? string.Empty;
            var apiKey = _configuration["EvolutionApi:ApiKey"] ?? string.Empty;
            var instanceName = _configuration["EvolutionApi:InstanceName"] ?? "default";

            // Configura o cabeçalho de autenticação exigido pela Evolution
            _httpClient.DefaultRequestHeaders.Clear();
            _httpClient.DefaultRequestHeaders.Add("apikey", apiKey);

            try
            {
                var response = await _httpClient.GetAsync($"{baseUrl}/instance/connectionState/{instanceName}");
                
                if (!response.IsSuccessStatusCode)
                {
                    return new InstanceStatus(instanceName, "close");
                }

                var content = await response.Content.ReadAsStringAsync();
                var json = JObject.Parse(content);
                
                // Extrai o estado ("open" ou "close") de dentro do JSON retornado pela API
                var state = json["instance"]?["state"]?.ToString() ?? "close";

                return new InstanceStatus(instanceName, state);
            }
            catch
            {
                // Se a API estiver offline ou der erro de rede, assume que a instância está fechada
                return new InstanceStatus(instanceName, "close");
            }
        }
    }
}