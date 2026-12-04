using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using DoWhatta.Web.Products.StoreWings.Core.Interface;
using Microsoft.EntityFrameworkCore;
using DoWhatta.Web.Products.StoreWings.Core.Interface;
using DoWhatta.Web.Products.StoreWings.Core.Model;
using DoWhatta.Web.Products.StoreWings.Core.Data;
using DoWhatta.Web.Products.StoreWings.Core.Settings;
using Higgs.Blazor;
using EFAsyncExtensions = Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions;

namespace DoWhatta.Web.Products.StoreWings.Core.Service
{
    public class DashBoardService : IDashBoard
    {

        #region Private members
        private StoreWingsDbContext iDashBoardData;
        private INotification iNotification;
        #endregion

        #region Constructor
        public DashBoardService(StoreWingsDbContext dbContext, INotification _Notification)
        {
            this.iDashBoardData = dbContext;
            this.iNotification = _Notification;
        }
        #endregion
        #region Public Methods
        public async Task<RestaurantInfo> GetRestaurant(string RestaurantID)
        {
            RestaurantInfo restaurant = new RestaurantInfo();
            restaurant = await GetResturantDetails(RestaurantID);
            return restaurant;
        }


        private async Task<RestaurantInfo> GetResturantDetails(string RestaurantID)
        {
            try
            {
                String format = "MM/dd/yyyy";
                IFormatProvider culture = new System.Globalization.CultureInfo("fr-FR", true);

                RestaurantInfo RestaurantForUI = new RestaurantInfo();
                Restaurant SelectedRestaurant = ( await EFAsyncExtensions.ToListAsync(iDashBoardData.Restaurant)).FirstOrDefault(x => x.RestaurantID == RestaurantID);
                RestaurantForUI.Address = (await EFAsyncExtensions.ToListAsync(iDashBoardData.Address)).FirstOrDefault(x=>x.RestaurantID == Convert.ToInt32(RestaurantID));
                RestaurantForUI.Name = SelectedRestaurant.Name;
                RestaurantForUI.Description = SelectedRestaurant.Description;
                RestaurantForUI.MenuList = (await GetAllMenuWithDish()).Where(x => x.RestaurantID == Convert.ToInt32(RestaurantID)).ToList();
                RestaurantForUI.OrderList = (await GetAllOrderList()).Where(x => x.RestaurantID == Convert.ToInt32(RestaurantID) && x.Created == Convert.ToDateTime(DateTime.Today).ToString("MM/dd/yyyy")).ToList();
                RestaurantForUI.FilterList = await GetFilterList(AppView.ProductListing);
                RestaurantForUI.OrderTypeList = await GetOrderTypeList();
                RestaurantForUI.AppPagesList = await GetPageList();
                RestaurantForUI.DeliveryPartnerList = await GetDeliveryPartnerList();
                RestaurantForUI.InventoryList = await GetInventory();
                RestaurantForUI.InventoryFormulaList = await GetInventoryFormula();
                return RestaurantForUI;
            }
            catch (Exception ex)
            {
                return null;
            }

        }


        private async Task<List<InventoryFormula>> GetInventoryFormula()
        {
            try
            {
                List<InventoryFormula> InventoryFormulaList = new List<InventoryFormula>();
                InventoryFormulaList = (await EFAsyncExtensions.ToListAsync(iDashBoardData.InventoryFormula)).Where(x => x.Active == 1).ToList();
                return InventoryFormulaList;
            }
            catch (Exception ex)
            {
                return null;
            }
        }

        private async Task<List<Inventory>> GetInventory()
        {
            try
            {
                List<Inventory> InventoryList = new List<Inventory>();
                InventoryList = (await EFAsyncExtensions.ToListAsync(iDashBoardData.Inventory)).Where(x => x.Status == 1).ToList();
                return InventoryList;
            }
            catch (Exception ex)
            {
                return null;
            }
        }

