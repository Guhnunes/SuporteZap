namespace SuporteZap.Domain
{
    public class User
    {
        public Guid Id { get; private set; }
        public string Name { get; private set; } = string.Empty;
        public string Email { get; private set; } = string.Empty;
        public string PasswordHash { get; private set; } = string.Empty; // Nunca salvamos senha em texto puro!
        public bool IsActive { get; private set; } = true;
        public bool IsAdmin { get; private set; } = false;
        public DateTime CreatedAt { get; private set; }
        public string? LastSelectedInstance { get; set; } = string.Empty;
        
        // Construtor necessário para o EF Core
        private User() { }

        // Método para criar um novo usuário de forma segura
        public User(string name, string email, string passwordHash)
        {
            Id = Guid.NewGuid();
            Name = name.Trim();
            Email = email.ToLower().Trim();
            PasswordHash = passwordHash;
            CreatedAt = DateTime.UtcNow;
        }
    }
}