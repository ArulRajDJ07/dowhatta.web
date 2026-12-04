using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Higgs.Blazor.Components.Platform.Basic
{
    public class ApplicationState
    {
        public ApplicationState()
        {
            NavigationState = new NavigationState();
            FeatureList = new List<ApplicationFeature>();
            RestaurantProfile = new RestaurantProfile();
            UserProfile = new UserProfile();
        }

        // Authentication and Session Properties
        public bool IsAuthenticated { get; set; }
        public bool IsLocationSet { get; set; }
        public bool IsLogin { get; set; }
        public bool IsRegister { get; set; }

        // Navigation and View
        public NavigationState NavigationState { get; set; }
        public ApplicationView CurrentView
        {
            get => NavigationState.CurrentView;
            set => NavigationState.SetView(value);
        }

        // Data Models
        public RestaurantProfile RestaurantProfile { get; set; }
        public UserProfile UserProfile { get; set; }
        public List<ApplicationFeature> FeatureList { get; set; }
        public Menu AddNewForSelectedMenu { get; set; }

        // Context Information
        public string Location { get; set; }
        public string StoreName { get; set; }
        public string Description { get; set; }

        // User Role and Permissions
        public UserGroupType UserGroup { get; set; }
        public UserRole UserRole { get; internal set; }
        public bool HasCreatePermission { get; set; }

        public bool Clear() => NavigationState.Clear();

        public bool SetView(ApplicationView view) => NavigationState.SetView(view);
    }

    public class NavigationState
    {
        public ApplicationView CurrentView { get; private set; }

        public bool Clear()
        {
            try
            {
                CurrentView = ApplicationView.GetStarted;
                return true;
            }
            catch (Exception ex)
            {
                // Log exception if needed
                return false;
            }
        }

        public bool SetView(ApplicationView view)
        {
            try
            {
                CurrentView = view;
                return true;
            }
            catch (Exception ex)
            {
                // Log exception if needed
                return false;
            }
        }

        public bool Is(ApplicationView view) => CurrentView == view;

        public bool HasPermission(UserGroupType userType)
        {
            return userType switch
            {
                UserGroupType.StoreUser => true,
                UserGroupType.RestaurantUser => true,
                UserGroupType.FoodLover => true,
                _ => false
            };
        }
    }

    public enum ApplicationView
    {
        GetStarted,
        Dashboard,
        Registration,
        Login,
        Verifiy,
        SetLocation,
        ListingPage,
        Detailspage,
        OrderConfirmation,
        OrderListing,
        ManageMenu,
        ManageUser,
        ManagePage,       
        AddNewUser,
        AddNewMenu,
        AdminAccount,
        ExpressBilling,
        Inventory,
        AddNewInventory,
        InventoryFormula,
        CheckOut,
        Invoice,
        Tracking
    }

    public enum UserGroupType
    {
        SuperAdmin = 1,
        GroceryBuyer = 2,
        FoodLover = 3,
        StoreUser = 4,
        RestaurantUser = 5,
        Cashier = 6
    }

    public class UserProfile
    {
        public int UserId { get; set; }
        public int RestaurantID { get; set; }
        public string UserName { get; set; }
        public int RoleId { get; set; }
        public string Password { get; set; }
        public string VerificationCode { get; set; }
        public string OTP { get; set; }
        public int IsActive { get; set; }
        public string PhoneNumber { get; set; }
        public int UserStatus { get; set; }
        public PartnerRole SelectedRole { get; set; } = PartnerRole.None;

        // Field Partner Registration Data
        public Higgs.Blazor.Models.FieldPartnerRegistrationData FieldPartnerData { get; set; }
    }

    public class UserRole
    {
        public int RoleID { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public int IsActive { get; set; }
    }

    public class ApplicationFeature
    {
        public int FeatureId { get; set; }
        public string FeatureName { get; set; }
        public string Description { get; set; }
    }

    public class RestaurantProfile
    {
        public int RestaurantId { get; set; }
        public string RestaurantName { get; set; }
        public string Address { get; set; }
    }

    public class Menu
    {
        public int MenuId { get; set; }
        public string Name { get; set; }
    }

}
