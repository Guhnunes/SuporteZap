namespace SuporteZap.Domain
{
    public class Message
    {
        public string Id { get; set; } = string.Empty; // ID único da mensagem (ID do WhatsApp)
        public string ChatId { get; set; } = string.Empty; // JID do contato/grupo (Chave Estrangeira)
        public string InstanceName { get; set; } = string.Empty;
        public string Sender { get; set; } = string.Empty; // JID de quem enviou
        public string SenderName { get; set; } = string.Empty; // Nome de quem enviou (PushName)
        public string Content { get; set; } = string.Empty; // Texto da mensagem
        public bool FromMe { get; set; } // true se foi você quem enviou, false se recebeu
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}