        public async Task<List<Feature>> GetFeatureList(UserInfo UserName)
        {
            try
            {
                List<Feature> FeatureList = new List<Feature>();
                FeatureList = (await EFAsyncExtensions.ToListAsync(iDashBoardData.Feature)).Where(x => x.Role == UserName.RoleId && x.IsActive == 1).ToList().OrderBy(x => x.FeatureId).ToList();
                return FeatureList;
            }
            catch (Exception ex)
            {
                return null;
            }

        }

        private async Task<List<OrderType>> GetOrderTypeList()
        {
            try
            {
                List<OrderType> OrderTypeList = new List<OrderType>();
                OrderTypeList = await EFAsyncExtensions.ToListAsync(iDashBoardData.OrderType);
                return OrderTypeList;
            }
            catch (Exception ex)
            {
                return null;
            }

        }

        private async Task<List<DeliveryPartner>> GetDeliveryPartnerList()
        {
            try
            {
                List<DeliveryPartner> DeliveryPartnerList = new List<DeliveryPartner>();
                DeliveryPartnerList = await EFAsyncExtensions.ToListAsync(iDashBoardData.DeliveryPartner);
                return DeliveryPartnerList;
            }
            catch (Exception ex)
            {
                return null;
            }

        }

        public async Task<List<Menu>> GetProductAsync()
        {
            try
            {
                List<Menu> MenuList = new List<Menu>();

                MenuList = await EFAsyncExtensions.ToListAsync(iDashBoardData.Menu);
                return MenuList;
            }
            catch(Exception ex)
            {
                return  null;
            }
            
        }

        public async Task<List<Orders>> GetAllOrderList()
        {
            try
            {
                List<Orders> OrderList = new List<Orders>();
                List<Orders> GetList = new List<Orders>();

                OrderList = await EFAsyncExtensions.ToListAsync(iDashBoardData.Orders);
                return OrderList;
            }
            catch (Exception ex)
            {
                return null;
            }

        }


        public async Task<List<Menu>> GetAllMenuWithDish()
        {
            try
            {
                List<Menu> MenuList = new List<Menu>();
                List<Dish> DishList = new List<Dish>();
                MenuList = await EFAsyncExtensions.ToListAsync(System.Linq.Queryable.Where(iDashBoardData.Menu, x=>x.IsAvailable == 1));
                DishList = await EFAsyncExtensions.ToListAsync(iDashBoardData.Dish);
                foreach (Menu menuitem in MenuList)
                {
                    menuitem.DishList = DishList.Where(x => x.MenuID == menuitem.MenuID).ToList();
                }

                return MenuList;
            }
            catch (Exception ex)
            {
                return null;
            }

        }


        public async Task<List<AppPagesforUI>> GetPageList()
        {
            try
            {
                List<AppPages> PageList = new List<AppPages>();
                List<AppPagesforUI> AppPagesforUIList = new List<AppPagesforUI>();
                List<AppFields> PageAppFields = new List<AppFields>();

                PageList = await EFAsyncExtensions.ToListAsync(iDashBoardData.AppPages);
                AppPagesforUIList = MapPage(PageList);
                PageAppFields = await EFAsyncExtensions.ToListAsync(iDashBoardData.AppFields);

                foreach (AppPagesforUI Page in AppPagesforUIList)
                {
                    Page.FieldList = PageAppFields.Where(x => x.PageId == Page.PageId).ToList();
                }

                return AppPagesforUIList;
            }
            catch (Exception ex)
            {
                return null;
            }

        }

        private List<AppPagesforUI> MapPage(List<AppPages> pageList)
        {
            List<AppPagesforUI> pageUI = new List<AppPagesforUI>();

            pageList.ForEach(x => pageUI.Add(new AppPagesforUI { PageId = x.PageId, Code = x.Code, Description = x.Description, Name = x.Name, Status = x.Status, TableName = x.TableName }));
            return pageUI;
        }

