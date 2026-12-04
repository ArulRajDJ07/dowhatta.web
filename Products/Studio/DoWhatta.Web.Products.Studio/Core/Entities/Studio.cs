using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DoWhatta.Platform.DTO.Features.ProductNavigations.Models;
using Higgs.Blazor.Theme;

namespace DoWhatta.Web.Products.Studio.Core.Entities
{
	public class StudioProduct
    {
		public StudioProduct()
		{
			Navigation = new Navigation();
		}
		public string ProductID { get; set; }
		public Higgs.Blazor.Theme.Products Product { get; set; }		
		public Navigation Navigation { get; set; }
	}
	public class Navigation
	{
		public Navigation()
		{
			NavMenu = new NavMenu();
			Menu = new Menu();
		}
		public NavMenu NavMenu { get; set; }
		public Menu Menu { get; set; }
	}
	//public class NavMenu
	//{
	//	public NavMenu()
	//	{
	//		NavMenuList = new List<NavMenuItem>();
	//	}
	//	public List<NavMenuItem> NavMenuList { get; set; }
	//}
	//public class NavMenuItem
	//{
	//	public NavigationType Type { get; set; }
	//	public string Name { get; set; }
	//	public string Icon { get; set; }
	//	public string Path { get; set; }
	//	public bool IsHasChild { get; set; }
	//	public List<SubNavMenuItem> SubCategory { get; set; }

	//}

	//public class SubNavMenuItem
	//{
	//	public string Name { get; set; }
	//	public string Path { get; set; }
	//}

	public class Menu
	{

	}


}
