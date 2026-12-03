# Testing

> **Required:** every member documented (tests included), every block braced, every change tested.
> [documentation.md](documentation.md) · [code-style.md](code-style.md)

A change is finished when its tests exist and pass. Tests are written with the code, in the same change.

## The test project

`tests/Innovayse.Hostpanel.Plugins.VirtFusion.Tests` mirrors `src/`: `Domain/`, `Application/`, `Infrastructure/`, plus
`Architecture/`, `Support/` (the stub Control Server and the harness) and `Samples/` (reply bodies). xUnit.

| Folder | Tests | Against |
|---|---|---|
| `Domain/` | every rule and value type: references, names, relation strings, settings, sizes, traffic, error classification | nothing, pure |
| `Application/` | the provider through its public surface, including the `VirtualServerContract` checks of the SDK | `StubHttpServer` behind a fake `IPanelTransport` |
| `Infrastructure/` | the endpoint and the API client: addresses, authentication, bounded reads, what a failure reveals | `StubHttpServer` |
| `Architecture/` | the layer rules as assertions | the compiled assembly |
| root | manifest, listing and release metadata tests | the manifest copied beside the test assembly |

Test names are `Method_Scenario_Expectation`. Every test class and method carries an XML summary.

## Rules

- **No network, ever.** The Control Server is `StubHttpServer`, a message handler that answers each route with the replies a
  test queued and records every request.
- **Reply bodies come from VirtFusion's documentation.** Every file in `Samples/` is an example copied verbatim from
  docs.virtfusion.com/api. A test that needs one member to fit its scenario (the id of the server it just created) changes
  that member and leaves the rest as documented.
- **No mocks of our own code.** Real classes run; only the outside (the HTTP handler, the transport, the clock) is replaced.
  A mocking library is not used.
- **Secrets never leak.** Tests assert that a token, a root password, a login address or a client's email address does not
  appear in a result's printed form, a request address, an exception message or a log line.
- **Fixtures are synthetic.** Host names are under `example.test`; the token and the passwords the tests send are made up.

## Running

Run the build and the tests in a container, with the repository's `.editorconfig` in the build; warnings are errors:

```bash
dotnet build -p:NuGetAudit=false
dotnet test --no-build
```