        public async Task<Menu> GetMenufromSearch(string SelectedCategory)
        {
            try
            {
                Menu Menudata = new Menu();
                Menudata = (await EFAsyncExtensions.ToListAsync(System.Linq.Queryable.Where(iDashBoardData.Menu, x => x.IsAvailable == 1))).FirstOrDefault(x=>x.MenuCode.ToLower() == SelectedCategory.ToLower());
                return Menudata;
            }
            catch (Exception ex)
            {
                return null;
            }
        }


        public async Task<List<FilterData>> GetFilterList()
        {
            try
            {
                List<FilterData> FilterList = new List<FilterData>();
                List<Filters> FilterFromDB = new List<Filters>();
                FilterFromDB = await EFAsyncExtensions.ToListAsync(System.Linq.Queryable.Where(iDashBoardData.Filters, x => x.Status == 1));
                
                foreach (Filters Filteritem in FilterFromDB.OrderBy(x => x.TabOrder).ToList())
                {
                    FilterList.Add(new FilterData { CSS = "",Selected = false, Code = Filteritem.Name, Name = Filteritem.Name });
                }

                FilterList[0].Selected = true;
                return FilterList;
            }
            catch (Exception ex)
            {
                return null;
            }

        }

        public async Task<List<FilterData>> GetFilterList(AppView View)
        {
            try
            {
                List<FilterData> FilterList = new List<FilterData>();
                List<Filters> FilterFromDB = new List<Filters>();
                FilterFromDB = await EFAsyncExtensions.ToListAsync(System.Linq.Queryable.Where(iDashBoardData.Filters, x => x.Status == 1 && x.PageCode == View.ToString()));

                foreach (Filters Filteritem in FilterFromDB.OrderBy(x => x.TabOrder).ToList())
                {
                    FilterList.Add(new FilterData { CSS = "", Selected = false, Code = Filteritem.Name, Name = Filteritem.Name });
                }

                FilterList[0].Selected = true;
                return FilterList;
            }
            catch (Exception ex)
            {
                return null;
            }

        }

        public async Task<List<Dish>> GetSelectedDishList(Menu SelectedMenu)
        {
            try
            {
                List<Dish> DishList = new List<Dish>();

                DishList = await EFAsyncExtensions.ToListAsync(iDashBoardData.Dish);

                DishList = DishList.Where(x => x.MenuID == SelectedMenu.MenuID && x.IsAvailble == 1).ToList();

                DishList.ForEach(x => x.Count = 0);

                return DishList;
            }
            catch (Exception ex)
            {
                return null;
            }

        }


        public async Task<List<Dish>> GetFilteredDishList(FilterData filterData, Menu SelectedMenu)
        {
            try
            {
                List<Dish> DishList = new List<Dish>();



                DishList = (await EFAsyncExtensions.ToListAsync(iDashBoardData.Dish)).Where(x=>x.MenuID == SelectedMenu.MenuID).ToList();

                if (filterData.Code != "All")
                {
                    DishList = DishList.Where(x => x.Type == (int)((DishType)Enum.Parse(typeof(DishType), filterData.Code)) && x.IsAvailble == 1).ToList();
                }

                return DishList;
            }
            catch (Exception ex)
            {
                return null;
            }

        }

        public async Task<List<UserInfo>> GetAllUserInfo()
        {
            try
            {
                List<UserInfo> UserList = new List<UserInfo>();

                UserList = (await EFAsyncExtensions.ToListAsync(iDashBoardData.UserInfo)).Where(x => x.IsActive == 1).ToList();
                return UserList;
            }
            catch (Exception ex)
            {
                return null;
            }

        }



        


