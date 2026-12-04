using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DoWhatta.Web.Products.StoreWings.Core.Model
{
    public class RestaurantInfo : Restaurant
    {
        public RestaurantInfo()
        {
            Address = new Address();
            CuisineList = new List<Cuisine>();
            MenuList = new List<Menu>();
            Recommended = new List<Menu>();
            FilterList = new List<FilterData>();
            OrderList = new List<Orders>();
        }      
        
        public Address Address { get; set; }
        public virtual List<Cuisine> CuisineList { get; set; }
        public virtual List<Menu> MenuList { get; set; }
        public virtual List<Orders> OrderList { get; set; }
        public virtual List<FilterData> FilterList { get; set; }
        public virtual List<DeliveryPartner> DeliveryPartnerList { get; set; }
        public virtual List<Inventory> InventoryList { get; set; }
        public virtual List<InventoryFormula> InventoryFormulaList { get; set; }
        public virtual List<OrderType> OrderTypeList { get; set; }
        public virtual List<AppPagesforUI> AppPagesList { get; set; }
        public virtual List<Menu> Recommended { get; set; }
        
        
    }

    public class Restaurant
    {
        public string RestaurantID { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public int Rating { get; set; }
        public string DeliveryTime { get; set; }
        public decimal MinimumCost { get; set; }
        public string PinCode { get; set; }
        public int IsActive { get; set; }
    }

    public class Cuisine
    {
        public string CuisineID { get; set; }
        public string Name { get; set; }
        public CuisineType Type { get; set; }
        public int IsAvailable { get; set; }
    }


    public class OrderDetail
    {
        public OrderDetail()
        {
            OrderList = new List<Dish>();
            OrderForDB = new Orders();
        }
        public decimal TotalPrice { get; set; }
        public decimal PartnerTotalPrice { get; set; }

        public List<Dish> OrderList { get; set; }

        public Orders OrderForDB { get; set; }
    }


    public enum CuisineType
    {
        SouthIndian,
        NorthIndian,
        Itaian,
        American,
        MulitCuisine,
        Chineese,
        NonVeg,
        PureVeg,
        Pizza,
        Burger,
        Snack,
        Cafe,
        IceCream
    }

    public class Menu
    {
        public string MenuID { get; set; }
        public string MenuCode { get; set; }
        public int RestaurantID { get; set; }
        public string CuisineID { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string BannerImage { get; set; }
        public string Image { get; set; }
        public ImageType ImageType { get; set; }
        public List<Dish> DishList { get; set; }
        public MenuCategoryType Type { get; set; }
        public int Count { get; set; }
        public MealoftheDay MealType { get; set; }
        public int IsAvailable { get; set; }
    }

    public class AppPages
    {
        public string PageId { get; set; }
        public string Name { get; set; }
        public string Code { get; set; }
        public string TableName { get; set; }
        public string Description { get; set; }
        public bool Status { get; set; }

    }

    public class AppPagesforUI : AppPages
    {       
        public List<AppFields> FieldList { get; set; }
    }

    public class PageView
    {
        public PageView()
        {
            Page = new AppPages();
            Fields = new List<AppFields>();
        }
        public AppPages Page { get; set; }
        public List<AppFields> Fields { get; set; }
        public List<MenuCategory> Category { get; set; }
        public List<UserRoles> UserRoles { get; set; }
        public List<Cuisine> Cuisine { get; set; }
        public List<Menu> Menu { get; set; }
        public List<Dish> Dish { get; set; }
        public List<Inventory> Inventory { get; set; }
    }


    public class ImageeData
    {
        public byte[] ImageData { get; set; }
        public string  ColoumnName { get; set; }
    }

    public class AppFields
    {
        public string AppFieldId { get; set; }
        public string PageId { get; set; }
        public string DisplayName { get; set; }
        public string DisplayValue { get; set; }
        public string ColumnName { get; set; }
        public FieldType FieldType { get; set; }
        public bool ReadOnly { get; set; }
        public bool Required { get; set; }
        public int TabOrder { get; set; }
        public bool Status { get; set; }
    }

    public class MenuCategory
    {
        public long Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
    }
    public class Dish
    {
        public string MenuID { get; set; }
        public string DishID { get; set; }
        public string Name { get; set; }
        public string Price { get; set; }       
        public string PriceforQuantity { get; set; }
        public string PartnerPrice { get; set; }
        public string PartnerPriceforQuantity { get; set; }        
        public int Type { get; set; }
        public int Count { get; set; }
        public string Image { get; set; }
        public MealoftheDay MealType { get; set; }
        public int IsAvailble { get; set; }

    }

    public class Filters
    {
        public string FilterID { get; set; }
        public string Name { get; set; }
        public string PageCode { get; set; }
        public int Status { get; set; }
        public int TabOrder { get; set; }
    }

    public enum FieldType
    {
        TextBox = 1,        
        DropDown = 2,
        FileUpload = 3,
        Boolean =4,
        MealType = 5,
        Cuisine = 6,
        Price = 7,
        UserRole= 8,
        Menu = 9,
        Dish = 10,
        Inventory = 11,

    }



    public enum ImageType
    {
        Image,
        Fontawesome
    }

    public enum Status
    {
        Active = 1,
        Disabled = 0
    }


    public enum RenderOption
    {
        AllCategoryWithDish = 1,
        AllCategoryAlone = 0
    }

    public enum MenuCategoryType
    {
        Biryani = 1,
        Pizza = 2,
        Sandwiches = 3,
        GarlicBread = 4,
        PizzaCombos = 5,
        Burger = 6,
        BurgerCombos = 7,
        Grill = 8,
        KidzMeals = 9,
        BBQ = 11,
        Pasta = 12,
        SideKicks = 13,
        Mocktails = 17,
        MilkShakes = 18,
        Drinks = 19,
        Desserts = 20,
        AddOn = 21,
        Coffee = 22,
        Starters = 23,
        Cake = 25,
    }

    public enum MealoftheDay 
    {
        Breakfast = 0,
        Lunch = 1,
        Dinner = 2,
        AllDay = 3
    }

    public enum DishType
    {
        NonVegetarian = 0,
        Vegetarian = 1
    }

    public enum DishCategory
    {
        MainCourse =0,
        Dessert = 1,
        Starter = 2,
    }
    public enum Rating
    {
       VeryBad,
       Poor,
       Average,
       Good,
       Excellent
    }


    public class FilterData
    {
        public string CSS { get; set; }
        public string Name { get; set; }
        public bool Selected { get; set; }
        public string Code { get; set; }

    }

    public class Offer
    {
        public string OfferID { get; set; }
        public string Name { get; set; }
        public string Code { get; set; }
        public string Percentage { get; set; }
        public DateTime Validity { get; set; }
        public bool IsActive { get; set; }
    }

  

    public class Address
    {
        public int AddressID { get; set; }
        public int RestaurantID { get; set; }
        public string StoreAddress { get; set; }
        public string City { get; set; }
        public string Location { get; set; }
        public string PhoneNumber { get; set; }
        public string PinCode { get; set; }
        public int IsActive { get; set; }
    }
}
