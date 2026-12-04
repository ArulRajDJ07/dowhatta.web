using System.Reflection;

namespace DoWhatta.Web.Studio.Components
{
    public class ProductConfiguration
    {
        public List<Assembly> Assemblies { get; set; } = new();
        public Type? DefaultLayout { get; set; } = typeof(Layout.MainLayout);
    }
}
