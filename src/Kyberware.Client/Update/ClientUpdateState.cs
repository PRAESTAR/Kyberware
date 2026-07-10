namespace Kyberware.Client.Update;

/// <summary>Stav update flow klienta (ADR-0020) — riadi, či sa v UI zobrazuje reštart chip.</summary>
public enum ClientUpdateState
{
    /// <summary>Update sa nepoužíva — beh mimo inštalácie alebo bez feedu.</summary>
    Disabled,

    /// <summary>Žiadna aktualizácia nečaká; periodicky sa kontroluje feed.</summary>
    Idle,

    /// <summary>Prebieha kontrola feedu.</summary>
    Checking,

    /// <summary>Nová verzia sa ticho sťahuje na pozadí.</summary>
    Downloading,

    /// <summary>Aktualizácia je stiahnutá — v UI svieti chip „Reštartovať".</summary>
    Ready,
}
