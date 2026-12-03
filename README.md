# Hostpanel VirtFusion plugin

[Hostpanel](https://github.com/innovayse/hostpanel) |
[Documentation](https://hostpanel.innovayse.com/docs/)

A virtual server plugin for [Hostpanel](https://github.com/innovayse/hostpanel) that runs KVM servers on a VirtFusion
Control Server. It is owned and published by Innovayse. It is an external plugin: a separate .NET class library that
references only the published `Hostpanel.Sdk` package and implements `IVirtualServerPlugin`, `IVirtualServerListPlugin`,
`IVirtualServerLocationPlugin` and `IVirtualServerPowerOffPlugin`. It is not part of the host.

- Plugin id: `virtfusion`, type `Provisioning`, capabilities `virtualServer`, `virtualServerList`,
  `virtualServerLocations`, `virtualServerConsole` and `virtualServerPowerOff`, server module `virtfusion`, minimum host version 0.12.0, manifest
  version 2.
- SDK: `Hostpanel.Sdk` **3.19.0** from nuget.org, pinned in `Directory.Packages.props`.
- Target: `net8.0`.
- VirtFusion: the API as documented at <https://docs.virtfusion.com/api/> for VirtFusion 7.1.0. The template list
  (`GET /media/templates`), the user's relation strings and the 404 of a build need 7.1.0 or later.
- License: proprietary, all rights reserved by Innovayse (see `LICENSE`).

> **Tested against a real VirtFusion Control Server: no.** Every call, member and status below was checked against
> VirtFusion's official API documentation, and the tests run against reply bodies copied from it. The plugin has not been
> run against a live Control Server yet; see "Assumptions to verify against a real Control Server".

## What it does

One plugin instance serves every VirtFusion Control Server. The host sends the server record with each call and the
plugin keeps no state. The provisioning reference of a virtual server is its VirtFusion server id. A plan is a VirtFusion
package, named by its id (for example `3`); an image is an operating system template, named by its id; a location is a
hypervisor group, named by its id.

| Host operation | VirtFusion API call | Notes |
|---|---|---|
| Create | `GET /users/{relation}/byExtRelation?relStr=true`, `GET /servers/user/{userId}`, `GET /packages`, `GET /media/templates/fromServerPackageSpec/{packageId}`, `GET /compute/hypervisors/groups`, `POST /users`, `POST /servers`, `PUT /servers/{id}/modify/name`, `POST /servers/{id}/build` | See "The create" below. |
| Start | `POST /servers/{id}/power/boot` | A suspended server is refused with `AccessDenied` before any call. |
| Stop | `POST /servers/{id}/power/shutdown` | A graceful shutdown: the guest is asked to shut down. A suspended server (already off) is `AlreadyApplied`. |
| Power off | `POST /servers/{id}/power/poweroff` | A hard power off without asking the guest (`IVirtualServerPowerOffPlugin`); a suspended server is `AlreadyApplied`. |
| Reboot | `POST /servers/{id}/power/restart` | A suspended server is refused with `AccessDenied`. |
| Suspend, unsuspend | `POST /servers/{id}/suspend`, `.../unsuspend` | VirtFusion's own suspension, which powers the server off and locks every power action. The `suspended` member is read first, so a repeat is `AlreadyApplied`; a 409 "already suspended" is `AlreadyApplied` too. No reason is sent. Unsuspend does not power the server on. |
| Terminate | `DELETE /servers/{id}` | Deletes now (no `delay`). A 404 with VirtFusion's error body, or a reference the plugin never issued, is `AlreadyApplied`. A 423 (Do Not Disturb mode) is refused with `Other`: the server still exists. |
| Rebuild | `GET /servers/{id}` only | `NotSupported` for a server that exists, `NotFound` otherwise. See "VirtFusion limits". |
| Change plan | `GET /packages`, `PUT /servers/{id}/package/{packageId}` with `{}` | Every resource follows the package (VirtFusion's default for an omitted flag). A plan that is not an enabled package is `PackageUnknown`. |
| Reset root password | `POST /servers/{id}/resetPassword` with `{"user":"root","sendMail":false}` | Answers the `expectedPassword` VirtFusion will set. The password the host asked for is never sent. |
| Console | `GET /users/{ownerId}`, `POST /users/{relation}/serverAuthenticationTokens/{id}?relStr=true` | A single-use address that signs the server's owner into the VirtFusion client area on the server's page, where its VNC console is, with the expiry VirtFusion gives (60 seconds in its example). Needs a commercial licence: a 422 is `NotSupported`. An owner the plugin did not create (no `hostpanel-` relation string) is refused with `Other`. |
| Usage | `GET /servers/{id}`, `GET /servers/{id}/traffic` | Memory and disk of the server's resources, and the bytes and allowance (blocks included, in VirtFusion's own gigabyte) of the billing period that holds now. `Suspended` for a suspended server, `Provisioning` for one not yet built; otherwise no power state. |
| Plans | `GET /packages` | Enabled packages, named by id (the package name is the display name, because package names are not unique), with CPU cores, memory and primary storage. |
| Images | `GET /media/templates?enabled=true` | Every page; named by the template name and variant. |
| Locations | `GET /compute/hypervisors/groups` | Every page; enabled groups. VirtFusion records no country, city or package list for a group. |
| List servers | `GET /servers?results=200&page=N` | The cursor is the next page number. |
| Test connection | `GET /connect`, `GET /servers` | Never throws for a Control Server that cannot be reached. The count is the list's `total`; the version is not read. |

### The create

1. The server name the host chose must be 3 to 60 characters (VirtFusion's rule) without surrounding spaces, the plan a
   package id and the image a template id, or the create is refused (`NameInvalid`, `PackageUnknown`, `ImageUnknown`)
   before any call.
2. The client's VirtFusion user is looked up by the relation string `hostpanel-<client reference>`. When it exists, its
   servers are read: a server that already holds the name is the earlier attempt. If it is still waiting for its build
   (`state` is `allocated`) it is built now; otherwise it is answered `AlreadyApplied` with its address, no password and
   `PasswordUnknown` set, so the host offers a reset.
3. The package must be enabled and offer the template, and the hypervisor group (the location the host chose, else the
   `hypervisorGroup` setting, else the group VirtFusion marks as default) must be listed and enabled. Nothing is created
   before these checks pass.
4. A client without a user gets one (`POST /users` with the client's name, email address and relation string,
   `sendMail: false`). An email address that already belongs to another VirtFusion user is refused with `Other`: link that
   user by adding the relation string `hostpanel-<client reference>` to it in VirtFusion.
5. The server is created (`packageId`, `userId`, `hypervisorId` = the group, `ipv4` = the `ipv4Addresses` setting), named,
   and built with the template, the name and the client's SSH key if any (added to the user's account once,
   `email: false`). The answer carries the server id, its first public IPv4 address and the root password VirtFusion
   generated.

A create is never reported active when its outcome is unknown: a Control Server that cannot be reached, a rate limit, a
server error, a 409 "could not be confirmed, rolled back" or a server with tasks pending is thrown, and the host keeps the
service pending and retries.

### Idempotency and failing safely

VirtFusion keeps no label, tag or external id on a server, and its create takes no name. The plugin therefore keys the
create on the server name inside the client's own VirtFusion user, and closes the one gap the two-step create leaves:

- A retry after a lost answer at any step finds the server by its name and never creates a second paid server.
- A retry after a lost answer between the create and the rename finds an unnamed server of the same user that waits for
  its build, has exactly the memory, storage and CPU cores of the package and sits in the chosen hypervisor group. That
  server can only come from an unfinished create, and it is adopted.
- Start, stop, power off, suspend, unsuspend, change plan and terminate are safe to repeat. Restart, password reset and console
  sessions do the work again on every call, as the SDK contract says.

## Credentials

Add a server in the host with the module `virtfusion`:

- **Host name**: the Control Server's address, for example `cp.example.com` (no scheme, no path), and the port if it is
  not 443.
- **SSL**: on. A record without SSL is never called.
- **API token**: a token created in VirtFusion under Configuration → API, with the permissions for servers, users,
  packages, media, hypervisor groups and SSH keys. The host stores it encrypted; the plugin sends it only as a bearer
  header to that host and never logs it.

Certificates are validated. A Control Server with a self-signed certificate needs the host's per-server "accept a self
signed certificate" setting; the plugin has no switch of its own.

## Settings

| Key | Type | Meaning |
|---|---|---|
| `hypervisorGroup` | text, optional | The hypervisor group id for a product without a location. Empty: the group VirtFusion marks as default. |
| `ipv4Addresses` | number, optional | IPv4 addresses per new server, 0 to 16. Empty: 1. |

## VirtFusion limits

These are limits of VirtFusion's documented API. The plugin states them instead of working around them.

- **No reinstall.** `POST /servers/{id}/build` refuses a built server (423, "already built"), and no other endpoint
  installs a template on one. A rebuild answers `NotSupported`; clients reinstall from the VirtFusion client area (the
  console session opens it).
- **No chosen root password.** Neither the build nor the reset takes a password: VirtFusion generates it and the plugin
  returns that one.
- **No live power state.** `GET /servers/{id}?remoteState=true` is documented without the member it returns, so start and
  stop and power off cannot tell a server that is already running or stopped; the action is queued again and answered `Succeeded`.
- **No processor, memory or disk in use.** Usage reports limits and traffic only.
- **No distinct capacity or quota refusal.** A create VirtFusion rejects is a 422 validation error whose words are the
  only difference; the plugin never reads them and answers `Other`.
- **No IPv6 address.** A server lists IPv6 subnets; the plugin answers no single IPv6 address.
- **Power actions, suspension and the password reset are queued.** VirtFusion answers when the task is queued, not when it
  has run.

## Assumptions to verify against a real Control Server

- Memory (MB) and storage (GB) of packages and servers are read as binary units (MiB, GiB). VirtFusion does not define them.
- `state` is `allocated` for a server that was created and never built; any other word means a build was asked for.
- `GET /servers/{id}` answers 404 with `{"msg":"server not found"}` for an unknown server. The page documents 401 and 429
  only; the other server endpoints document this 404.
- `hypervisorId` of `POST /servers` takes a hypervisor group id, as its description says.
- The `endpoint_complete` of the login tokens is a path on the Control Server's own address.
- A user created with `relStr` lists it in `relationStrs` afterwards.

## Not implemented

- Snapshots and the firewall: not part of this first version; VirtFusion documents a Backup Manager and a firewall that a
  later version can map to `IVirtualServerBackupPlugin` and `IVirtualServerFirewallPlugin`.

## Development

Build and test inside a container, with the repository's `.editorconfig` in the build; warnings are errors.

```bash
dotnet build -p:NuGetAudit=false
dotnet test --no-build
```

The tests run against `StubHttpServer` (`tests/.../Support`) with reply bodies copied verbatim from the VirtFusion API
documentation (`tests/.../Samples`). See [rules/](rules/README.md).

## Marketplace listing

The cover and three screenshots are in `screenshots/` (1600 by 1000, WebP) and ship in the package; their editable SVG
sources are in `design/`. They are mockups of this plugin's own Hostpanel screens (the plugin settings and the virtual
server list with its power actions). Only generic example data is shown.

## Brand assets

The VirtFusion name and logo belong to their owner and are used here only to identify the service this plugin connects
to; they are not licensed under this repository's license. The logo and the square app icon are the files the vendor
serves from its own website https://virtfusion.com/, taken unaltered:

- https://virtfusion.com/build/assets/logo-DRSpXP06.svg (the site header logo, shown unaltered in the pictures)
- https://virtfusion.com/images/apple-touch-icon.png (the 180 by 180 app icon, kept unaltered as
  `src/Innovayse.Hostpanel.Plugins.VirtFusion/assets/icon.png`)

The design sources in `design/` embed the logo's `<svg>` element with its path data and colors character for character;
only the position and size attributes of its root are set. The cover and the screenshots are rendered from them at 1600
by 1000. `BrandAssetsTests` pins the path data and the colors, the bytes of the icon, and the WebP of every design.
