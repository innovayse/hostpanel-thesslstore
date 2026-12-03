# The plugin

> **Required:** every member documented, every block braced, every change tested.
> [documentation.md](documentation.md) · [code-style.md](code-style.md) · [testing.md](testing.md)

This repository holds one Hostpanel provisioning plugin for TheSSLStore certificates, published by Innovayse. The plugin
contract is the `Hostpanel.Sdk` NuGet package, pinned to one released version in `Directory.Packages.props`. Move the pin
deliberately, with a `CHANGELOG.md` entry.

## Layout

```
src/Innovayse.Hostpanel.Plugins.TheSslStore/
  plugin.json                  the manifest the host reads
  Domain/                      pure rules and value types: settings, status words, product types, catalogue, store keys, order states, the certificate bundle
    Enums/                     the enums, with explicit values
    Exceptions/                the one exception for an answer that leaves the outcome unknown
  Application/                 the entry point (TheSslStoreProvisioningProvider) and the operations it orchestrates
    Interfaces/                ports: the partner API (ITheSslStoreApi) and the order map (ITheSslStoreOrderMap)
  Infrastructure/              everything that touches the outside world
    Configuration/             the fixed hosts, the confirmed paths, the unverified wire names, limits and operation labels
    Dtos/                      the vendor's JSON shapes (the Wire classes), mapped before they leave Infrastructure
    Storage/                   the order map in the host's plugin store
tests/Innovayse.Hostpanel.Plugins.TheSslStore.Tests/   mirrors src/, plus Architecture/ and Support/
```

Dependencies point inward only. The entry point is the one Application class allowed to build the Infrastructure client.
`Architecture/LayerDependencyTests` enforces this.

## What a plugin may and may not do

- **Never carry the host's assemblies.** The SDK is referenced with `ExcludeAssets="runtime"`.
- **Reach the vendor only through `IPanelTransport`.** The plugin never creates its own `HttpClient`.
- **The credentials go only to the two fixed hosts** (`TheSslStoreHosts`), over HTTPS, in the `AuthRequest` member of the
  JSON body. The host name, port and SSL setting of the server record are never used. An answer from another address and a
  redirect are thrown.
- **Every guess about the vendor lives in `TheSslStoreUnverifiedWire` or `TheSslStoreUnverifiedRules`** and in the README list
  of assumptions. A comment never states an unchecked vendor behaviour as fact.
- **Never accept, send, keep, log or answer a private key.** A CSR holding one is refused before anything is sent; a
  download is read for `CERTIFICATE` blocks only.
- **Never log a CSR, a credential, an approver address, a contact or a service reference**; log the host's service id.
- **The vendor's `Message` sentences are not even mapped.** A refusal is `AuthResponse.isError` and nothing else.
- **Never report `Issued` unless the status word says so**; an unknown word is `Pending`.
- **Never order twice**: the order map entry is written before the order is sent; an entry whose order the vendor does not
  answer is `Pending`, never sent again.

## Signing and release

As in every Innovayse plugin: bump `<Version>` and `version` in `plugin.json`, add a `CHANGELOG.md` section, merge to
`main` with a green `ci.yml`, push the tag `vX.Y.Z`. The release workflow signs the package in the protected `release`
environment. The package holds exactly the plugin assembly, `plugin.json`, `CHANGELOG.md`, `assets/icon.svg` (the icon the
manifest names) and the `screenshots/` images before signing.
