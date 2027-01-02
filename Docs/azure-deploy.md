# Azure beta: web app in Konnet mode

The host is `DoWhatta.Web.Studio`. Which product it runs is a setting, so one build serves Konnet or Studio. Set these as App Service application settings (double underscore for `:`), not in the repo:

| Setting | Value |
|---|---|
| `DoWhattaAPISetting__BaseUrl` | `https://<platform-app>.azurewebsites.net/api/platform/` |
| `DoWhattaAPISetting__TokenUrl` | `.../api/platform/user/acquiretoken` |
| `DoWhattaAPISetting__RefreshTokenUrl` | `.../api/platform/user/refreshtoken` |
| `DoWhattaRuntime__ProductApiBaseUrl` | `https://<product-app>.azurewebsites.net/` |
| `ProductSettings__ProductVariant` | `KonnetIn` (set to the Studio variant to run Studio) |
| `ProductSettings__OrganizationId` / `ProductId` | the Konnet ids on the new database |
| `ProductSettings__Environment` | `Production` |
| `ASPNETCORE_ENVIRONMENT` | `Production` |

The committed `appsettings.json` still points at the old `dowhatta-api.azurewebsites.net` host, so these settings must be set before the first start. In the App Service turn on **Web sockets** (Blazor Server) and leave ARR affinity on. Also set `ClientCredentials` values only as settings.

Deploy: Actions > Deploy web to Azure > Run workflow (needs the repository variables at the top of the workflow file).

## Deploying Studio

Run the same workflow with **web_app** set to the Studio App Service (e.g. `dowhatta-studio`); empty keeps `AZURE_WEB_APP` (Konnet). On that app set `ProductSettings__ProductVariant` to `Studio`, the same API address settings as above, and `ProductSettings__ProductId`/`OrganizationId` for the Studio product. Only the named app is stopped and restarted. Do not share the address before sign-in and admin-only access are confirmed.
