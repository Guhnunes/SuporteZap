public class Chat
{
    public string Id { get; set; } = string.Empty; // Guardará o JID (ex: 551736223225@s.whatsapp.net)
    public string InstanceName { get; set; } = string.Empty; // Para separar por instância (ex: Gustavo)
    public string Name { get; set; } = string.Empty; // Nome do contato/grupo
    public string MsgContent { get; set; } = string.Empty; // Última mensagem enviada
    public bool IsGroup { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}