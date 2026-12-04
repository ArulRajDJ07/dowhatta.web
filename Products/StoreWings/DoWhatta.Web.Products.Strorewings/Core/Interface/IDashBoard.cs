using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DoWhatta.Web.Products.StoreWings.Core.Model;
using Higgs.Blazor;

namespace DoWhatta.Web.Products.StoreWings.Core.Interface
{
    public interface IDashBoard
    {
        public  Task<RestaurantInfo> GetRestaurant(string UserName);
        public Task<List<Feature>> GetFeatureList(UserInfo UserName);
        public Task<List<Dish>> GetSelectedDishList(Menu SelectedCategory);
        public Task<List<FilterData>> GetFilterList(AppView View);
        public Task<Menu> GetMenufromSearch(string SelectedCategory);
        public Task<List<Menu>> GetAllMenuWithDish();
        public Task<List<UserInfo>> GetAllUserInfo();
        public Task<List<Dish>> GetFilteredDishList(FilterData filterData, Menu SelectedMenu);
        public Task<PageView> GetAppPage(AppView View);
        public Task<bool> SaveDetail(SystemState AppState, PageView PageDetails);
        public Task<bool> CreateNewPage(SystemState AppState, AppPages Page);
        public Task<bool> CreateNewFields(SystemState AppState, AppFields Fields);
        public Task<bool> EditDish(SystemState AppState, Dish SelectedDish);
        public Task<InvoiceDetail> SubmitOrder(SystemState AppState, OrderDetail OnSelectedDish);

    }
}
