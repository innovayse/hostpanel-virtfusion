# Changelog

All notable changes to this plugin are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the plugin follows
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.0] - Unreleased

### Added

- The VirtFusion virtual server plugin on Hostpanel SDK 3.19.0 (minimum Hostpanel 0.12.0): `IVirtualServerPlugin`,
  `IVirtualServerListPlugin` and `IVirtualServerLocationPlugin`, with the capabilities `virtualServer`,
  `virtualServerList`, `virtualServerLocations`, `virtualServerConsole` and `virtualServerPowerOff`.
- Create from a package (plan) and an operating system template (image) in a hypervisor group (location), keyed on the
  server name among the servers of the client's VirtFusion user, which the plugin finds or creates by the relation string
  `hostpanel-<client reference>`. An unnamed server left by an unfinished create is adopted, never paid for twice. The
  build answers the root password VirtFusion generates.
- Start (boot), stop (graceful shutdown), restart, suspend and unsuspend with VirtFusion's own suspension, delete (a missing server
  is `AlreadyApplied`), package change, and a root password reset that answers the password VirtFusion generates.
- A console session as a single-use client-area login opened on the server (commercial licence only), usage with the
  memory and disk of the server and the traffic of the current billing period, package, template and hypervisor group
  catalogues, the paged server listing and a connection test.
- `IVirtualServerPowerOffPlugin` (`virtualServerPowerOff`): the hard power off (`POST /servers/{id}/power/poweroff`) next to
  the stop, which is now the graceful shutdown (`POST /servers/{id}/power/shutdown`). Both are `AlreadyApplied` for a
  suspended server. Plans carry the package name as `VirtualServerPlan.DisplayName` while `Name` stays the package id.
  Unreleased: needs the next `Hostpanel.Sdk` release (`IVirtualServerPowerOffPlugin`, `DisplayName`); the package
  reference is not changed yet.
- Operator documentation in the README, including the VirtFusion limits the plugin documents instead of working around:
  no reinstall of a built server, no live power state, no way to set a chosen root password, no tag on a server.