        public async Task<PageView> GetAppPage(AppView SelectedPage)
        {
            try
            {
                AppPages RequestPage = new AppPages();
                PageView Page = new PageView();
                List<AppPages> AppPagesList = new List<AppPages>();
                List<AppFields> PageFieldsList = new List<AppFields>();

                AppPagesList = await EFAsyncExtensions.ToListAsync(iDashBoardData.AppPages);
                PageFieldsList = await EFAsyncExtensions.ToListAsync(iDashBoardData.AppFields);

                Page.Page = AppPagesList.FirstOrDefault(x => x.Code == SelectedPage.ToString());

                Page.Fields = PageFieldsList.Where(x => x.PageId == Page.Page.PageId).ToList().OrderBy(x => x.TabOrder).ToList();

                if(Page.Fields!=null && Page.Fields.Count > 0)
                    Page.Fields.ForEach(x => x.DisplayValue = string.Empty);

                switch(SelectedPage)
                {
                    case AppView.AddNewMenu:
                    case AppView.AddNewDish:
                        Page.Category = await EFAsyncExtensions.ToListAsync(iDashBoardData.MenuCategory);
                        Page.Cuisine = await EFAsyncExtensions.ToListAsync(iDashBoardData.Cuisine);
                        break;
                    case AppView.AddNewUser:
                        Page.UserRoles = (await EFAsyncExtensions.ToListAsync(iDashBoardData.UserRoles)).Where(x=>x.IsActive == 1).ToList();
                        break;
                    case AppView.AddNewInventoryFormula:
                        Page.Menu = (await EFAsyncExtensions.ToListAsync(iDashBoardData.Menu)).Where(x => x.RestaurantID == 1).ToList();
                        Page.Dish = await EFAsyncExtensions.ToListAsync(iDashBoardData.Dish);
                        Page.Inventory = (await EFAsyncExtensions.ToListAsync(iDashBoardData.Inventory)).Where(x => x.Status == 1).ToList();
                        break;
                }            

                return Page;
            }
            catch (Exception ex)
            {
                return null;
            }

        }

        public async Task<bool> SaveDetail(SystemState AppState, PageView PageDetails)
        {
            bool Return = false;
            switch (AppState.View)
            {
                case AppView.AddNewDish:
                    Return = await SaveNewDish(AppState, PageDetails);
                    break;
                case AppView.AddNewMenu:
                    Return = await SaveNewMenu(AppState, PageDetails);
                    break;
                case AppView.AddNewUser:
                    Return = await SaveNewUser(AppState, PageDetails);
                    break;
                case AppView.AddNewInventory:
                    Return = await SaveNewInventory(AppState, PageDetails);
                    break;
                case AppView.AddNewInventoryFormula:
                    Return = await SaveNewInventoryFormula(AppState, PageDetails);
                    break;
            }
            return Return;
        }

        private async Task<bool> SaveNewInventoryFormula(SystemState appState, PageView PageDetails)
        {

            try
            {
                InventoryFormula InventoryItem = new InventoryFormula();               
                foreach (AppFields Field in PageDetails.Fields)
                {
                    if (Field.DisplayValue != null && Field.DisplayValue.Trim() != string.Empty)
                    {
                        PropertyInfo propertyInfo = InventoryItem.GetType().GetProperty(Field.ColumnName);
                        propertyInfo.SetValue(InventoryItem, Convert.ChangeType(Field.DisplayValue, propertyInfo.PropertyType), null);
                    }
                }
                InventoryItem.FormulaName = "FRM-"+PageDetails.Dish.FirstOrDefault(x => x.DishID == InventoryItem.DishID).Name.ToString();
                iDashBoardData.Add(InventoryItem);
                await iDashBoardData.SaveChangesAsync();
                return true;

            }
            catch (Exception ex)
            {
                return false;
            }
        }

        private async Task<bool> SaveNewInventory(SystemState AppState, PageView PageDetails)
        {
            try
            {
                Inventory InventoryItem = new Inventory();
                foreach (AppFields Field in PageDetails.Fields)
                {
                    if (Field.DisplayValue != null && Field.DisplayValue.Trim() != string.Empty)
                    {
                        PropertyInfo propertyInfo = InventoryItem.GetType().GetProperty(Field.ColumnName);
                        propertyInfo.SetValue(InventoryItem, Convert.ChangeType(Field.DisplayValue, propertyInfo.PropertyType), null);
                    }
                }

                iDashBoardData.Add(InventoryItem);
                await iDashBoardData.SaveChangesAsync();
                return true;
            }
            catch(Exception ex)
            {
                return false;
            }
           

            return true;
        }

