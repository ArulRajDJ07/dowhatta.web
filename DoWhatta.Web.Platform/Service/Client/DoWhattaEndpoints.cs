using System.Runtime.InteropServices;

namespace C365Connector.Web.Service.AdminService.Client
{
    public static class DoWhattaEndpoints
    {
        public static class WebHooks
        { 
            public static class Organization
            {
                public static string GetWebhookStatusByOrganization =>
                    "configurecompany/webhook?Organization={0}";
            }
        }

        public static class Identity
        {
            public static class Authentication
            {
                public static string GetToken =>
                    "configurecompany/webhook?Organization={0}";
            }
        }

        public static class Platform
        {
            public static class Organization
            {
                public static string GetWebhookStatusByOrganization =>
                    "configurecompany/webhook?Organization={0}";
            }

            /// <summary>Publishing lives under api/studio, not api/platform: build the URL with StudioUrl.</summary>
            public static class Publishing
            {
                public static string Validate => "publishing/validate/{0}";
                public static string Publish => "publishing/publish/{0}";
            }

            public static class ProductNavigation
            {
                public static string GetProductNavigation =>
                    "productnavigation/studio/menu?productId={0}";
            }

            public static class Product
            {
                public static string GetAllProductsByOrganization =>
                    "product/{0}/org";
                public static string GetAllProducts => "product/getall";
                public static string UpdateProduct => "product/{0}";
                // License validation: see LicenseClient ("licensemanagement/validate?key={0}", anonymous).
                public static string GetProductInfo =>
                    "product/{1}?organizationId={0}";
            }

            public static class Feature
            {
                public static string GetAllFeatureByProduct =>
                    "productfeature/{0}/feature";
                public static string UpdateFeature => "productfeature/{0}";
            }

            public static class Page
            {
                public static string GetAllPageByFeature =>
                    "featurepages/{0}/feature";

                public static string GetPageDetails =>
                    "featurepages/{0}/Page/{1}";
                
                public static string UpdatePage => "featurepages/{0}";
            }

            public static class Sections
            {
                public static string GetAllSectionByPage =>
                    "pagesection/{0}/featurepage";
                
                public static string UpdateSection => "pagesection/{0}";

                public static string GetSectionDetails =>
                    "pagesection/{0}/featurepage/0";
            }

            public static class Fields
            {
                public static string GetAllFieldseBySections =>
                    "pagefield/{0}/pagesection";
            }
        }

    }
}

