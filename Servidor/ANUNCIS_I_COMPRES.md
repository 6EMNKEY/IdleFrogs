# Vídeos i compres de debò: què cal configurar

El joc ja porta el codi:

- **Compres**: `Platform/IAP/CompresUnity` (Unity IAP 5).
- **Vídeos**: `Platform/Ads/AnuncisAdMob` (Google AdMob, amb el consentiment de Google per a la UE).

Tots dos substitueixen els de prova **només al mòbil**: a l'editor les compres i els vídeos
es donen per fets com fins ara.

## 1. AdMob (vídeos amb recompensa)

1. Obre Unity: descarregarà el paquet **Google Mobile Ads** (ja és al `manifest.json`, des d'OpenUPM).
   Si demana resoldre dependències d'Android (External Dependency Manager), digues que sí.
2. A admob.google.com, amb el correu del joc:
   - **Apps → Add app**: una per a Android i una per a iOS. Cadascuna té un **App ID**
     (`ca-app-pub-…~…`).
   - A cada app, **Ad units → Add → Rewarded**: copia l'**id del bloc** (`ca-app-pub-…/…`).
   - **Privacy & messaging**:
     - crea el missatge del **RGPD** (Europa), que és el formulari de consentiment que mostra el joc;
     - a iOS, el missatge **IDFA** (Apple el demana per a la publicitat).
   - El joc ja porta el botó **Ajustos → Privacitat dels anuncis**, que torna a obrir el formulari
     (Google exigeix que es pugui canviar). Només es veu quan Google diu que cal (a la UE).
     Surt amb *Muntar la cuina i les comandes* si encara no hi és.
3. A Unity, **Assets → Google Mobile Ads → Settings**: posa-hi els dos **App ID**.
   ⚠️ Sense l'App ID, el joc **es tanca en obrir-lo** a Android. Fes-ho abans de compilar.
4. A `Assets/_Project/Resources/` fes **Create → IdleFrogs → Anuncis** (es dirà `Anuncis`)
   i posa-hi l'id del bloc de cada plataforma.
   - **Anuncis De Prova** marcat: surten anuncis de prova de Google (no paguen, però no
     compten com a clics falsos). A les versions de desenvolupament sempre ho són.
   - Per a la versió dels testers, desmarca'l si vols anuncis reals. Registra el teu mòbil
     com a dispositiu de prova a AdMob per no tocar mai els teus propis anuncis.

## 2. Compres (App Store i Google Play)

Els productes han de tenir **exactament** aquests ids (són els del catàleg de la botiga):

| id | tipus a la botiga |
|---|---|
| `idlefrogs.gemes_80`, `_500`, `_1100`, `_2400`, `_6500`, `_14000` | Consumible |
| `idlefrogs.pack_inici` | Consumible |
| `idlefrogs.pase_mensual` | Consumible |
| `idlefrogs.sense_anuncis` | No consumible |
| `idlefrogs.x2_permanent` | No consumible |
| `idlefrogs.offline_x2` | No consumible |
| `idlefrogs.ticket_premium_10` | Consumible (arena, ara amagada: es pot deixar per després) |

**App Store Connect:**
1. L'app (amb el bundle id del joc).
2. **Agreements, Tax, and Banking**: l'acord de pagament signat. Sense, no es pot vendre res, ni a TestFlight.
3. **Monetization → In-App Purchases**: un per id de la taula, amb preu i nom.
4. **Users and Access → Sandbox Testers**: comptes de prova per comprar sense pagar.

**Google Play Console:**
1. L'app. Abans de crear productes, cal pujar-hi una versió que porti la llibreria de facturació:
   qualsevol build amb aquest codi ja la porta.
2. **Monetize → Products → In-app products**: un per id.
3. **Settings → License testing**: hi poses els correus dels testers, que compren de prova sense pagar.

**Restaurar compres:** el botó dels ajustos ja crida Restaurar (obligatori a iOS) i torna
els no consumibles (sense anuncis, x2, offline x2).

## Com es prova

- **Vídeos:** al mòbil, amb **Anuncis De Prova** marcat, ha de sortir un vídeo de Google amb
  l'etiqueta "Test Ad". A l'analítica surt `anunci` amb `resultat` = `vist` / `tancat` / `error`.
- **Compres:** al mòbil, amb un compte de prova (sandbox o license testing), compra un pack de
  gemes. Ha d'arribar, i a l'analítica surt `compra` amb `pagament` = `DinerReal`.
