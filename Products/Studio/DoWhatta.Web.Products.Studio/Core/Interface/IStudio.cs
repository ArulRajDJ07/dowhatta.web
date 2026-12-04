using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DoWhatta.Web.Products.Studio.Core.Entities;

namespace DoWhatta.Web.Products.Studio.Core.Interface
{
	public  interface IStudio
	{
		public Task<StudioProduct> GetProduct();
	}
}