        private async Task<bool> SaveNewDish(SystemState AppState, PageView PageDetails)
        {
            try
            {
                Dish DishItem = new Dish();
                DishItem.MenuID = AppState.AddNewForSelectedMenu.MenuID;
                foreach (AppFields Field in PageDetails.Fields)
                {
                    if (Field.DisplayValue != null && Field.DisplayValue.Trim() != string.Empty)
                    {
                        PropertyInfo propertyInfo = DishItem.GetType().GetProperty(Field.ColumnName);
                        propertyInfo.SetValue(DishItem, Convert.ChangeType(Field.DisplayValue, propertyInfo.PropertyType), null);
                    }
                }

                iDashBoardData.Add(DishItem);
                await iDashBoardData.SaveChangesAsync();


            }
            catch (Exception ex)
            {

            }


            return true;
        }

        private async Task<bool> SaveNewUser(SystemState AppState, PageView PageDetails)
        {
            try
            {
                UserInfo User = new UserInfo();
                foreach (AppFields Field in PageDetails.Fields)
                {
                    if (Field.DisplayValue != null && Field.DisplayValue.Trim() != string.Empty)
                    {
                        PropertyInfo propertyInfo = User.GetType().GetProperty(Field.ColumnName);

                        if (propertyInfo.PropertyType.Name == FieldType.Boolean.ToString())
                        {
                            propertyInfo.SetValue(User, Convert.ToBoolean(Field.DisplayValue), null);
                        }
                        else
                        {
                            propertyInfo.SetValue(User, Convert.ChangeType(Field.DisplayValue, propertyInfo.PropertyType), null);
                        }

                    }
                }
                User.UserStatus = 1;
                User.RestaurantID = AppState.UserInfo.RestaurantID;
                iDashBoardData.Add(User);
                await iDashBoardData.SaveChangesAsync();


                if (AppSettings.Setting<string>(Key.Notify) == "true")
                {
                    string Message = "Hello " + User.UserName.ToString() + ", We are glad to add on our " + AppState.RestaurantInfo.Name + 
                                                " Restaurant. Please login below link to complete the registration " + AppSettings.Setting<string>(Key.RestaurantLoginUrl + AppSettings.Setting<string>(Key.Deployment)) + AppSettings.Setting<string>(Key.RegisterURl); 
                    iNotification.SentMessage(new NotificationModel { To = User.PhoneNumber, Message = Message });
                }

            }
            catch (Exception ex)
            {

            }


            return true;
        }


        private async Task<bool> SaveNewMenu(SystemState AppState, PageView PageDetails)
        {
            try
            {
                Menu MenuItem = new Menu();
                foreach (AppFields Field in PageDetails.Fields)
                {
                    if (Field.DisplayValue != null && Field.DisplayValue.Trim() != string.Empty)
                    {
                        PropertyInfo propertyInfo = MenuItem.GetType().GetProperty(Field.ColumnName);

                        if(propertyInfo.PropertyType.Name == FieldType.Boolean.ToString())
                        {
                            propertyInfo.SetValue(MenuItem, Convert.ToBoolean(Field.DisplayValue), null);
                        }
                        else
                        {
                            propertyInfo.SetValue(MenuItem, Convert.ChangeType(Field.DisplayValue, propertyInfo.PropertyType), null);
                        }
                       
                    }
                }

                iDashBoardData.Add(MenuItem);
                await iDashBoardData.SaveChangesAsync();


            }
            catch (Exception ex)
            {

            }


            return true;
        }


