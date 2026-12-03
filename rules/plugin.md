# The plugin

> **Required:** every member documented, every block braced, every change tested.
> [documentation.md](documentation.md) · [code-style.md](code-style.md) · [testing.md](testing.md)

This repository holds one Hostpanel provisioning plugin for VirtFusion virtual servers, published by Innovayse. The plugin
contract is the `Hostpanel.Sdk` NuGet package, pinned to one released version in `Directory.Packages.props`. Move the pin
deliberately, with a `CHANGELOG.md` entry.

## Layout

```
src/Innovayse.Hostpanel.Plugins.VirtFusion/
  plugin.json                  the manifest the host reads
  Domain/                      pure rules and value types: references, names, relation strings, sizes, traffic, error classification, results
    Enums/                     the enums, with explicit values
    Exceptions/                the one exception for an answer that leaves the outcome unknown
  Application/                 the entry point (VirtFusionProvisioningProvider) and the behaviour it orchestrates
    Interfaces/                ports: the calls the plugin makes to the Control Server, as IVirtFusionApi
  Infrastructure/              everything that touches the outside world
    Configuration/             the endpoint and token, paths, query names, operation labels and read limits
    Dtos/                      VirtFusion's JSON shapes (the Wire classes), mapped to Domain types before they leave
tests/Innovayse.Hostpanel.Plugins.VirtFusion.Tests/   mirrors src/, plus Architecture/, Support/ and Samples/
```

Dependencies point inward only: Infrastructure may use Application and Domain, Application may use Domain, Domain uses
nothing of ours. The entry point is the one Application class allowed to build the Infrastructure client, because the host
creates the plugin and the plugin has to compose itself. `Architecture/LayerDependencyTests` enforces this.

## The manifest (`plugin.json`)

- `id` is `virtfusion`: lower case, digits and single hyphens, never changed after release.
- `author` is `Innovayse`. `type` is `Provisioning`. `capabilities` lists `virtualServer`, `virtualServerList`,
  `virtualServerLocations`, `virtualServerConsole` and `virtualServerPowerOff`; a capability is declared only when it is implemented, and snapshots,
  backups and the firewall are not (a regression test says so). `minHostVersion` is 0.12.0, the first host that knows the
  SDK 3.19.0 contract. `serverModules` lists `virtfusion`.
- `entryPoint` is the full name of the provider class and must be updated if the class moves.
- `version` equals `<Version>` in the project file and the release tag, without the `v`.
- The settings hold no secret. The Control Server's address and its API token are the server record the operator saves in
  the host (host name, port, SSL, API token), which the host stores encrypted.

## What a plugin may and may not do

- **Never carry the host's assemblies.** The SDK is referenced with `ExcludeAssets="runtime"`: the host already loads it.
  The package holds exactly the plugin assembly, `plugin.json`, `CHANGELOG.md`, `assets/icon.png` (the icon the manifest
  names) and the `screenshots/` images before signing.
- **Reach the Control Server only through `IPanelTransport`**, on the per-server client (`CreateClient(server)`). The
  plugin never creates its own `HttpClient` and never touches certificate validation: it stays on, and only the
  operator's per-server "accept a self signed certificate" setting in the host can relax it, for that one server.
- **HTTPS only.** A server record saved without SSL, without a token, or with a token that holds a space or a control
  character gets no endpoint, and nothing is sent.
- **The token goes only in the authorization header**, to the host and port of the record, never in an address, a log
  line or an exception message. An answer that came from another address, and a redirect, are thrown.
- **A transport fault is wrapped, never passed on.** Every unknown outcome is a `VirtFusionApiException` with a kind
  (`RateLimited`, `ServerError`, `Unreachable`, `TimedOut`, `Unsettled`, `Unexpected`) and no inner exception, and
  Application catches that type only.
- **A refusal is decided from the HTTP status and the shape of the error body only** (`msg` or `errors` present), never from
  its words. A 404, 409, 422 or 423 without VirtFusion's error shape is the answer of something else and is thrown. A 401
  is a refused token: VirtFusion documents it without a body.
- **A rate limit (429), a server error (5xx, including 503 for maintenance) and a queue lock (423 on a server that is not
  suspended) are thrown**, never turned into an outcome.
- **Every read of an answer is bounded** by a size limit and a deadline measured on the injected `TimeProvider`.
- **JSON is read exactly**: member names pinned with `JsonPropertyName`, numbers from numbers only.
- **The create is keyed on the server name** the host chose, among the servers of the VirtFusion user the client is linked
  to by the relation string `hostpanel-<client reference>`. VirtFusion has no tag, label or external id on a server, and
  its create takes no name; an unnamed server waiting for its build with the resources of the package, in the same group,
  is an earlier unfinished attempt and is adopted. See the README.
- **The root password is VirtFusion's.** The build and the password reset generate it; the requested one is never sent.
  A repeated create after the build answers `AlreadyApplied` with `PasswordUnknown`.
- **No email from VirtFusion.** The plugin sends `email: false` on the build and `sendMail: false` on the user create and
  the password reset, so credentials reach the client only through the host.
- **Nothing of the host's records is written to VirtFusion** beyond what an operation needs: no suspension reason, no
  return address.
- **A vendor word is read by its exact spelling** (`allocated`, `public`), never parsed loosely.
- **Every operation is idempotent where the SDK contract says so**, and a missing server on terminate is `AlreadyApplied`.
- **No external product names, internal system names or real server data** in code, comments or documentation. The test
  samples are VirtFusion's own documentation examples.

## Signing and release

An uploaded package carries a detached Ed25519 signature, `plugin.sig`, at its root, made by the release workflow in the
protected `release` environment. The private key never enters this repository.

1. Bump `<Version>` in the project file, `version` in `plugin.json`, and add a `CHANGELOG.md` section headed `## [X.Y.Z]`
   with at least 10 characters of notes.
2. Merge to `main`; `ci.yml` must be green.
3. Push the tag `vX.Y.Z`. `release.yml` verifies the versions, builds and tests, then stops at the `release` environment,
   signs the package and uploads it to the plugin marketplace.
