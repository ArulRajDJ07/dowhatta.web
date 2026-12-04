using DoWhatta.Platform.DTO.Features.ProductNavigations.Models;
using DoWhatta.Platform.Entities;
using DoWhatta.Web.Products.Studio.Core.Entities;
using Higgs.Blazor.Icon;
using System.Collections.Generic;

namespace DoWhatta.Web.Products.Studio.Core.Services
{
    public static class StudioNavMenuBuilder
    {
        public static List<NavMenuItem> Build()
        {
            return new List<NavMenuItem>
        {
            #region Main

            new NavMenuItem
            {
                Type = NavigationType.Category,
                Name = "Main",
                Icon = FontAwesomeIcons.Home
            },
            new NavMenuItem
            {
                Type = (DoWhatta.Platform.Entities.NavigationType) NavigationType.Menu,
                Name = "Dashboard",
                Icon = FontAwesomeIcons.TachometerAlt,
                Path = "/studio/dashboard"
            },

            #endregion

            #region Studio

            new NavMenuItem
            {
                Type = (DoWhatta.Platform.Entities.NavigationType) NavigationType.Category,
                Name = "Studio",
                Icon = FontAwesomeIcons.LayerGroup
            },
            new NavMenuItem
            {
                Type = (DoWhatta.Platform.Entities.NavigationType) NavigationType.Menu,
                Name = "Builder",
                Icon = FontAwesomeIcons.Tools,
                IsHasChild = true,
                SubCategory = new List<SubNavMenuItem>
                {
                    new() { Name = "Create",   Path = "/studio/builder/create" },
                    new() { Name = "Workflow", Path = "/studio/builder/workflow" },
                    new() { Name = "Forms",    Path = "/studio/builder/forms" },
                    new() { Name = "Widget",   Path = "/studio/builder/widgets" }
                }
            },

            #endregion

            #region Workspace

            new NavMenuItem
            {
                Type = (DoWhatta.Platform.Entities.NavigationType) NavigationType.Category,
                Name = "WorkSpace",
                Icon = FontAwesomeIcons.Briefcase
            },
            new NavMenuItem
            {
                Type = (DoWhatta.Platform.Entities.NavigationType)NavigationType.Menu,
                Name = "Projects",
                Icon = FontAwesomeIcons.ProjectDiagram,
                IsHasChild = true,
                SubCategory = new List<SubNavMenuItem>
                {
                    new() { Name = "Draft",       Path = "/studio/projects/draft" },
                    new() { Name = "In-Progress", Path = "/studio/projects/progress" },
                    new() { Name = "Completed",   Path = "/studio/projects/completed" },
                    new() { Name = "In-Review",   Path = "/studio/projects/review" },
                    new() { Name = "Published",   Path = "/studio/projects/published" }
                }
            },

            #endregion

            #region Innovation

            new NavMenuItem
            {
                Type = (DoWhatta.Platform.Entities.NavigationType) NavigationType.Category,
                Name = "Innovation",
                Icon = FontAwesomeIcons.Lightbulb
            },
            new NavMenuItem
            {
                Type = (DoWhatta.Platform.Entities.NavigationType) NavigationType.Menu,
                Name = "AI Builder",
                Icon = FontAwesomeIcons.Brain,
                IsHasChild = true,
                SubCategory = new List<SubNavMenuItem>
                {
                    new() { Name = "Idea",      Path = "/studio/ai/idea" },
                    new() { Name = "Prototype", Path = "/studio/ai/prototype" }
                }
            },

            #endregion

            #region Products

            new NavMenuItem
            {
                Type = (DoWhatta.Platform.Entities.NavigationType) NavigationType.Category,
                Name = "Available Products",
                Icon = FontAwesomeIcons.ThLarge
            },
            new NavMenuItem
            {
                Type = (DoWhatta.Platform.Entities.NavigationType) NavigationType.Menu,
                Name = "Products",
                Icon = FontAwesomeIcons.Cubes,
                IsHasChild = true,
                SubCategory = new List<SubNavMenuItem>
                {
                    new() { Name = "Konnet",    Path = "/studio/products/konnet" },
                    new() { Name = "Studio",    Path = "/studio/products/studio" },
                    new() { Name = "FieldNote", Path = "/studio/products/fieldnote" },
                    new() { Name = "BeWell",    Path = "/studio/products/bewell" }
                }
            },

            #endregion

            #region Integration

            new NavMenuItem
            {
                Type = (DoWhatta.Platform.Entities.NavigationType) NavigationType.Category,
                Name = "Integration Hub",
                Icon = FontAwesomeIcons.Plug
            },
            new NavMenuItem
            {
                Type = (DoWhatta.Platform.Entities.NavigationType) NavigationType.Menu,
                Name = "Integration",
                Icon = FontAwesomeIcons.ShareAlt,
                IsHasChild = true,
                SubCategory = new List<SubNavMenuItem>
                {
                    new() { Name = "Webhooks",    Path = "/studio/integration/webhooks" },
                    new() { Name = "Integration", Path = "/studio/integration/connectors" },
                    new() { Name = "API",         Path = "/studio/integration/api" }
                }
            }

            #endregion
        };
        }
    }


}