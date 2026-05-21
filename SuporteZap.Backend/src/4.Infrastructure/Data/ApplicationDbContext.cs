using Microsoft.EntityFrameworkCore;
using SuporteZap.Domain;

namespace SuporteZap.Infrastructure.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        // Isso diz ao EF para criar uma tabela chamada "Users" baseada na classe User do Domínio
        public DbSet<User> Users { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configurações e regras adicionais da tabela de Usuários
            modelBuilder.Entity<User>(entity =>
            {
                entity.HasKey(e => e.Id);
                
                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
                entity.HasIndex(e => e.Email).IsUnique(); // Garante que não existam dois e-mails iguais
                entity.Property(e => e.Email).IsRequired().HasMaxLength(150);
                entity.Property(e => e.PasswordHash).IsRequired();
                entity.Property(e => e.IsActive).IsRequired();
                entity.Property(e => e.IsAdmin).IsRequired();
                entity.Property(e => e.CreatedAt).IsRequired();
            });
        }
    }
}