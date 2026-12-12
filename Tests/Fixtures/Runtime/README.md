# Runtime fixtures

Responses of the Product API runtime endpoints, saved on 2026-12-12 to test the web app's runtime code (Stage 3)
without a running API. Organization 1, product 1, published snapshot id 7.

**Source:** the `dowhatta.api-main-v5` copy of the API (Platform API on http://localhost:5015, Product API on
http://localhost:5016), local database. Test users all use the local test password.

| File | Endpoint | User (phone) | Roles | Landing route |
|---|---|---|---|---|
| `context.admin.mobile.json` | `runtime/context?platform=Mobile` | the local Admin user | Admin | `onboarding/role` (the Admin landing is a Portal page) |
| `context.admin.portal.json` | `runtime/context?platform=Portal` | Admin | Admin | `admin/dashboard` |
| `context.field-partner.mobile.json` | `runtime/context?platform=Mobile` | FieldPartner (9990000001) | FieldPartner | `home/field-partner` |
| `context.apartment-partner.mobile.json` | `runtime/context?platform=Mobile` | ApartmentPartner (9990000002) | ApartmentPartner | `home/apartment-partner` |
| `context.brand-partner.mobile.json` | `runtime/context?platform=Mobile` | BrandPartner (9990000003) | BrandPartner | `brand/dashboard` |
| `context.no-role.mobile.json` | `runtime/context?platform=Mobile` | No Role Test (9990000009) | none (role key `0`) | `onboarding/role` |
| `snapshot.org1.json` | `runtime/snapshot/active` | Admin | | |
| `snapshot.public.org1.json` | `runtime/public/snapshot` (no token) | signed out | | |

## Known API behaviour

`runtime/context?platform=Portal` answers **500** for every user with no Portal page (FieldPartner,
ApartmentPartner, BrandPartner, no role):
`SnapshotValidationException: LandingRoute is undefined and navigation has no routable items`
(`RuntimeContextService.ResolveLanding`). The web app has to treat that as "no pages for this user" (task 3.6)
until the API returns an empty context instead.

## Refreshing

Re-run the dump against a running API and replace the files; keep the file names. Never save tokens here.
