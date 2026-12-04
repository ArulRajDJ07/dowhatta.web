using Microsoft.EntityFrameworkCore;
using DoWhatta.Web.Products.StoreWings.Core.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DoWhatta.Web.Products.StoreWings.Core.Data
{
    public class StoreWingsDbContext : DbContext
    {
        #region Contructor
        public StoreWingsDbContext(DbContextOptions<StoreWingsDbContext> options)
                : base(options)
        {
            Database.EnsureCreated();
        }
        #endregion

        #region Public properties
        public DbSet<Menu> Menu { get; set; }
        public DbSet<Dish> Dish { get; set; }
        public DbSet<AppPages> AppPages { get; set; }
        public DbSet<MenuCategory> MenuCategory { get; set; }
        public DbSet<Cuisine> Cuisine { get; set; }
        public DbSet<OrderType> OrderType { get; set; }
        public DbSet<OrderItems> OrderItems { get; set; }
        public DbSet<Orders> Orders { get; set; }
        public DbSet<Restaurant> Restaurant { get; set; }
        public DbSet<Address> Address { get; set; }
        public DbSet<Filters> Filters { get; set; }
        public DbSet<AppFields> AppFields { get; set; }
        public DbSet<UserInfo> UserInfo { get; set; }
        public DbSet<UserRoles> UserRoles { get; set; }
        public DbSet<Feature> Feature { get; set; }
        public DbSet<Inventory> Inventory { get; set; }
        public DbSet<InventoryFormula> InventoryFormula { get; set; } 
        public DbSet<DeliveryPartner> DeliveryPartner { get; set; }
        #endregion

        #region Overidden methods
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            //modelBuilder.Entity<AppPages>().HasData(GetProducts());

            modelBuilder.Entity<InventoryFormula>(entity =>
            {
                entity.Property(e => e.InventoryFormulaID)
               .HasColumnName("InventoryFormulaID")
                  .ValueGeneratedOnAdd();
                entity.HasKey(e => e.InventoryID);
            });

            modelBuilder.Entity<Inventory>(entity =>
            {
                entity.Property(e => e.InventoryID)
               .HasColumnName("InventoryID")
                  .ValueGeneratedOnAdd();
                entity.HasKey(e => e.InventoryID);
            });

            modelBuilder.Entity<Feature>(entity =>
            {
                entity.HasKey(e => e.FeatureId);
            });

            modelBuilder.Entity<UserRoles>(entity =>
            {
                entity.HasKey(e => e.RoleID);
            });

            modelBuilder.Entity<AppPages>(entity =>
            {
                entity.Property(e => e.PageId)
                 .HasColumnName("PageId")
                    .ValueGeneratedOnAdd();
                entity.HasKey(e => e.PageId);
                
            });

            modelBuilder.Entity<Restaurant>(entity =>
            {
                entity.HasKey(e => e.RestaurantID);
            });

            modelBuilder.Entity<Address>(entity =>
            {
                entity.HasKey(e => e.AddressID);
            });

            modelBuilder.Entity<AppFields>(entity =>
            {
                entity.HasKey(e => e.AppFieldId);
                entity.Property(e => e.AppFieldId)
                    .HasColumnName("AppFieldId")
                    .ValueGeneratedOnAdd();

            });

            modelBuilder.Entity<UserInfo>(entity =>
            {
                entity.HasKey(e => e.UserId);
            });

            modelBuilder.Entity<Dish>(entity =>
            {
                entity.Property(e => e.DishID)
                    .HasColumnName("DishID")
                    .ValueGeneratedOnAdd();
            });

            modelBuilder.Entity<Menu>(entity =>
            {
                entity.Property(e => e.MenuID)
                    .HasColumnName("MenuID")
                    .ValueGeneratedOnAdd();
            });


            modelBuilder.Entity<Orders>(entity =>
            {               
                entity.HasKey(e => e.OrderId);
            });


            modelBuilder.Entity<OrderItems>(entity =>
            {
                entity.HasKey(e => e.OrderItemId);
            });

            modelBuilder.Entity<DeliveryPartner>(entity =>
            {
                entity.HasKey(e => e.DeliveryPartnerID);
            });

            modelBuilder.Entity<Offer>(entity =>
            {
                entity.HasKey(e => e.OfferID);
            });

            modelBuilder.Entity<OrderType>(entity =>
            {
                entity.Property(e => e.OrderTypeId)
                    .HasColumnName("OrderTypeId")
                    .ValueGeneratedOnAdd();
            });

            modelBuilder.Entity<Filters>(entity =>
            {
                entity.Property(e => e.FilterID)
                    .HasColumnName("FilterID")
                    .ValueGeneratedOnAdd();
                entity.HasKey(e => e.FilterID);
            });

            base.OnModelCreating(modelBuilder);
        }
        #endregion


        #region Private methods
        private List<Menu> GetProducts()
        {
            return new List<Menu>
            {
                new Menu { Name = "Big Burgers", Image = "/images/pictures/Product/Burger.png", Description = "The world's favorite Indian burger!", BannerImage = "cinemacafe", ImageType = ImageType.Image },
               new Menu { Name = "SandWitchs", Image = "/images/pictures/Product/SandWitch.png", Description = "Wide Range of Sandwitch for you", BannerImage = "Sandwitch", ImageType = ImageType.Image }

            };
        }
        #endregion

       
    }
}