        public async Task<InvoiceDetail> SubmitOrder(SystemState AppState, OrderDetail OnSelectedOrder)
        {
            InvoiceDetail InvoiceInfo = new InvoiceDetail();  
            try
            {
                
                OnSelectedOrder.OrderForDB.RestaurantID = (AppState.UserInfo != null) ? Convert.ToInt32(AppState.UserInfo.RestaurantID) : 0;
                OnSelectedOrder.OrderForDB.Address = "";
                OnSelectedOrder.OrderForDB.UserId = 1;
                OnSelectedOrder.OrderForDB.OfferId = 0;
                OnSelectedOrder.OrderForDB.InoviceNo = "CCIN-"+RandomGenerator.Number().ToString();
                string CreateTime = Convert.ToDateTime(DateTime.Today).ToString("MM/dd/yyyy");

                OnSelectedOrder.OrderForDB.Created = CreateTime;
                OnSelectedOrder.OrderForDB.Modified = CreateTime;

                switch (OnSelectedOrder.OrderForDB.OrderType)
                {
                    case "Dinning ":
                    case "TakeAway":
                        OnSelectedOrder.OrderForDB.Amount = Convert.ToInt32(OnSelectedOrder.TotalPrice);
                        break;
                    case "Swiggy":
                    case "StoreWings":
                    case "Zomato":
                        OnSelectedOrder.OrderForDB.Amount = Convert.ToInt32(OnSelectedOrder.PartnerTotalPrice);
                        OnSelectedOrder.OrderForDB.CustomerName = OnSelectedOrder.OrderForDB.OrderType;
                        OnSelectedOrder.OrderForDB.CustomerPhone = string.Empty;
                        break;
                }

                
                OnSelectedOrder.OrderForDB.OrderStatus = (long)OrderStatus.Pending;
                OnSelectedOrder.OrderForDB.PaymentStatus = (long)PaymentStatus.Pending;

                iDashBoardData.Add(OnSelectedOrder.OrderForDB);
                await iDashBoardData.SaveChangesAsync();

                List<Orders> UpdatedOrderList = await EFAsyncExtensions.ToListAsync(iDashBoardData.Orders);
                Orders UpdatedOrder = UpdatedOrderList.FirstOrDefault(x => x.Created == CreateTime);

                foreach(Dish SelectedDish in OnSelectedOrder.OrderList)
                {
                    OrderItems CreatedItem = new OrderItems();
                    CreatedItem.MenuId = SelectedDish.MenuID;
                    CreatedItem.DishId = SelectedDish.DishID;
                    CreatedItem.OrderId = UpdatedOrder.OrderId;
                    switch (OnSelectedOrder.OrderForDB.OrderType)
                    {
                        case "Dinning ":
                        case "TakeAway":
                            CreatedItem.SoldPriceofDish = Convert.ToDouble(SelectedDish.Price);
                            break;
                        case "Swiggy":
                        case "StoreWings":
                        case "Zomato":
                            CreatedItem.SoldPriceofDish = Convert.ToDouble(SelectedDish.PartnerPrice);
                            break;
                    }
                    CreatedItem.Name = SelectedDish.Name;
                    CreatedItem.Quantity = SelectedDish.Count;
                    CreatedItem.Message = string.Empty;
                    iDashBoardData.Add(CreatedItem);

                }

                await iDashBoardData.SaveChangesAsync();

                InvoiceInfo.CurrentOrder = UpdatedOrder;
                InvoiceInfo.Orderitemlist = await EFAsyncExtensions.ToListAsync(System.Linq.Queryable.Where(iDashBoardData.OrderItems, x => x.OrderId == UpdatedOrder.OrderId));

                UpdateInventoryInfo(InvoiceInfo.Orderitemlist);

                List<Restaurant> SelectedRestaurant = await EFAsyncExtensions.ToListAsync(System.Linq.Queryable.Where(iDashBoardData.Restaurant, x => x.IsActive == 1));
                InvoiceInfo.RestaurantInfo = SelectedRestaurant.FirstOrDefault(x => x.RestaurantID == "1");
                List<Address> addresslist = await EFAsyncExtensions.ToListAsync(System.Linq.Queryable.Where(iDashBoardData.Address, x => x.IsActive == 1));
                InvoiceInfo.Address = addresslist.FirstOrDefault(x => x.RestaurantID.ToString() == InvoiceInfo.RestaurantInfo.RestaurantID);

                string Message = "Thanks" + OnSelectedOrder.OrderForDB.CustomerName + " for choosing Cinema's Cafe. We will deliver your order hot & fresh at the earliest|Order no. 254 |Amount:₹." + OnSelectedOrder.TotalPrice;

                if(AppSettings.Setting<string>(AppConstants.Notify) == "true")
                       iNotification.SentMessage(new NotificationModel { To = OnSelectedOrder.OrderForDB.CustomerPhone, Message = Message });
            }
            catch (Exception ex)
            {

            }
            return InvoiceInfo;
        }

