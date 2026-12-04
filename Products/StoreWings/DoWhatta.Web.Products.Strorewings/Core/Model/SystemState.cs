using Higgs.Blazor;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DoWhatta.Web.Products.StoreWings.Core.Model
{
    public class SystemState
    {
        public SystemState()
        {
            CurrentPage = new CurrentPage();
        }
        public bool IsAuthenticated { get; set; }
        public bool IsLocationSet { get; set; }
        public bool IsLogin { get; set; }
        public bool IsRegister { get; set; }
        public CurrentPage CurrentPage { get; set; }
        public RestaurantInfo RestaurantInfo { get; set; }
        public UserInfo UserInfo { get; set; }
        public List<Feature> FeatureList { get; set; }
        public AppView View { get; set; }
        public Menu AddNewForSelectedMenu { get; set; }      
        public string Location { get; set; }
        public string StoreName { get; set; }
        public string Description { get; set; }
        public UserType UserGroup { get; set; }
        public string ApplicationTheme { get; set; }
        public bool HasCreatePermission { get; set; }
        public object UserRole { get; internal set; }

       

        public bool Clear()
        {
           return  this.CurrentPage.Clear();
        }

        public bool SetView(AppView CurrentView)
        {
            return this.CurrentPage.SetView(CurrentView);
        }

    }

    public class CurrentPage
    {
        public PageView View { get; set; }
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
                this.IsCategory = false;
                this.IsProductList = false;
                this.IsConformation = false;
                this.IsAdminAcccount = false;
                this.IsInventory = false;
                this.IsCheckout = false;
                this.IsInvoice = false;
                this.IsManageUser = false;
                this.IsManagePage = false;
                this.IsExpressBilling = false;
                this.IsOrderList = false;
                return true;
            }
            catch(Exception Ex)
            {
                return false;
            }
        }

        public bool SetView(AppView CurrentView)
        {
            try
            {   this.Clear();
                switch (CurrentView)
                {
                    case AppView.AdminAcccount:
                    case AppView.ManageSales:
                    case AppView.ManageMenu:
                    case AppView.AddNewMenu:
                    case AppView.AddNewDish:
                        this.IsAdminAcccount = true;
                        break;
                    case AppView.AddNewUser:
                    case AppView.ManageUser:
                        this.IsManageUser = true;
                        break;
                    case AppView.Managepage:
                        this.IsManagePage = true;
                        break;
                    case AppView.ProductListing:
                        this.IsProductList = true;
                        break;
                    case AppView.CategoryListing:
                        this.IsCategory = true;
                        break;
                    case AppView.OrderConformation:
                        this.IsConformation = true;
                        break;
                    case AppView.ExpressBilling:
                        this.IsExpressBilling = true;
                        break;
                    case AppView.Inventory:
                        this.IsInventory = true;
                        break;
                    case AppView.CheckOut:
                        this.IsCheckout = true;
                        break;
                    case AppView.Invoice:
                        this.IsInvoice = true;
                        break;
                    case AppView.OrderListing:
                        this.IsOrderList = true;
                        break;
                    
                }
                return true;
            }
            catch (Exception Ex)
            {
                return false;
            }
            
        }

        public bool HasPermission(UserType LoggedUserType)
        {
            bool IsHasAccess = false;
            switch(LoggedUserType)
            {
                case UserType.StoreUser:
                case UserType.RestaurantUser:
                    IsHasAccess = true;
                    break;
                case UserType.FoodLover:
                    IsHasAccess = true;
                    break;
            }

            return IsHasAccess;
        }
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

    public enum FeatureType
    {
        User = 1,
        DashBoard = 2,
        Inventory = 3,
        Sales = 4,
        Reports = 5,
        Settings = 6,
        Pages = 7,
        Signout = 8
    }

    public enum UserStatus
    {
        Enrolled = 1,
        Registered = 2,
        Active = 3,
        Verfitiation = 4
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
