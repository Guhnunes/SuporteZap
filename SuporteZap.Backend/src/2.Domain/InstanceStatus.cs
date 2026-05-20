namespace SuporteZap.Domain
{
    public class InstanceStatus
    {
        public string InstanceName { get; private set; }
        public string Status { get; private set; } // "open" ou "close"
        public bool IsOnline => Status == "open";

        public InstanceStatus(string instanceName, string status)
        {
            InstanceName = string.IsNullOrEmpty(instanceName) ? "Desconhecida" : instanceName;
            Status = string.IsNullOrEmpty(status) ? "close" : status.ToLower();
        }
    }
}