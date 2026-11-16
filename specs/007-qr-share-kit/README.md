---
status: in-progress
created: 2026-11-13
priority: medium
tags:
- sharing
- qr
- ui
depends_on:
- 002-library-baseline
created_at: 2026-11-13T03:00:50.284697Z
updated_at: 2026-11-13T03:02:06.100871600Z
transitions:
- status: planned
  at: 2026-11-13T03:02:02.097846200Z
- status: in-progress
  at: 2026-11-13T03:02:06.100871600Z
---
# QR share kit - signed payload, QR image, share popup, scanner page

> **Status**: in-progress · **Priority**: medium · **Created**: 2026-11-13

## Overview

free-friend shares Marketplace agents by QR code (free-friend specs 069, 173, 264). The user wants the same feature in this library, so SurfaceBurnCalc can share charts the same way (SurfaceBurnCalc spec 004).

This spec copies the parts that do not know about agents. free-friend keeps its own copy for now. Adoption in free-friend is a later item in spec 006.

User decisions (2026-11-12):

- Copy all four parts: QR image, scanner page, share popup, codec and signing.
- Copy only. Do not change free-friend now.
- The app owns the body bytes. The library does not know what a chart or an agent is.

## Design

Folder `Sharing/`, namespace `CodeSoupCafe.Maui.Sharing`. Packages: `QRCoder` 1.6.0 and `BarcodeScanning.Native.Maui` 3.0.3 (same versions as free-friend). Both have a plain `net10.0` asset, so the test target builds.

Wire format (same layout as free-friend v5, but the body is opaque bytes):

    [0]          app format version (the app picks it; a reader rejects any other value)
    [1..64]      signer public key, P-256 X‖Y
    [65..128]    signature, ECDSA P-256 SHA-256, IEEE P1363
    [129..]      Brotli body

- The signature covers `[format version] + body` before compression.
- The QR code holds the raw payload bytes. The share link holds base64url of the same bytes: `scheme://host?d=...`.
- QR limit 2953 bytes (QR v40, ECC L). The factory uses the strongest level that fits: H 1273, Q 1663, M 2331, L 2953 bytes. The badge is under the matrix, so every level scans (3.0.32). A larger payload gets no QR code; the popup shows only the file buttons.
- Decompress stops at 1 MB, so a small compression bomb cannot fill memory.

Parts:

- `ShareSigner : IShareSigner` - one ECDSA P-256 key per device in `ISecureStorage`, under a storage key the app names. Optional trusted raw public keys mark a payload `Trusted`. Copied from free-friend `ManifestSigner` (sign and verify only).
- `SharePayloadCodec` - sign + encode, decode + verify. Static helpers build and read the share link.
- `QrCodeImageFactory : IQrCodeImageFactory` - QRCoder matrix drawn by SkiaSharp with the brand frame and icon badge from free-friend. `QrCodeBrand` gives the accent color and the icon file name.
- `ShareQrViewModel` + `ShareQrPopup` - CommunityToolkit popup: title, subtitle, QR image, "Share QR code", then one button per `ShareFileAction` in `ShareQrRequest.FileActions`. The app supplies each button's text and action (3.0.32). The popup closes first, then `ShowAsync` runs the chosen action on the UI thread, so the app's dialogs and the share sheet show on top. The QR image fills the screen width, from 220 to 460 points.
- `QrScannerViewModel` + `QrScannerPage` - modal camera page. The app handler gets each scanned code. The camera pauses while the handler runs. The page closes when the handler accepts the code.

App setup: call `.UseBarcodeScanning()` in `MauiProgram`, add the camera permission (Android `CAMERA`, iOS `NSCameraUsageDescription`).

## Plan

- [x] Add packages, icons (close, share, QR scan) and strings
- [x] `ShareSigner`, `SharePayloadCodec`, `ShareTrustStatus`
- [x] `QrCodeImageFactory`, `QrCodeBrand`
- [x] `ShareQrViewModel`, `ShareQrPopup`
- [x] `QrScannerViewModel`, `QrScannerPage`
- [x] Unit tests (net10.0): `Sharing/SharePayloadCodecTests`, `Sharing/QrCodeImageFactoryTests`
- [x] Code review (2026-11-13). Fixed: a rejected code no longer loops the handler (skipped until a new code or an empty frame), the handler runs on the UI thread, Cancel during a handler waits for it, a page closed by something else ends the scan, a page under another modal throws, camera denial shows an alert with "Open Settings", the QR render runs off the UI thread, a failed icon load is retried, trusted keys must be 64 bytes, commands are disposed, the QR file name is stripped to a file name, the QR image is 300 and has a screen reader text.
- Not changed after review: trailing bytes after the Brotli body are ignored (not signed, cannot change the body); no app name in the signed bytes (the format version separates apps enough for now); non-generic CommunityToolkit `Popup` (supported in 13.0); share errors are logged, not shown.
- [ ] User: build the Android target and repack (version stays 3.0.0, not released yet)

## Test

- [x] Codec round trip returns the same body and `Signed` (also across two devices)
- [x] A changed signature byte or a body from another payload gives `Tampered`
- [x] A wrong format version, a header-only or a corrupt payload gives null
- [x] A trusted key gives `Trusted`
- [x] Share link round trip; wrong scheme, host or data gives null
- [x] QR factory returns a PNG at 2953 bytes and null at 2954 (2026-11-16, 23/23 Sharing tests; 3.0.32 packed with all targets)
- [x] Bodies over 1 MB give null; a trusted key of the wrong length throws
- [x] 2026-11-13 after review: 23/23 Sharing tests and 13/13 `CscIconsTests` pass. Only the net10.0 target was compiled.
- [ ] No unit tests for the scanner view model: it calls `MainThread`, which the net10.0 test target cannot run.
- [ ] Device check (user): share popup shows the QR; a second phone scans it

## Notes

- free-friend source files: `Features/Agents/Gallery/{AgentShareCodec,ManifestSigner,AgentQrCodeFactory}.cs`, `Features/Agents/ViewModels/{AgentShareViewModel,QrScannerViewModel}.cs`, `Pages/{AgentSharePopup,QrScannerPage}.xaml`.
- Not copied: the agent positional JSON and base table, publisher name, gallery upload and registration proofs. Those are agent-specific.
