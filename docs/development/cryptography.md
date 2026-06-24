# Kryptografia — crypto-agilita (post-quantum ready)

Kyberware je **post-quantum ready**: aplikačná kryptografia ide cez **rozhrania** a algoritmus
sa vyberá **konfiguráciou**, nie kódom. Prepnutie na post-kvantové (PQC) je tým len zmena
configu. Návrh a dôvody: [ADR-0009](../architecture/decisions/0009-post-quantum-readiness.md).

> **Windows Server 2019:** PQC je implementované cez **BouncyCastle (pure-managed)**, takže
> nezávisí od OS a beží na Serveri 2019 (aj 2016/2022). Natívne .NET 10 PQC API sa zámerne
> nepoužíva (na 2019 hádže `PlatformNotSupported`).

## Projekt `Kyberware.Security`

| Rozhranie | Účel | Klasické (default) | Post-kvantové | Hybrid |
| --- | --- | --- | --- | --- |
| `IKeyEncapsulationProvider` | výmena / zapuzdrenie kľúča (KEM) | RSA-OAEP-3072 | ML-KEM-768 (FIPS 203) | RSA + ML-KEM (HKDF-SHA256) |
| `ISignatureProvider` | digitálny podpis | ECDSA P-256 | ML-DSA-65 (FIPS 204) | — |

**Default je klasické** → žiadna zmena správania. Symetrika (AES-256) a hash (SHA-384/512) sú
voči kvantu dostatočné, preto sa nemenia; PQC migrácia rieši len **asymetriku**.

## Konfigurácia (`Security:Crypto`)

```json title="config/kyberware.json (úryvok)"
{
  "Security": {
    "Crypto": {
      "Kem": "Classical",        // Classical | PostQuantum | Hybrid
      "Signature": "Classical"   // Classical | PostQuantum
    }
  }
}
```

Hodnoty zodpovedajú enumu `CryptoMode`. **Hybrid** (len pre KEM) je odporúčaný migračný režim —
zdieľaný tajný kľúč ostáva bezpečný, kým je neprelomený **aspoň jeden** z algoritmov.

## Registrácia (DI)

```csharp
// v Program.cs hostiteľa — viaže sa zo sekcie Security:Crypto
builder.Services.AddKyberwareCryptography(o =>
{
    o.Kem = CryptoMode.Hybrid;          // alebo načítať z configu
    o.Signature = CryptoMode.PostQuantum;
});
```

`AddKyberwareCryptography()` zaregistruje všetky providery a vystaví **aktívny**
`IKeyEncapsulationProvider` a `ISignatureProvider` podľa configu.

## Použitie

```csharp
public sealed class SecretSealer(IKeyEncapsulationProvider kem)
{
    public (byte[] ciphertext, byte[] sharedSecret) Seal(byte[] recipientPublicKey)
    {
        var result = kem.Encapsulate(recipientPublicKey);
        return (result.Ciphertext, result.SharedSecret); // sharedSecret -> AES-256-GCM kľúč
    }
}

public sealed class PayloadSigner(ISignatureProvider signer)
{
    public byte[] Sign(byte[] privateKey, byte[] payload) => signer.Sign(privateKey, payload);
    public bool Verify(byte[] publicKey, byte[] payload, byte[] signature)
        => signer.Verify(publicKey, payload, signature);
}
```

Typický vzor: KEM odvodí zdieľaný tajný kľúč → ten je kľúčom pre **AES-256-GCM** (symetrické
šifrovanie dát). Tak sa kombinuje agilná asymetrika s kvantovo-odolnou symetrikou.

## Veľkosti (orientačne)

| Algoritmus | Verejný kľúč | Ciphertext / podpis |
| --- | --- | --- |
| RSA-OAEP-3072 | ~398 B | 384 B |
| ML-KEM-768 | 1184 B | 1088 B |
| ECDSA P-256 | ~91 B | ~71 B |
| ML-DSA-65 | 1952 B | ~3309 B |

PQC kľúče a podpisy sú **väčšie** — rátaj s tým pri ukladaní a prenose.

## Čo zatiaľ nie je PQC

- **TLS** (hybrid ML-KEM key exchange) — závisí od Schannel/proxy; na Serveri 2019 nedostupné.
  Agilita to predpripravila, zapne sa s upgradom OS / PQC terminátorom.
- **Entra SSO** podpisy JWT — v réžii Microsoftu.

Súpis všetkých krypto-dotykov: [Referencia → CBOM](../reference/cbom.md).

## Testy

Round-tripy (klasické aj PQC), hybrid a výber providera podľa configu sú pokryté v
`tests/Kyberware.UnitTests/Security/CryptoAgilityTests.cs` — bežia bez Dockeru aj bez OS PQC.
