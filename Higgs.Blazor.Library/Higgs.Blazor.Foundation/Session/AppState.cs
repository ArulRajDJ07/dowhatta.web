using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Higgs.Blazor.Foundation.Session
{   
    public class AppState
    {
        public AppState()
        {
            CurrentPage = new CurrentPage();
            FeatureList = new List<Feature>();
            UserSession = new UserSession();
        }

        // Session & User
        public UserInfo UserInfo { get; set; }
        public UserSession UserSession { get; set; }
        public UserType UserGroup { get; set; }
        public object UserRole { get; internal set; }

        // UI State
        public CurrentPage CurrentPage { get; set; }
        public AppView View { get; set; }
        public string Location { get; set; }
        public string StoreName { get; set; }
        public string Description { get; set; }
        public string ApplicationTheme { get; set; }

        // Feature & Permission
        public List<Feature> FeatureList { get; set; }
        public bool HasCreatePermission { get; set; }

        // Authentication Flags
        public bool IsAuthenticated { get; set; }
        public bool IsLocationSet { get; set; }
        public bool IsLogin { get; set; }
        public bool IsRegister { get; set; }

        // Methods
        public bool Clear()
        {
            return CurrentPage.Clear();
        }

        public bool SetView(AppView currentView)
        {
            return CurrentPage.SetView(currentView);
        }
    }

    public class UserSession
    {
        public Guid UserId { get; set; }
        public string TenantUrl { get; set; } = string.Empty;
        public string CompanyId { get; set; } = string.Empty;
    }

    public class CurrentPage
    {
        public AppView View { get; set; }
        public bool IsCategory { get; set; }
        public bool IsProductList { get; set; }
        public bool IsConformation { get; set; }
        public bool IsCheckout { get; set; }
        public bool IsInvoice { get; set; }
        public bool IsTracking { get; set; }
        public bool IsExpressBilling { get; set; }
        public bool IsOrderList { get; set; }
        public bool IsInventory { get; set; }
        public bool IsAdminAcccount { get; set; }
        public bool IsManageUser { get; set; }
        public bool IsShowMenuList { get; set; }
        public bool IsSetLocation { get; set; }
        public bool IsManagePage { get; set; }

        public bool Clear()
        {
            try
            {
                IsCategory = false;
                IsProductList = false;
                IsConformation = false;
                IsAdminAcccount = false;
                IsInventory = false;
                IsCheckout = false;
                IsInvoice = false;
                IsManageUser = false;
                IsManagePage = false;
                IsExpressBilling = false;
                IsOrderList = false;
                return true;
            }
            catch
            {
                return false;
            }
        }

        public bool SetView(AppView CurrentView)
        {
            try
            {
                Clear();
                switch (CurrentView)
                {
                    case AppView.AdminAcccount:
                    case AppView.ManageSales:
                    case AppView.ManageMenu:
                    case AppView.AddNewMenu:
                    case AppView.AddNewDish:
                        IsAdminAcccount = true;
                        break;
                    case AppView.AddNewUser:
                    case AppView.ManageUser:
                        IsManageUser = true;
                        break;
                    case AppView.Managepage:
                        IsManagePage = true;
                        break;
                    case AppView.ProductListing:
                        IsProductList = true;
                        break;
                    case AppView.CategoryListing:
                        IsCategory = true;
                        break;
                    case AppView.OrderConformation:
                        IsConformation = true;
                        break;
                    case AppView.ExpressBilling:
                        IsExpressBilling = true;
                        break;
                    case AppView.Inventory:
                        IsInventory = true;
                        break;
                    case AppView.CheckOut:
                        IsCheckout = true;
                        break;
                    case AppView.Invoice:
                        IsInvoice = true;
                        break;
                    case AppView.OrderListing:
                        IsOrderList = true;
                        break;
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        public bool HasPermission(UserType LoggedUserType)
        {
            switch (LoggedUserType)
            {
                case UserType.StoreUser:
                case UserType.RestaurantUser:
                case UserType.FoodLover:
                    return true;
                default:
                    return false;
            }
        }
    }

    public enum AppView
    {
        GetStarted,
        Registration,
        Login,
        Verifiy,
        SetLocation,
        CategoryListing,
        ProductListing,
        OrderConformation,
        OrderListing,
        ManageMenu,
        ManageUser,
        Managepage,
        ManageSales,
        AddNewUser,
        AddNewDish,
        AddNewMenu,
        AdminAcccount,
        ExpressBilling,
        Inventory,
        AddNewInventory,
        InventoryFormula,
        AddNewInventoryFormula,
        CheckOut,
        Invoice,
        Tracking
    }

    public enum UserType
    {
        SuperAdmin = 1,
        GroceryBuyer = 2,
        FoodLover = 3,
        StoreUser = 4,
        RestaurantUser = 5,
        Cashier = 6
    }

    public class UserInfo
    {
        public int UserId { get; set; }
        public int RestaurantID { get; set; }
        public string UserName { get; set; }
        public int RoleId { get; set; }
        public string Password { get; set; }
        public string Verifcation { get; set; }
        public int IsActive { get; set; }
        public string PhoneNumber { get; set; }
        public int UserStatus { get; set; }
    }

    public class UserRoles
    {
        public int RoleID { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public int IsActive { get; set; }
    }

    public class Feature
    {
        public int FeatureId { get; set; }
        public int Role { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public int IsActive { get; set; }
    }

    public class RandomGenerator
    {
        private static readonly Random _random = new Random();
      
        public static int Number()
        {
            int min = 10000;
            int max = 99999;
            return _random.Next(min, max);
        }
        public static string String(int size, bool lowerCase = false)
        {
            var builder = new StringBuilder(size);
            char offset = lowerCase ? 'a' : 'A';
            const int lettersOffset = 26; // A...Z or a..z: length = 26  

            for (var i = 0; i < size; i++)
            {
                var @char = (char)_random.Next(offset, offset + lettersOffset);
                builder.Append(@char);
            }

            return lowerCase ? builder.ToString().ToLower() : builder.ToString();
        }

        public static string Password()
        {
            var passwordBuilder = new StringBuilder();
            passwordBuilder.Append(String(4, true));
            passwordBuilder.Append(Number());
            passwordBuilder.Append(String(2));
            return passwordBuilder.ToString();
        }
    }
}
