# ADR-0009: Post-quantum readiness (crypto-agilita)

* **Status:** prijaté
* **Dátum:** 2026-06-22
* **Autor:** MAGØRS, organisation.

## Kontext

Systém má byť **pripravený na prechod na post-kvantovú kryptografiu (PQC)** už teraz —
aby budúce prepnutie bolo **zmena configu, nie prepis kódu**. Motivácia:

- **„Harvest Now, Decrypt Later" (HNDL):** dnes odpočutá komunikácia sa dá uložiť a dešifrovať
  neskôr, keď príde dostatočne silný kvantový počítač. Pre dlhožijúce tajomstvá je to riziko už dnes.
- **Asymetrika je v ohrození** (RSA/ECDH/ECDSA — láme Shorov algoritmus): **výmena kľúčov** a
  **digitálne podpisy**. **Symetrika** (AES-256) a **hash** (SHA-384/512) sú voči kvantu
  dostatočné (Grover len polovičkuje silu).
- NIST štandardy: **ML-KEM** (FIPS 203, „Kyber"), **ML-DSA** (FIPS 204), SLH-DSA (FIPS 205).

**Obmedzenie prostredia (ADR-0005):** cieľ je **Windows Server 2019 + IIS**, ktorý **nemá OS
podporu PQC** (Schannel ani CNG PQC; hybrid ML-KEM v Schannel je až Win11 24H2 / Server 2025).
PQC teda **nesmie závisieť od OS**.

## Rozhodnutie

### 1. Crypto-agilná vrstva `Kyberware.Security`

Všetka aplikačná kryptografia ide cez **rozhrania**, nie cez konkrétne algoritmy:

- `IKeyEncapsulationProvider` (KEM) a `ISignatureProvider`,
- výber aktívneho algoritmu cez **`CryptoOptions`** (sekcia `Security:Crypto`),
- DI: `AddKyberwareCryptography(...)`.

### 2. Podporované algoritmy

| Účel | Klasické (default) | Post-kvantové | Hybrid |
| --- | --- | --- | --- |
| KEM | RSA-OAEP-3072 | **ML-KEM-768** (FIPS 203) | RSA-OAEP-3072 **+** ML-KEM-768 (HKDF-SHA256) |
| Podpis | ECDSA P-256 | **ML-DSA-65** (FIPS 204) | — |

- **Default je klasické** → žiadna zmena správania, plná kompatibilita so Serverom 2019.
- **Hybrid** kombinuje oba tajné kľúče cez HKDF — bezpečný, **kým ostane neprelomený aspoň jeden**
  algoritmus (odporúčaný migračný režim).

### 3. Pure-managed PQC (Server 2019)

PQC je implementované cez **BouncyCastle (`BouncyCastle.Cryptography`)** — 100 % managed C#,
**bez OS závislosti**, takže beží na Windows Serveri 2019 (aj 2016/2022) rovnako. Natívne
.NET 10 PQC API (`MLKem`/`MLDsa`) sa **zámerne nepoužíva**, lebo na Serveri 2019 vyžaduje
novší OS provider (hádže `PlatformNotSupported`).

### 4. TLS a federácia — odložené (mimo nášho kódu)

- **PQC v TLS** (hybrid ML-KEM key exchange) závisí od Schannel / reverse proxy → na Serveri 2019
  zatiaľ nedostupné. Crypto-agilita to predpripraví; reálne zapnutie príde s upgradom OS alebo
  PQC-schopným TLS terminátorom (nové ADR).
- **Entra SSO** (podpis JWT) je v réžii Microsoftu — PQC tam zavedieme, keď to platforma podporí.

## Dôsledky

### Pozitívne
- Prepnutie na PQC je **config** (`Security:Crypto:Kem = PostQuantum|Hybrid`), nie prepis.
- App-level PQC (podpisy, zapuzdrenie kľúčov pre uložené tajomstvá) je dostupné **už dnes**.
- Nezávislosť od OS → funguje na Serveri 2019.

### Negatívne
- BouncyCastle ako závislosť (pokrytá NuGet auditom + `--vulnerable` bránou).
- PQC kľúče/ciphertexty/podpisy sú väčšie (ML-KEM-768 PK ~1184 B, ML-DSA-65 podpis ~3.3 KB).

### Riziká
- **TLS „harvest now" ostáva** dovtedy, kým TLS terminátor nevie hybrid KEM (limit Servera 2019).
- Štandardy/knižnice sa vyvíjajú — algoritmy držíme za rozhraním, aby sa dali vymeniť.

## Alternatívy

- **Natívne .NET 10 PQC** — na Serveri 2019 nefunguje (OS provider chýba).
- **Čakať na PQC až „keď bude treba"** — drahšie a vystavuje HNDL riziku.
- **Len klasické** — nespĺňa cieľ „post-quantum ready".
