# Crypto Bill of Materials (CBOM)

Súpis **všetkých krypto-dotykov** v Kyberware a ich post-kvantového (PQ) stavu. Slúži ako
podklad pre migráciu na PQC (viď [ADR-0009](../architecture/decisions/0009-post-quantum-readiness.md)).
**Aktualizovať pri každej zmene s krypto dosahom.**

> Legenda PQ stavu: ✅ kvantovo odolné · ⚠️ ohrozené (asymetrika, plán migrácie) · ⏳ závisí od platformy/tretej strany

| # | Kde | Účel | Algoritmus dnes | PQ stav | Plán |
| --- | --- | --- | --- | --- | --- |
| 1 | IIS / Kestrel TLS | šifrovanie prenosu | TLS 1.3 (ECDHE + RSA/ECDSA cert) | ⏳ | hybrid ML-KEM až Schannel/proxy (Server 2025+) |
| 2 | SQL spojenie (`Encrypt=True`) | prenos k DB | TLS (Schannel) | ⏳ | ako #1 |
| 3 | Entra SSO – podpis JWT | overenie tokenu | RSA/ECDSA (Microsoft) | ⏳ | keď Microsoft vydá PQC podpis |
| 4 | ASP.NET DataProtection | ochrana kľúčov/cookies | AES-256-CBC + HMAC-SHA256, kľúče cez DPAPI | ✅ | symetrika OK; wrapping agilný |
| 5 | SQL TDE / Mongo CSFLE (budúce) | dáta at-rest | AES-256 | ✅ | dáta OK; master-key wrapping plánovať |
| 6 | `Kyberware.Security` – KEM | zapuzdrenie kľúča (app-level) | RSA-OAEP-3072 (default) | ⚠️→✅ | **ML-KEM-768 / hybrid cez config** |
| 7 | `Kyberware.Security` – podpis | digitálny podpis (app-level) | ECDSA P-256 (default) | ⚠️→✅ | **ML-DSA-65 cez config** |
| 8 | `Kyberware.Hosting` – Server header | (žiadne tajomstvo) | — | — | — |

## Princípy (z ADR-0009)

- **Asymetrika** (KEM, podpisy) = cieľ PQC migrácie; **symetrika/hash** (AES-256, SHA-384/512) je OK.
- App-level krypto je **crypto-agilné** (`Security:Crypto`) — default klasické, PQC na prepnutie.
- PQC je **pure-managed (BouncyCastle)** → funguje na Windows Serveri 2019 bez OS podpory.
- **TLS PQC** je odložené (limit Servera 2019) — predpripravené, čaká na OS/proxy.

## Cieľové algoritmy

| Trieda | Cieľ |
| --- | --- |
| KEM | ML-KEM-768 (FIPS 203), prechodne hybrid s RSA/ECDH |
| Podpis | ML-DSA-65 (FIPS 204) |
| Symetrika | AES-256-GCM |
| Hash / KDF | SHA-384/512, HKDF-SHA256 |
