using Microsoft.EntityFrameworkCore;

namespace PokeApi.Data;

public class PokeDbContext : DbContext
{
    public PokeDbContext(DbContextOptions<PokeDbContext> options) : base(options) { }

    public DbSet<Pokemon> Pokemon => Set<Pokemon>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Pokemon>(b =>
        {
            b.ToTable("pokemon");
            b.HasKey(p => p.Id);
            b.Property(p => p.Id).HasColumnName("id").ValueGeneratedNever();
            b.Property(p => p.Name).HasColumnName("name").IsRequired();
            b.Property(p => p.Type1).HasColumnName("type1").IsRequired();
            b.Property(p => p.Type2).HasColumnName("type2");
        });
    }
}
