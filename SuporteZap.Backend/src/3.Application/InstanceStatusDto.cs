namespace SuporteZap.Application
{
    public class InstanceStatusDto
    {
        public string InstanceName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public bool IsOnline { get; set; }
    }
}