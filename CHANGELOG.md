# Changelog

All notable changes to this plugin are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the plugin follows
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.0]

### Added

- TheSSLStore as a certificate plugin (`IProvisioningCertificatePlugin`, capability `certificate`, server module `thesslstore`): product and price catalogue per validation type, order with a CSR and an e-mail, HTTP or CNAME validation, validation status and steps, download of the certificate and its chain, reissue, renewal, cancel as a refund request, and revocation.
- The partner code (server user name) and the auth token (server API token) travel only in the `AuthRequest` member of the JSON body, to the fixed sandbox or live host the `mode` setting chooses.
- An order is keyed by the host's service reference, sent as `CustomOrderID` and mapped to the vendor's order id in the plugin store before the order is sent, so a retry never buys twice.
- The `currency` setting (default `USD`) names the currency of the catalogue prices.
- The SDK 3.19.0 certificate contract additions: the contact's given and family name are sent as `FirstName` and `LastName` when both are set (the contact name is split only as a fallback), the organization's division is not sent (no vendor member for it, and the Baseline Requirements forbid the OU attribute in public TLS certificates), DNS TXT validation is refused with `DcvMethodNotAllowed`, and e-mail validation sends the approver chosen for the common name, because the vendor takes one approver per order.
- The manifest declares `certificateRevoke`, so the host offers revocation.
- Before a new order is sent with no record in the plugin store (a first order, or a store that lost its record), the vendor is asked for an order under the same `CustomOrderID` (`order/status/`), and an order it holds is adopted as `AlreadyApplied` instead of being bought again. The `CustomOrderID` is the host's service reference itself, the same on every attempt of one host order; a lookup whose outcome is unknown is thrown and nothing is ordered.
- Cancel (refund request) and revoke write their mark to the plugin store before the request leaves, so a crash before the answer never leads to a blind second request. A retry of a refund with an unanswered mark first reads `order/refundstatus/` and adopts the request the vendor holds, sending the request only when the vendor holds none; a retry of a revoke reconciles through the order's status word and does not resend. A refusal of either request clears its mark.
- The SVG icon, the cover and three screenshots for the marketplace listing, with their SVG sources in `design/`.
- Built on Hostpanel SDK 3.19.0, the release that carries the certificate contract (first shipped by host 0.12.0).
