using iText.Commons.Actions.Contexts;
using Microsoft.EntityFrameworkCore;
using NutriAI.API.Models;

namespace NutriAI.API.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<HealthInfo> HealthInfos { get; set; }
        public DbSet<NutritionEntry> NutritionEntries { get; set; }
        public DbSet<WaterEntry> WaterEntries { get; set; }
        public DbSet<Favorite> Favorites { get; set; }
        public DbSet<StoredChunk> StoredChunks { get; set; }
      
        public DbSet<ChatMessage> ChatMessages { get; set; }
        public DbSet<GuestUsage> GuestUsages { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<GuestUsage>().HasIndex(x => x.GuestId).IsUnique();
        }

    }






}






