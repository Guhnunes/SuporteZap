using System.Threading.Tasks;
using SuporteZap.Domain;

namespace SuporteZap.Application
{
    public interface IWhatsAppService
    {
        Task<InstanceStatus> GetCurrentStatusAsync();
    }
}