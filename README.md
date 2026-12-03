# Hostpanel TheSSLStore plugin

[Hostpanel](https://github.com/innovayse/hostpanel) |
[Documentation](https://hostpanel.innovayse.com/docs/)

A certificate plugin for [Hostpanel](https://github.com/innovayse/hostpanel) that sells TLS certificates through
TheSSLStore's partner API. It is owned and published by Innovayse. It is an external plugin: a separate .NET class library
that references only the published `Hostpanel.Sdk` package and implements `IProvisioningCertificatePlugin`.

- Plugin id: `thesslstore`, type `Provisioning`, capability `certificate`, server module `thesslstore`, minimum host
  version 0.12.0, manifest version 2.
- SDK: `Hostpanel.Sdk` **3.19.0**, pinned in `Directory.Packages.props`. The certificate contract ships with this SDK
  release, first shipped by host 0.12.0. Move the pin and `minHostVersion` together.
- Target: `net8.0`.
- License: proprietary, all rights reserved by Innovayse (see `LICENSE`).

> **Test status: not tested against the vendor sandbox.** Every test runs against `StubHttpServer`, with reply bodies
> shaped after the vendor's own response models. The items under "Assumptions to verify against the sandbox" must be
> checked with a sandbox partner account before the plugin is used live.

## What it does

| Host operation | Partner API call |
|---|---|
| List products | `product/query/` once per validation type (DV 1, OV 3, EV 2) |
| Order, renew | `order/status/` by `CustomOrderID` when the plugin store has no record, then new order (`order/neworder/`, unverified) with the service reference as `CustomOrderID` |
| Find order | the plugin store, then `order/status/` by `CustomOrderID` |
| Status and validation steps | `order/status/` by `TheSSLStoreOrderID` |
| Download | `order/status/`, then `order/download/` |
| Reissue | `order/status/`, then `order/reissue/` |
| Cancel | `order/status/`, then `order/refundrequest/` once and `order/refundstatus/` after |
| Revoke | `order/status/`, then the revocation request (unverified path) once |
| Test connection | `product/query/` for DV |

Every call is a `POST` with a JSON body to `https://<host>/rest/<path>`.

### Fail closed

- **Nothing is bought twice.** The plugin store records the service reference before the order is sent and maps it to the
  vendor's order id once the vendor answers. A repeat answers `AlreadyApplied` with the same id. A repeat after a lost answer
  asks the vendor for the order by `CustomOrderID`; when the vendor answers none, the plugin answers `Pending` and never sends
  the order again, and logs a warning naming the host's service id. The operator then checks the partner account.
- **A vendor refusal frees the reference.** `AuthResponse.isError` on a new order means nothing was bought, so the entry is
  removed and a later attempt may order.
- **Never issued by guess.** Only the status words `active`, `issued`, `valid`, `reissued`, `complete` and `completed` read
  as issued. An unknown word is `Pending`. A vendor that cannot be reached, a status other than HTTP 200 or 202, or an answer
  that is not the expected JSON is thrown, so the host keeps the service pending and retries.
- **No private key.** A CSR that holds a private key block is refused (`CsrInvalid`) before anything is sent. A download is
  read for `CERTIFICATE` blocks only; a key block in it is ignored and logged as a warning.
- **The download is read by content.** The leaf is the one certificate that is not an authority and issued none of the
  others; the chain follows the issuers upwards without a self signed root. File names are not relied on.

## Credentials

On the server record of module `thesslstore`:

| Server field | Partner API |
|---|---|
| User name | `PartnerCode` |
| API token | `AuthToken` (stored encrypted by the host) |

Both are sent only in the `AuthRequest` member of the JSON body, never in an address or a header, and never logged. The host
name, port and SSL setting of the record are not used: the plugin talks only to the fixed host of the chosen environment.

## Settings

| Key | Default | Meaning |
|---|---|---|
| `mode` | `sandbox` | `sandbox` sends to `sandbox-api.thesslstore.com`; `live` sends to the live host. Any other value sends nothing. |
| `currency` | `USD` | The ISO 4217 code of the prices the API reports for the partner account. An invalid value lists the catalogue without costs. |

## Behaviour to know

- **Refusals carry no reason.** The API reports a refusal as `AuthResponse.isError` with sentences and no code, so every
  vendor refusal is `Other` (the catalogue: `AccessDenied`). The plugin never reads, returns or logs the sentences.
- **Not found.** The API answers an unknown order with the same refusal. An order id the plugin never placed and the API
  refuses is `NotFound`; one it placed is `Refused`.
- **Cancel is a refund request.** The vendor decides the refund later, so a cancel answers `Pending` until the refund status
  says approved, then `AlreadyApplied`. An issued certificate is not cancelled (`Refused`); the host decides whether to revoke.
- **Revoke** is sent once, only for an issued certificate, and answers `Pending` until the status word says revoked. The
  manifest declares `certificateRevoke`, so the host offers it.
- **Validation steps** follow the members the order answers: a validation file (`AuthFileName`, `AuthFileContent`) gives one
  HTTP step per name, a CNAME record one DNS step, otherwise an approver address one e-mail step.
- **Organization orders** send the organization and the same contact as admin and technical contact. Domain validated
  orders send no contact. The contact's given and family name are sent as `FirstName` and `LastName` when the host sends
  both; otherwise the contact name is split at its first space. The organization's `OrganizationDivision` is not sent:
  the vendor's request models have no division member, and the CA/Browser Forum Baseline Requirements (7.1.2.7.4,
  Ballot SC47) say `organizationalUnitName` MUST NOT appear in a publicly-trusted TLS certificate.
- **Validation methods** are e-mail, HTTP file and CNAME. DNS TXT validation is refused with `DcvMethodNotAllowed`
  before anything is sent, because no vendor source shows that a new order or a reissue can ask for it.
- **Approvers.** The vendor takes one approver address per order (`ApproverEmail`, `ReissueEmail`), so the plugin sends
  the approver chosen for the common name; an approver chosen for another name is not sent.

## Sources

Only sources owned by TheSSLStore were used. The public API documentation could not be read by automated tools and was not
worked around. From [TheSSLStore-Reseller/TheSSLStore-White-Label](https://github.com/TheSSLStore-Reseller/TheSSLStore-White-Label):

- `WBPortal.Gateways/RestAPIModels/Request/*.cs` and `Response/*.cs`: the member names of `AuthRequest`, `AuthResponse`,
  `NewOrderRequest`, `OrderRequest`, `ReissueOrderRequest`, `ProductRequest` (with the `ProductType` numbers),
  `OrderResponse`, `ProductResponse`, `DownloadCertificateResponse`.
- `WBPortal.Gateways/RestAPIModels/Services/OrderService.cs`: the paths `product/query/`, `order/status/`,
  `order/download/`, `order/reissue/`, `order/refundrequest/`, `order/refundstatus/`; every call a JSON `POST`; 200 and 202
  read as answers.
- `WBPortal.Web/content/Json/*.txt`: the request bodies.
- `WBSSLStore.Sheduler/app.config`: the sandbox base address `https://sandbox-api.thesslstore.com/rest/`.
- `WBPortal.Web/Helpers/Utils/WBHelper.cs` and `WBSSLStore.Sheduler/OrderUpdation/OrderUpdation.cs`: the status words.

The repository `TheSSLStore-Reseller/module-thesslstore` is a fork of a third party module and was not used.

## Assumptions to verify against the sandbox

Each is a named constant, so a correction is a one line change.

| # | Assumption | Where |
|---|---|---|
| 1 | The live host is `api.thesslstore.com` (only the sandbox host is in a vendor source). | `TheSslStoreUnverifiedWire.LiveHost` |
| 2 | A new order is `POST order/neworder/` with the `NewOrderRequest` members. | `TheSslStoreUnverifiedWire.NewOrderPath` |
| 3 | A revocation is `POST order/certificaterevokerequest/` with `TheSSLStoreOrderID`. | `TheSslStoreUnverifiedWire.RevokePath` |
| 4 | HTTP and DNS validation are asked for with the booleans `FileAuthDVIndicator` and `CNAMEAuthDVIndicator` on a new order and a reissue; e-mail validation with `ApproverEmail` / `ReissueEmail`. | `TheSslStoreUnverifiedWire` |
| 5 | DNS validation is answered in `CNAMEAuthName` and `CNAMEAuthValue`. | `TheSslStoreUnverifiedWire` |
| 6 | The HTTP validation file is served under `/.well-known/pki-validation/` and `AuthFileName` holds the file name only. | `TheSslStoreUnverifiedRules.HttpValidationFolder` |
| 7 | `DNSNames` of a new order and of an order answer is one comma separated text. | `TheSslStoreUnverifiedRules.DnsNamesSeparator` |
| 8 | A SAN enabled product takes up to 24 extra names (the vendor's white label store writes 24 for every product; the API states no maximum). | `TheSslStoreUnverifiedRules.SanEnabledMaxSans` |
| 9 | `WebServerType` `Other` is accepted. | `TheSslStoreUnverifiedWire.WebServerType` |
| 10 | `order/status/` finds an order by `CustomOrderID` alone (the vendor's template sends it empty). Without it, a lost answer leaves the service `Pending` for the operator. | `ITheSslStoreApi.FindOrderAsync` |
| 11 | The vendor rejects or de-duplicates a second new order with a `CustomOrderID` it already holds. The plugin never sends one, but this is the second line of defence. | n/a |
| 12 | An unknown order id is answered with `AuthResponse.isError`, and HTTP 200. | `TheSslStoreOrderReads` |
| 13 | The product query answers a JSON array (a refusal as an object or as items with `isError`), with `ProductType`, `NumberOfMonths` and `Price` as JSON numbers and prices in the partner's account currency. | `TheSslStoreApiClient`, `currency` setting |
| 14 | `order/download/` answers PEM text in `Certificates[].FileContent`. | `TheSslStoreCertificateBundle` |
| 15 | Answers are plain JSON, not URL encoded (the vendor's client URL-decodes but also restores `+` in base64, which suggests plain JSON). | `TheSslStoreJson` |
| 16 | When the host sends no given and family name, a contact name splits at its first space into `FirstName` and `LastName`, and domain validated orders need no contact. | `TheSslStoreWireMapper` |
| 17 | `isRefundApproved` on the refund status is the signal that a cancel is complete. | `TheSslStoreTerminationOperations` |
| 18 | The SDK release that carries the certificate contract is 3.19.0 and maps to host 0.12.0. | `Directory.Packages.props`, `plugin.json` |

## Not implemented

- Resending the approver e-mail and changing the approver (`order/resend/` exists in the vendor's code); the SDK contract has
  no operation for them.
- Invite orders (`order/inviteorder/`), CSR decoding (`csr`) and code signing, scan, PCI and competitive upgrade products.

## Development

Build and test in the dev containers only, with the repository's `.editorconfig`; warnings are errors.

```bash
dotnet build -p:NuGetAudit=false
dotnet test --no-build
```

## Marketplace listing

The cover and three screenshots are in `screenshots/` (1600 by 1000, WebP) and ship in the package; their editable SVG
sources are in `design/`. They are mockups of this plugin's own Hostpanel settings and order screens. Only generic
example data is shown.

## Brand assets

The plugin icon, the cover and the screenshots show the TheSSLStore logo, unaltered, as TheSSLStore serves it in the
header of its own site (`https://www.thesslstore.com/content/images/sslstore-powered-by-digicert-logo.svg`). The icon
is that file with only `role="img"` and a `<title>` added to the root, and the unused `xmlns:xlink` declaration removed
(the manifest test refuses any attribute value holding a URL). The design sources in `design/` carry its markup, path
data and colors character for character inside a nested `<svg>` that only sets position and size, and the cover and the
screenshots are rendered from them at 1600 by 1000. `BrandAssetsTests` pins the path data and the colors. The TheSSLStore
and DigiCert names and logos belong to their owners and are used here only to identify the service this plugin connects
to; they are not licensed under this repository's license.
