# Guia de la UI (per dissenyar a Figma)

La UI d'Idle Frogs es dissenya **a 1920×1080** i segueix **l'alçada** de la pantalla:
l'alçada sempre fa 1080 unitats, i l'amplada canvia amb el dispositiu. Unity fa el mateix
(`UI/MidesDeLaUI.cs`), així que una mida a Figma és la mateixa mida al joc.

## Marcs i guies

| Marc a Figma | Mida | Per a què |
|---|---|---|
| **Base** | **1920×1080** | On es dissenya tot (16:9, ordinador i molts Android) |
| iPad | 1440×1080 | 4:3: el que es veu a l'iPad. Guia vertical a 240 i a 1680 del marc base |
| iPhone | 2340×1080 | 19,5:9. Marges segurs de **130** a cada costat (la muntanya i les cantonades) i **40** a baix |
| Android llarg | 2400×1080 | 20:9 |

Al marc base, posa dues guies verticals a **x = 240** i **x = 1680**: és la zona de l'iPad.

**Regles**
- Tot el que és important (panells, textos, botons dels panells) va **dins dels 1440 del mig**.
- El **HUD** (monedes, botons de la botiga, el mapa, el compte...) va **enganxat a les vores i cantonades**:
  al joc s'ancora a la vora més propera i queda dins de la zona segura (`ZonaSegura`).
- Els **panells** són de **mida fixa i centrats**: com a molt **1380×1020**. A l'iPhone sobra joc als costats; és normal.
- Un panell no pot dependre de l'amplada de la pantalla: el que hi ha a dins es col·loca respecte a la seva caixa.

## Panells

| Mida | Amplada × alçada | Exemples |
|---|---|---|
| Gran | 1380×1000 | Cuina, Comandes, Inventari, Calendari |
| Mitjà | 1000×820 | Compte, Comentaris, Privacitat |
| Petit | 760×620 | Producció, Confirmació |
| Lateral (de peu) | 750×990 | Millora, Encarregats, Offline |

Marges: **24** dins de les caixes, **40** als panells grans. Estructura habitual: títol a dalt,
la X a la cantonada de dalt a la dreta, el contingut, i els botons a baix.

## Text

Lletra: **Fredoka SemiBold**. Cada estil de text és **un fitxer** a `Assets/_Project/Estils de text`,
i cada text del joc en fa servir un (component `EstilDeText` → **Estil**).

- **Fer-ne un de nou:** a la finestra Project, botó dret → **Create → IdleFrogs → Estil de text**.
  Posa-hi el nom (el mateix que a Figma), la lletra, el material (normal o amb contorn), la mida,
  l'autoajust, el color i, si vols, l'alineació i els espais.
- **Fer-lo servir:** al text, **Add Component → EstilDeText** i arrossega el fitxer a **Estil**.
  Si el color l'ha de posar el codi (p. ex. un número que es torna vermell), desmarca **Posar Color**.
- **Canviar-lo:** edita el fitxer; tots els textos que el fan servir canvien a l'acte.

Els de partida (IdleFrogs → UI → 7 els crea a partir dels papers d'abans):

| Estil | Mida | Color | Contorn | On |
|---|---|---|---|---|
| **Títol** | 68 | Text clar | Sí (vora fosca) | El títol de cada panell |
| **Subtítol** | 46 | Text fosc | — | Seccions dins d'un panell ("Rebost", "Total money earned") |
| **Cos** | 36 | Text fosc | — | Textos normals, quantitats |
| **Petit** | 28 | Text fosc | — | Notes, versió, ajudes |
| **Botó** | 46 | Text clar | Sí | El text dels botons |
| **Xifra** | 100 | Text clar | Sí | Números grans (el total de l'offline) |

A Figma, crea cada fitxer com a *Text style* amb el mateix nom.

## Paleta

| Color | Hex |
|---|---|
| Pergamí (fons de nota, caselles) | `#EDCF99` |
| Panell (fons de caixa) | `#D6BAA6` |
| Vora (contorns) | `#540D0D` |
| Text fosc | `#5E4230` |
| Text clar | `#FFFFFF` |
| Verd (acceptar, enviar) | `#4CB240` |
| Vermell (cancel·lar, perill) | `#D93333` |
| Taronja (destacat) | `#F28C26` |
| Blau (secundari) | `#4080D9` |
| Ombra darrere dels panells | `#000000 al 60 %` |

A Figma, crea-les com a *Color styles* (o *Variables*) amb aquests noms; a Unity són a `Resources/EstilUI`.

## Ordre de dibuix (de sota a sobre)

| Capa | Ordre | Canvas |
|---|---|---|
| HUD | 0–9 | CanvasHUD |
| Panells de l'escena | 10–29 | CanvasCuina, CanvasVentall |
| Guies | 30–39 | CanvasGuiaCuina |
| Panells globals | 40–59 | Inventari, Calendari, Producció, Compte, Comentaris, Ajustos, Botiga |
| Finestres a sobre | 60–79 | Confirmació |
| Avisos importants | 100–119 | Privacitat |
| Efectes | 120–139 | Monedes que volen, avisos breus |

## Del disseny al joc

1. Exporta els fons i botons a la mida del marc base (1:1). Si un fons s'ha d'estirar, fes-lo amb
   les vores de gruix uniforme: a Unity es marca per estirar-se sense deformar les cantonades.
2. A Unity, el fons va a la **Caixa** del panell (mida fixa); el contingut, ancorat dins la caixa.
3. Comprova-ho al **Device Simulator** (Window → General → Device Simulator):
   iPad (4:3), un iPhone amb muntanya i un Android 20:9.
4. **IdleFrogs → UI → 3. Revisar l'ancoratge** avisa del que no segueix aquestes regles.