        private async void UpdateInventoryInfo(List<OrderItems> orderitemlist)
        {
            if(orderitemlist != null)
            {
                foreach(OrderItems item in orderitemlist)
                {
                    InventoryFormula formula = await EFAsyncExtensions.FirstOrDefaultAsync(iDashBoardData.InventoryFormula, x => x.DishID == item.DishId);
                    if (formula != null)
                    {
                        Inventory inventoryitem = await EFAsyncExtensions.FirstOrDefaultAsync(iDashBoardData.Inventory, x => x.InventoryID == formula.InventoryID);

                        inventoryitem.Count = (int)(inventoryitem.Count - (formula.Quanty * item.Quantity));

                        iDashBoardData.Update(inventoryitem);
                        await iDashBoardData.SaveChangesAsync();
                    }

                }
            }
        }

        public async Task<bool> CreateNewPage(SystemState AppState, AppPages Page)
        {
            try
            {
                if (Page != null)
                {
                    iDashBoardData.Add(Page);
                    await iDashBoardData.SaveChangesAsync();
                    return true;
                }
                else
                {
                    return false;
                }
            }
            catch(Exception ex)
            {
                return false;
            }
          
        }

        public async Task<bool> CreateNewFields(SystemState AppState, AppFields Fields)
        {
            try
            {
                if (Fields != null)
                {
                    Fields.AppFieldId = string.Empty;
                    Fields.ReadOnly = false;
                    Fields.Required = true;
                    iDashBoardData.Add(Fields);
                    await iDashBoardData.SaveChangesAsync();
                    return true;
                }
                else
                {
                    return false;
                }
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        public async Task<bool> EditDish(SystemState AppState, Dish SelectedDish)
        {
            try
            {
                if (SelectedDish != null)
                {                    
                    iDashBoardData.Update(SelectedDish);
                    await iDashBoardData.SaveChangesAsync();
                    return true;
                }
                else
                {
                    return false;
                }
            }
            catch (Exception ex)
            {
                return false;
            }
        }

        #endregion

        private List<Menu> LoadMenuList()
        {
            List<Menu> MenuList = new List<Menu>();

            MenuList.Add(new Menu { Name = "Big Burgers", Image = "/images/pictures/Product/Burger.png", Description = "The world's favorite Indian burger!", BannerImage = "cinemacafe", ImageType = ImageType.Image });
            MenuList.Add(new Menu { Name = "SandWitchs", Image = "/images/pictures/Product/SandWitch.png", Description = "Wide Range of Sandwitch for you", BannerImage = "Sandwitch", ImageType = ImageType.Image });
            MenuList.Add(new Menu { Name = "Fresh Pizzas", Image = "/images/pictures/Product/pizza.png", ImageType = ImageType.Image });
            MenuList.Add(new Menu { Name = "French Fries", Image = "/images/pictures/Product/FrenchFries.png", ImageType = ImageType.Image });
            MenuList.Add(new Menu { Name = "Nuggets", Image = "fas fa-cookie-bite color-brown-dark fa-2x", ImageType = ImageType.Fontawesome });
            MenuList.Add(new Menu { Name = "Momos", Image = "/images/pictures/Product/momos.png", ImageType = ImageType.Image });
            MenuList.Add(new Menu { Name = "Ice Creams", Image = "/images/pictures/Product/icecream.jpg", ImageType = ImageType.Image });
            MenuList.Add(new Menu { Name = "MilkShakes", Image = "/images/pictures/Product/milkshake.png", ImageType = ImageType.Image });

            return MenuList;

        }

    }
}
