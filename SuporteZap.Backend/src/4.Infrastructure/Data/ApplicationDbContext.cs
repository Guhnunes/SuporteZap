using Microsoft.EntityFrameworkCore;
using SuporteZap.Domain;

namespace SuporteZap.Infrastructure.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        // Tabelas mapeadas no banco de dados
        public DbSet<User> Users { get; set; }
        public DbSet<Chat> Chats { get; set; } = null!;
        public DbSet<Message> Messages { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // 1. Executa a inicialização base do EF (Apenas uma vez no início)
            base.OnModelCreating(modelBuilder);

            // ========================================================
            // 👤 CONFIGURAÇÃO DA TABELA DE USUÁRIOS
            // ========================================================
            modelBuilder.Entity<User>(entity =>
            {
                entity.HasKey(e => e.Id);
                
                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
                entity.HasIndex(e => e.Email).IsUnique();
                entity.Property(e => e.Email).IsRequired().HasMaxLength(150);
                entity.Property(e => e.PasswordHash).IsRequired();
                entity.Property(e => e.IsActive).IsRequired();
                entity.Property(e => e.IsAdmin).IsRequired();
                entity.Property(e => e.CreatedAt).IsRequired();
            });

            // ========================================================
            // 💬 CONFIGURAÇÃO DA TABELA DE CHATS (EVOLUTION GO)
            // ========================================================
            modelBuilder.Entity<Chat>(entity =>
            {
                // Define o nome da tabela no banco de dados SQLite
                entity.ToTable("Chats");

                // Chave Primária Composta para evitar colisões entre instâncias diferentes
                entity.HasKey(c => new { c.Id, c.InstanceName });

                entity.Property(c => c.Id)
                    .HasMaxLength(150)
                    .IsRequired();

                entity.Property(c => c.InstanceName)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(c => c.Name)
                    .HasMaxLength(250)
                    .HasDefaultValue("Contato Desconhecido");

                entity.Property(c => c.MsgContent)
                    .HasMaxLength(2000);

                entity.Property(c => c.IsGroup)
                    .HasDefaultValue(false);

                entity.Property(c => c.UpdatedAt)
                    .IsRequired();
            });

            // ========================================================
            // 💬 CONFIGURAÇÃO DA TABELA DE MENSAGENS
            // ========================================================
            modelBuilder.Entity<Message>(entity =>
            {
                entity.ToTable("Messages");
                entity.HasKey(m => m.Id); // ID da mensagem enviado pelo WhatsApp é único global

                entity.Property(m => m.ChatId).HasMaxLength(150).IsRequired();
                entity.Property(m => m.InstanceName).HasMaxLength(100).IsRequired();
                entity.Property(m => m.Sender).HasMaxLength(150).IsRequired();
                entity.Property(m => m.SenderName).HasMaxLength(250);
                entity.Property(m => m.Content).HasMaxLength(4000);
                entity.Property(m => m.FromMe).IsRequired();
                entity.Property(m => m.Timestamp).IsRequired();

                // Cria um índice no ChatId para a busca de mensagens ser instantânea
                entity.HasIndex(m => m.ChatId);
            });
        }
    }
}