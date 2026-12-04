using Higgs.Blazor.Icon;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DoWhatta.Web.Products.Studio.Core.Entities;
using DoWhatta.Web.Products.Studio.Core.Interface;
using DoWhatta.Web.Platform.Service.Entitlement;
using DoWhatta.Platform.DTO.Features.ProductNavigations.Models;
using DoWhatta.Platform.Entities;

namespace DoWhatta.Web.Products.Studio.Core.Services
{
    public class StudioServices : IStudio
    {
        #region Fields

        private IEntitlementService LicenseService { get; }

        #endregion

        #region Constructor

        public StudioServices(IEntitlementService entitlementService)
        {
            LicenseService = entitlementService;
        }

        #endregion

        #region Public Methods

        public async Task<StudioProduct> GetProduct()
        {
            try
            {
                var studioPlatform = new StudioProduct
                {
                    Product = Higgs.Blazor.Theme.Products.appstudio
                };

                var navMenu = await LicenseService.GetProductNavigation(4);

                if (navMenu?.NavMenuList == null || navMenu.NavMenuList.Count == 0)
                {
                    navMenu = CreateFallbackMenu();
                }

                studioPlatform.Navigation.NavMenu = navMenu;

                return studioPlatform;
            }
            catch
            {
                throw;
            }
        }

        private NavMenu CreateFallbackMenu()
        {
            return new NavMenu
            {
                NavMenuList = new List<NavMenuItem>
                {
                    new NavMenuItem
                    {
                        Name = "Dashboard",
                        Icon = "fas fa-tachometer-alt",
                        Path = "/dashboard",
                        Type = NavigationType.Menu,
                        SubCategory = new List<SubNavMenuItem>
                        {
                            new SubNavMenuItem { Name = "Overview", Path = "/dashboard" },
                            new SubNavMenuItem { Name = "Products", Path = "/products" }
                        }
                    },
                    new NavMenuItem
                    {
                        Name = "Products",
                        Icon = "fas fa-box",
                        Path = "/products",
                        Type = NavigationType.Menu
                    },
                    new NavMenuItem
                    {
                        Name = "Features",
                        Icon = "fas fa-star",
                        Path = "/features",
                        Type = NavigationType.Menu
                    },
                    new NavMenuItem
                    {
                        Name = "Settings",
                        Icon = "fas fa-cog",
                        Path = "/settings",
                        Type = NavigationType.Menu
                    }
                }
            };
        }

        #endregion
    }
}
