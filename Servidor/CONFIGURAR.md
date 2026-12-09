# Servidor (Supabase): què cal configurar

El joc ja ho porta tot (compte anònim, vincular amb Apple o Google, entrar en un
altre mòbil i la partida al núvol). Falta el projecte de Supabase i els comptes
d'Apple i Google. Sense configurar, el joc funciona igual però tot queda al mòbil.

## 1. Projecte de Supabase

1. Crea un projecte a supabase.com (regió a la UE, p. ex. Frankfurt: les dades
   dels testers queden a Europa).
2. **SQL Editor** → enganxa `Servidor/supabase.sql` → **Run**. (inclou els `grant`: sense, la partida
   no es pot pujar i surt "permission denied for table partides").
3. **Authentication → Sign In / Providers**:
   - activa **Allow anonymous sign-ins**;
   - activa **Allow manual linking** (per vincular el compte anònim amb Apple o Google).
4. **Authentication → URL Configuration → Redirect URLs**: afegeix `idlefrogs://auth`.
5. **Project Settings → API**: copia la **Project URL** i la clau **anon public**.
   (Mai la `service_role`: aquesta no pot anar al joc.)

## 2. Google

1. Google Cloud Console → **APIs & Services → OAuth consent screen**: configura-la
   (nom del joc, correu de contacte; mentre sigui de proves, afegeix els testers).
2. **Credentials → Create credentials → OAuth client ID** → tipus **Web application**.
   - **Authorized redirect URIs**: `https://<el-teu-projecte>.supabase.co/auth/v1/callback`
3. Copia el **Client ID** i el **Client secret** a Supabase → Authentication →
   Providers → **Google** (i activa'l).

## 3. Apple

1. Apple Developer → **Identifiers**: l'App ID del joc amb **Sign in with Apple** activat.
2. Crea un **Services ID** (p. ex. `com.<tu>.idlefrogs.web`) amb Sign in with Apple:
   - Domain: `<el-teu-projecte>.supabase.co`
   - Return URL: `https://<el-teu-projecte>.supabase.co/auth/v1/callback`
3. **Keys** → una clau amb Sign in with Apple → descarrega el `.p8`.
4. Supabase → Providers → **Apple**: Client ID = el Services ID, i el secret que
   es genera amb el `.p8` (segueix la guia d'Apple de Supabase; caduca cada 6 mesos).
   Als **Client IDs** hi ha d'anar també el bundle id de l'app (`com.nares2410.idlefrogs`):
   a l'iPhone s'entra amb la finestra d'Apple del sistema, que dona un token per a l'app.
5. A l'iPhone, l'entrar natiu (`Assets/Plugins/iOS/IdleFrogsInici.mm`) necessita la capacitat
   Sign in with Apple al projecte de Xcode: la posa sola `Editor/DespresDelBuildDIos.cs`.

## 4. Unity

1. Menú **IdleFrogs → Servidor → Preparar la configuració**: crea
   `Resources/Servidor.asset` i posa l'esquema `idlefrogs` a iOS
   (Player Settings → Supported URL schemes). Omple-hi la **URL** i la clau **anon**.
2. **Android**: Player Settings → Publishing Settings → activa **Custom Main Manifest**
   i, dins de l'`<activity>` del joc, afegeix:

   ```xml
   <intent-filter>
     <action android:name="android.intent.action.VIEW" />
     <category android:name="android.intent.category.DEFAULT" />
     <category android:name="android.intent.category.BROWSABLE" />
     <data android:scheme="idlefrogs" android:host="auth" />
   </intent-filter>
   ```
3. **IdleFrogs → Cuina → Muntar la cuina i les comandes**: crea el panell del compte
   (amb **Tancar la sessió** i **Eliminar el compte**), l'avís de privacitat, el panell
   de comentaris i els botons **Compte** i **Opinió** als ajustos (només si no hi són).
   Eliminar el compte crida la funció `eliminar_el_meu_compte` de `supabase.sql`:
   si el projecte ja existia, torna a executar el fitxer (es pot fer tantes vegades com calgui).
4. A `Resources/Servidor`, **Url De Privacitat**: la pàgina amb la política (el botó
   de l'avís i el dels ajustos hi porten). Fins que el jugador no accepta l'avís,
   no es crea el compte ni s'envia res.

## Comentaris dels testers

Supabase → **Table Editor → comentaris**: el text, quan i, a `dades`, on era el jugador
(zona, pas de la guia, pantans, diners...). Si ja tenies el projecte, torna a executar
la part de `comentaris` de `supabase.sql`.

## Com es prova

- A l'editor: el compte anònim i la pujada de la partida funcionen (es veu a
  Supabase → Table Editor → `partides`). Vincular no: el navegador no pot tornar
  a l'editor amb `idlefrogs://`.
- Al mòbil: Ajustos → Compte → Vincular amb Google/Apple → tria el compte → torna
  al joc ("Partida vinculada!"). En un altre mòbil: Compte → Entrar amb… → s'ofereix
  carregar la partida del núvol.

## Privacitat (RGPD)

El compte anònim no porta dades personals. En vincular amb Apple o Google, Supabase
guarda el correu del compte. Abans de passar-ho als testers: un avís de privacitat
(què es recull i per què) i el contacte per demanar esborrar les dades
(esborrar l'usuari a Authentication → Users esborra la partida i els esdeveniments).
