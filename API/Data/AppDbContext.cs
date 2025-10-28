using Microsoft.EntityFrameworkCore;
using API.Models;

namespace API.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Admin> Admins => Set<Admin>();
        public DbSet<Client> Clients => Set<Client>();
        public DbSet<Event> Events => Set<Event>();
        public DbSet<Stand> Stands => Set<Stand>();
        public DbSet<Product> Products => Set<Product>();
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderItem> OrderItems => Set<OrderItem>();
        public DbSet<Payment> Payments => Set<Payment>();
        public DbSet<Rating> Ratings => Set<Rating>();
        public DbSet<Ticket> Tickets => Set<Ticket>();
        public DbSet<FeedPost> FeedPosts => Set<FeedPost>();
        public DbSet<EventAdmin> EventAdmins => Set<EventAdmin>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();


        protected override void OnModelCreating(ModelBuilder m)
        {
            base.OnModelCreating(m);

            m.Entity<Admin>().UseTpcMappingStrategy();
            m.Entity<Client>().UseTpcMappingStrategy();
            m.Entity<Stand>().UseTpcMappingStrategy();

            // ---------- ADMIN (TPT) ----------
            m.Entity<Admin>(e =>
            {
                e.ToTable("admins");
                e.HasKey(x => x.Id);
                e.Property(x => x.Name).IsRequired().HasMaxLength(50);
                e.Property(x => x.Email).IsRequired().HasMaxLength(25);
                e.HasIndex(x => x.Email).IsUnique();
                e.Property(x => x.Password).IsRequired().HasMaxLength(25);
                e.Property(x => x.Role).HasConversion<string>().HasMaxLength(5).IsRequired();
            });

            // ---------- CLIENT (TPT) ----------
            m.Entity<Client>(e =>
            {
                e.ToTable("clients");
                e.HasKey(x => x.Id);
                e.Property(x => x.Name).IsRequired().HasMaxLength(50);
                e.Property(x => x.Email).IsRequired().HasMaxLength(25);
                e.HasIndex(x => x.Email).IsUnique();
                e.Property(x => x.Password).IsRequired().HasMaxLength(25);
                e.Property(x => x.Age).IsRequired();
            });

            // ---------- EVENT ----------
            m.Entity<Event>(e =>
            {
                e.ToTable("events");
                e.HasKey(x => x.Id);
                e.Property(x => x.Name).IsRequired().HasMaxLength(50);
                e.Property(x => x.VenueName).IsRequired().HasMaxLength(20);
                e.Property(x => x.StartAt).IsRequired();
                e.Property(x => x.EndAt).IsRequired();

                e.OwnsOne(x => x.Geofence, gf =>
                {
                    gf.OwnsOne(g => g.Center, c =>
                    {
                        c.Property(p => p.Lat).HasColumnName("center_lat");
                        c.Property(p => p.Lng).HasColumnName("center_lng");
                    });
                    gf.Property(g => g.RadiusMeters).HasColumnName("radius_meters").IsRequired();
                });

                e.HasMany(x => x.Stands)
                 .WithOne(s => s.Event)
                 .HasForeignKey(s => s.EventId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            // ---------- STAND (TPT a partir de User) ----------
            m.Entity<Stand>(e =>
            {
                e.ToTable("stands");
                e.HasKey(x => x.Id);
                e.Property(x => x.Name).IsRequired().HasMaxLength(50);
                e.Property(x => x.Email).IsRequired().HasMaxLength(25);
                e.HasIndex(x => new { x.EventId, x.Email }).IsUnique();
                e.Property(x => x.Password).IsRequired().HasMaxLength(25);
                e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10).IsRequired();
                e.Property(x => x.Type).HasConversion<string>().HasMaxLength(15).IsRequired();
                e.Property(x => x.Grade);
                e.Property(x => x.AverageDeliveryTime);

                e.OwnsOne(x => x.Location, loc =>
                {
                    loc.Property(p => p.Lat).HasColumnName("location_lat");
                    loc.Property(p => p.Lng).HasColumnName("location_lng");
                });

                e.HasMany(s => s.Products).WithOne(p => p.Stand).HasForeignKey(p => p.StandId).OnDelete(DeleteBehavior.Cascade);
                e.HasMany(s => s.Feed).WithOne(f => f.Stand).HasForeignKey(f => f.StandId).OnDelete(DeleteBehavior.Cascade);
                e.HasMany(s => s.Ratings).WithOne(r => r.Stand).HasForeignKey(r => r.StandId).OnDelete(DeleteBehavior.Cascade);
                e.HasIndex(x => new { x.EventId, x.Name }).IsUnique();
            });

            // ---------- PRODUCT ----------
            m.Entity<Product>(e =>
            {
                e.ToTable("products");
                e.HasKey(x => x.Id);
                e.Property(x => x.Name).IsRequired().HasMaxLength(50);
                e.Property(x => x.Description).IsRequired().HasMaxLength(100);
                e.Property(x => x.Price).IsRequired();
                e.Property(x => x.IsActive).IsRequired();
                e.Property(x => x.ProductType).HasConversion<string>().HasMaxLength(10).IsRequired();
                e.HasIndex(x => new { x.StandId, x.Name }).IsUnique();
            });

            // ---------- ORDER ----------
            m.Entity<Order>(e =>
            {
                e.ToTable("orders");
                e.HasKey(x => x.Id);
                e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10).IsRequired();
                e.Property(x => x.QueuePosition);
                e.Property(x => x.EtaMinutes);
                e.Property(x => x.PlacedAt).IsRequired();
                e.Property(x => x.PickupCode).IsRequired();
                e.Property(x => x.TotalAmount).IsRequired();

                e.HasOne(o => o.Client).WithMany().HasForeignKey(o => o.ClientId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(o => o.Stand).WithMany().HasForeignKey(o => o.StandId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(o => o.Event).WithMany().HasForeignKey(o => o.EventId).OnDelete(DeleteBehavior.Restrict);

                e.HasOne(o => o.Payment).WithOne(p => p.Order).HasForeignKey<Payment>(p => p.OrderId).OnDelete(DeleteBehavior.Cascade);
            });

            // ---------- ORDER ITEM (tabela de junção com payload) ----------
            m.Entity<OrderItem>(e =>
            {
                e.ToTable("order_items");
                e.HasKey(x => new { x.OrderId, x.ProductId });
                e.Property(x => x.Quantity).IsRequired();
                e.Property(x => x.LineTotal).IsRequired();

                e.HasOne(oi => oi.Order).WithMany(o => o.Items).HasForeignKey(oi => oi.OrderId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(oi => oi.Product).WithMany().HasForeignKey(oi => oi.ProductId).OnDelete(DeleteBehavior.Restrict);
            });

            // ---------- PAYMENT ----------
            m.Entity<Payment>(e =>
            {
                e.ToTable("payments");
                e.HasKey(x => x.Id);
                e.Property(x => x.Amount).IsRequired();
                e.Property(x => x.Status).HasConversion<string>().HasMaxLength(15).IsRequired();
                e.Property(x => x.StripePaymentIntentId).HasMaxLength(100);
                e.Property(x => x.StripeChargeId).HasMaxLength(100);
                e.HasIndex(x => x.StripePaymentIntentId);
                e.HasIndex(x => x.StripeChargeId);
            });

            // ---------- RATING ----------
            m.Entity<Rating>(e =>
            {
                e.ToTable("ratings");
                e.HasKey(x => new { x.UserId, x.StandId });
                e.Property(x => x.Score).IsRequired();
                e.Property(x => x.Body).HasMaxLength(1000);
                e.HasOne(r => r.User).WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Restrict);
            });

            // ---------- FEED POST ----------
            m.Entity<FeedPost>(e =>
            {
                e.ToTable("feed_posts");
                e.HasKey(x => x.Id);
                e.Property(x => x.Text).IsRequired().HasMaxLength(250);
                e.Property(x => x.CreatedAt).IsRequired();
            });

            // ---------- TICKET ----------
            m.Entity<Ticket>(e =>
            {
                e.ToTable("tickets");
                e.HasKey(x => x.Id);
                e.Property(x => x.Status).HasConversion<string>().HasMaxLength(5).IsRequired();
                e.Property(x => x.CreatedAt).IsRequired();
                e.Property(x => x.ClosedAt);
                e.Property(x => x.OpenMessage).IsRequired().HasMaxLength(250);
                e.Property(x => x.CloseMessage).HasMaxLength(250);
                e.Property(x => x.TicketType).HasConversion<string>().HasMaxLength(5).IsRequired();

                e.HasOne(t => t.Client).WithMany().HasForeignKey(t => t.ClientId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(t => t.CreatedBy).WithMany().HasForeignKey(t => t.CreatedById).OnDelete(DeleteBehavior.NoAction);
                e.HasOne(t => t.ClosedBy).WithMany().HasForeignKey(t => t.ClosedById).OnDelete(DeleteBehavior.NoAction);
            });

            // ---------- EVENT ADMIN (tabela associativa N:N) ----------
            m.Entity<EventAdmin>(e =>
            {
                e.ToTable("event_admins");

                // chave primária composta
                e.HasKey(x => new { x.EventId, x.UserId });

                // relações
                e.HasOne(ea => ea.Event)
                    .WithMany()
                    .HasForeignKey(ea => ea.EventId)
                    .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(ea => ea.Admin)
                    .WithMany()
                    .HasForeignKey(ea => ea.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // ---------- REFRESH TOKENS ----------
            m.Entity<RefreshToken>(e =>
            {
                e.ToTable("refresh_tokens");
                e.HasKey(x => x.Id);
                e.Property(x => x.Token).IsRequired().HasMaxLength(200);
                e.Property(x => x.UserId).IsRequired();
                e.Property(x => x.UserType).HasMaxLength(20);
                e.Property(x => x.ExpiresAt).IsRequired();
                e.Property(x => x.Revoked).IsRequired();
            });
        }
    }
}