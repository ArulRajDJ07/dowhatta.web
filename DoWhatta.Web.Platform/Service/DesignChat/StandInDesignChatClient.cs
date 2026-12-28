using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace DoWhatta.Web.Platform.Service.DesignChat
{
    /// <summary>
    /// Scripted stand-in used until the chat API is on. It plays one fixed conversation (a Site Visits feature) so the
    /// panel and the canvas can be built and shown. It writes nothing anywhere.
    /// </summary>
    public class StandInDesignChatClient : IDesignChatClient
    {
        public Task<DesignChatConfig> GetConfigAsync(int productId) =>
            Task.FromResult(new DesignChatConfig { Available = true, Provider = "standin" });

        public async Task<DesignChatReply> AskAsync(int productId, DesignChatRequest request)
        {
            await Task.Delay(500);
            var turn = request.Messages.Count(m => m.Role == "user");
            switch (turn)
            {
                case <= 1:
                    return Ask("Who will use Site Visits?", "Field Partners add them, Owners read them", "Everyone");
                case 2:
                    return Proposal("I added a Site Visits feature. What should one visit record?",
                        "Site Visits feature", Feature(),
                        "Apartment, date, notes, photos", "Same, plus a status (Planned, Done)");
                case 3:
                    return Proposal("I made two pages and their sections. Where should it appear in the app menu?",
                        "Site Visits with two pages", Feature().Concat(Pages()).ToList(),
                        "Under WORK, next to My Tasks", "Make a new category");
                case 4:
                    return Proposal("I added two menus under WORK. Last question: who can do what?",
                        "Site Visits with pages and menus", Feature().Concat(Pages()).Concat(Menus()).ToList(),
                        "Field Partner adds and reads, Owner reads", "Owner can edit too");
                default:
                    return Proposal("That is everything. Nothing is saved yet. Review the changes when you are ready.",
                        "Site Visits with pages, menus and roles",
                        Feature().Concat(Pages()).Concat(Menus()).Concat(Roles()).ToList());
            }
        }

        public async Task<DesignChatAcceptOutcome> AcceptAsync(int productId, DesignChatAcceptRequest request)
        {
            await Task.Delay(500);
            var ids = new Dictionary<string, int>();
            var n = 9000;
            foreach (var i in request.Items) ids[i.Ref] = n++;
            return new DesignChatAcceptOutcome { Accepted = new DesignChatAccepted { CreatedIds = ids } };
        }

        private static DesignChatReply Ask(string text, params string[] choices) => new()
        {
            Reply = text,
            Question = new DesignChatQuestion { Text = text, Choices = choices.ToList() }
        };

        private static DesignChatReply Proposal(string text, string summary, List<DesignChatItem> items, params string[] choices)
        {
            for (var i = 0; i < items.Count; i++) items[i].Sequence = i + 1;
            return new DesignChatReply
            {
                Reply = text,
                Question = choices.Length == 0 ? null : new DesignChatQuestion { Text = text, Choices = choices.ToList() },
                Proposal = new DesignChatProposal { Summary = summary, Items = items }
            };
        }

        private static DesignChatItem Item(string kind, string @ref, string? parent, string name, object payload) => new()
        {
            Kind = kind, Ref = @ref, DisplayName = name,
            Parent = parent == null ? null : new DesignChatParent { Kind = parent.StartsWith("feature") ? "feature" : parent.StartsWith("page") ? "page" : "section", Ref = parent },
            Payload = JsonSerializer.SerializeToElement(payload)
        };

        private static List<DesignChatItem> Feature() => new()
        {
            Item("AddFeature", "feature", null, "Site Visits", new { featureName = "Site Visits", featureCode = "site-visits" })
        };

        private static List<DesignChatItem> Pages() => new()
        {
            Item("AddPage", "page-add", "feature", "Add Visit", new { pageTitle = "Add Visit", slug = "site-visits/add" }),
            Item("AddSection", "sec-details", "page-add", "Visit details", new { pageTitle = "Visit details", fields = 4 }),
            Item("AddSection", "sec-photos", "page-add", "Photos", new { pageTitle = "Photos", fields = 1 }),
            Item("AddPage", "page-list", "feature", "My Visits", new { pageTitle = "My Visits", slug = "site-visits/list" }),
            Item("AddSection", "sec-list", "page-list", "Visit list", new { pageTitle = "Visit list", fields = 5 })
        };

        private static List<DesignChatItem> Menus() => new()
        {
            Item("AddMenuItem", "menu-add", "feature", "Add Visit", new { name = "Add Visit", category = "WORK" }),
            Item("AddMenuItem", "menu-list", "feature", "My Visits", new { name = "My Visits", category = "WORK" })
        };

        private static List<DesignChatItem> Roles() => new()
        {
            Item("GrantRoleAccess", "role-fp", "feature", "Field Partner", new { role = "Field Partner", canEdit = true }),
            Item("GrantRoleAccess", "role-owner", "feature", "Owner", new { role = "Owner", canEdit = false })
        };
    }
}
