using System.Threading.Tasks;
using SuporteZap.Domain;

namespace SuporteZap.Application
{
    public interface IWhatsAppService
    {
        Task<WhatsAppStatus> GetCurrentStatusAsync();
        Task<string> GetChatMessagesAsync(string instanceName, string contactJid);
        Task<string> GetChatsAsync(string instanceName);
        Task<bool> SendTextMessageAsync(string instanceName, string toJid, string text);
    }
}