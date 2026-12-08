#!/usr/bin/env python3
"""
Genera la web (carpeta Web/) en castellà i anglès: inici, privacitat, eliminar
dades, suport, avís legal i 404. Omple DADES i torna-ho a executar:

    python3 Servidor/generar_web.py

Després puja la carpeta Web/ a Cloudflare Pages.
"""
import os
W=os.path.join(os.path.dirname(os.path.abspath(__file__)),"..","Web")
CORREU="management@aresgamescompany.com"
DATA_ES="7 de diciembre de 2026"; DATA_EN="7 December 2026"

# El que surt entre [claudàtors] a les pàgines. Buit = es queda el text entre claudàtors.
DADES={
    "[NOMBRE Y APELLIDOS O RAZÓN SOCIAL]": "Nicolas Ares", "[FULL NAME OR COMPANY NAME]": "Nicolas Ares",
    "[NIF]": "25625557S",
    "[DIRECCIÓN]": "C. Llull 269, 2n, 08005 Barcelona", "[ADDRESS]": "C. Llull 269, 2n, 08005 Barcelona, Spain",
    "[REGIÓN, p. ej. Frankfurt, Alemania]": "Irlanda", "[REGION, e.g. Frankfurt, Germany]": "Ireland",
}

def pagina(ruta, lang, titol, desc, actual, cos):
    es = lang=="es"
    arrel = "" if es else "../"
    nav_es=[("/","Inicio","inici"),("/privacidad","Privacidad","privacitat"),("/eliminar-datos","Eliminar datos","eliminar"),("/soporte","Soporte","suport"),("/en/"+{"inici":"","privacitat":"privacy","eliminar":"delete-data","suport":"support","legal":"legal"}.get(actual,""),"English","")]
    nav_en=[("/en/","Home","inici"),("/en/privacy","Privacy","privacitat"),("/en/delete-data","Delete data","eliminar"),("/en/support","Support","suport"),("/"+{"inici":"","privacitat":"privacidad","eliminar":"eliminar-datos","suport":"soporte","legal":"aviso-legal"}.get(actual,""),"Español","")]
    nav = nav_es if es else nav_en
    def enllac(h, t, k):
        atributs = ""
        if k and k == actual: atributs += ' aria-current="page"'
        if t == "English": atributs += ' lang="en"'
        if t == "Español": atributs += ' lang="es"'
        return f'<a href="{h}"{atributs}>{t}</a>'
    enllacos = "".join(enllac(h, t, k) for h, t, k in nav)
    peu = (f'<a href="/aviso-legal">Aviso legal</a><a href="/privacidad">Privacidad</a><a href="mailto:{CORREU}">{CORREU}</a><span>© 2026 Ares Games</span>' if es else
           f'<a href="/en/legal">Legal notice</a><a href="/en/privacy">Privacy</a><a href="mailto:{CORREU}">{CORREU}</a><span>© 2026 Ares Games</span>')
    html=f'''<!doctype html>
<html lang="{lang}">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>{titol}</title>
<meta name="description" content="{desc}">
<link rel="stylesheet" href="/estil.css">
<link rel="icon" href="data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100'%3E%3Ctext y='.9em' font-size='90'%3E%F0%9F%90%B8%3C/text%3E%3C/svg%3E">
</head>
<body>
<header>
<a class="marca" href="{'/' if es else '/en/'}"><span aria-hidden="true">🐸</span> Ares Games</a>
<nav>{enllacos}</nav>
</header>
<main>
{cos.strip()}
</main>
<footer>{peu}</footer>
</body>
</html>
'''
    p=os.path.join(W,ruta); os.makedirs(os.path.dirname(p),exist_ok=True)
    for k, v in DADES.items():
        if v: html = html.replace(k, v)
    open(p,"w").write(html)

# ---------------- ESPAÑOL ----------------
pagina("index.html","es","Ares Games · Idle Frogs","Ares Games, creadores de Idle Frogs: un juego de ranas que cazan moscas, cocinan y atienden clientes.","inici",f'''
<h1>Idle Frogs</h1>
<p class="data">Un juego de Ares Games · en pruebas</p>
<p>Tus ranas cazan moscas en el pantano, el tren las lleva a la estación y con lo que ganas mejoras tus pantanos, contratas encargados y abres nuevos territorios. Cocina para tus clientes con lo que cazan tus ranas y descubre todo el país.</p>
<p>Ahora mismo estamos probando el juego con un grupo de testers. Si formas parte, ¡gracias por ayudarnos! Puedes escribirnos desde el propio juego en <strong>Ajustes → Opinión</strong>.</p>
<h2>Información</h2>
<ul>
<li><a href="/privacidad">Política de privacidad</a></li>
<li><a href="/eliminar-datos">Cómo eliminar tus datos</a></li>
<li><a href="/soporte">Soporte y contacto</a></li>
<li><a href="/aviso-legal">Aviso legal</a></li>
</ul>
''')

pagina("privacidad.html","es","Política de privacidad · Idle Frogs","Qué datos trata Idle Frogs, para qué y cuáles son tus derechos.","privacitat",f'''
<h1>Política de privacidad de Idle Frogs</h1>
<p class="data">Última actualización: {DATA_ES}</p>
<p>Esta política explica qué datos trata el juego <strong>Idle Frogs</strong> (para iOS y Android), para qué los usamos y qué derechos tienes. La hemos escrito para que se entienda: si algo no queda claro, escríbenos.</p>

<h2>1. Responsable</h2>
<p><strong>[NOMBRE Y APELLIDOS O RAZÓN SOCIAL]</strong>, con NIF <strong>[NIF]</strong> y domicilio en <strong>[DIRECCIÓN]</strong>, que publica el juego con el nombre comercial <strong>Ares Games</strong>.<br>
Contacto: <a href="mailto:{CORREU}">{CORREU}</a></p>

<h2>2. Qué datos tratamos y para qué</h2>
<p>El juego no te pide nombre, ni teléfono, ni ningún dato para empezar a jugar. Hasta que aceptas el aviso de privacidad que aparece la primera vez que lo abres, no se envía nada a nuestros servidores.</p>
<table>
<tr><th>Datos</th><th>Para qué</th></tr>
<tr><td><strong>Identificador anónimo de jugador</strong>, que se crea al aceptar el aviso.</td><td>Mantener tu cuenta y tu partida.</td></tr>
<tr><td><strong>Tu partida</strong> (progreso, pantanos, objetos, gemas…).</td><td>Guardar una copia en la nube para que no la pierdas y puedas recuperarla en otro dispositivo.</td></tr>
<tr><td><strong>Datos de uso del juego</strong>: qué pantallas abres, qué botones pulsas, tu progreso, los pasos del tutorial, las compras y los vídeos dentro del juego, junto con la versión del juego, el sistema, el modelo del dispositivo y el idioma.</td><td>Entender cómo se juega y dónde hay problemas para mejorar el juego (estamos en fase de pruebas).</td></tr>
<tr><td><strong>Errores técnicos</strong> del juego.</td><td>Detectar y corregir fallos.</td></tr>
<tr><td><strong>Los comentarios</strong> que nos envías desde <em>Ajustes → Opinión</em>, junto con el punto de la partida en que estabas.</td><td>Leer tu opinión, ayudarte y mejorar el juego.</td></tr>
<tr><td>Si <strong>vinculas tu partida con Apple o Google</strong>: el identificador de esa cuenta y tu correo electrónico (si usas “Ocultar mi correo” de Apple, recibimos un correo de reenvío de Apple). Nunca recibimos tu contraseña.</td><td>Que puedas recuperar tu partida si cambias de móvil o reinstalas el juego.</td></tr>
<tr><td><strong>Compras dentro del juego</strong>: las procesan Apple (App Store) o Google (Google Play). Nosotros recibimos la confirmación de la compra y su identificador, no tus datos de pago.</td><td>Darte lo que has comprado y restaurar las compras permanentes.</td></tr>
<tr><td><strong>Publicidad</strong> (vídeos con recompensa, que ves solo si quieres): Google AdMob puede tratar el identificador de publicidad del dispositivo, la dirección IP y datos técnicos.</td><td>Mostrar y medir anuncios. En la UE, Google te pide permiso para anuncios personalizados; si no lo das, los anuncios no se personalizan.</td></tr>
</table>
<p>No vendemos tus datos ni los usamos para nada distinto de lo que se explica aquí.</p>

<h2>3. Base legal</h2>
<ul>
<li><strong>Prestarte el servicio</strong> que pides (cuenta, partida en la nube, compras): art. 6.1.b del RGPD.</li>
<li><strong>Tu consentimiento</strong>: al aceptar el aviso del inicio (datos de uso y errores de esta versión de pruebas) y en el formulario de Google (publicidad personalizada). Puedes retirarlo cuando quieras pidiéndonos que borremos tus datos (ver el punto 7); la publicidad personalizada la puedes cambiar cuando quieras en el juego, en <strong>Ajustes → Privacidad de anuncios</strong>.</li>
<li><strong>Interés legítimo</strong> en la seguridad del juego y en corregir errores.</li>
</ul>

<h2>4. Quién nos ayuda (encargados del tratamiento)</h2>
<ul>
<li><strong>Supabase</strong>: aloja la cuenta, la partida, los datos de uso y los comentarios en servidores de la Unión Europea ([REGIÓN, p. ej. Frankfurt, Alemania]).</li>
<li><strong>Google</strong>: AdMob (anuncios) e inicio de sesión con Google. <a href="https://policies.google.com/privacy">Política de privacidad de Google</a> · <a href="https://policies.google.com/technologies/partner-sites">Cómo usa Google los datos de las apps</a>.</li>
<li><strong>Apple</strong>: inicio de sesión con Apple y compras en la App Store. <a href="https://www.apple.com/legal/privacy/">Política de privacidad de Apple</a>.</li>
<li><strong>Google Play</strong>: compras en Android.</li>
</ul>

<h2>5. Transferencias internacionales</h2>
<p>Google y Apple pueden tratar datos fuera de la Unión Europea (por ejemplo, en Estados Unidos). Lo hacen con las garantías que exige el RGPD, como el Marco de Privacidad de Datos UE-EE. UU. o las cláusulas contractuales tipo de la Comisión Europea.</p>

<h2>6. Cuánto tiempo los guardamos</h2>
<ul>
<li>La cuenta y la partida, mientras sigas jugando o hasta que nos pidas borrarlas.</li>
<li>Los datos de uso, los errores y los comentarios, como máximo 24 meses.</li>
<li>Cuando nos pides borrar tus datos, lo hacemos en un plazo máximo de 30 días.</li>
</ul>

<h2>7. Tus derechos</h2>
<p>Puedes pedir el acceso, la rectificación, la supresión, la oposición, la limitación y la portabilidad de tus datos, y retirar tu consentimiento:</p>
<ul>
<li>desde el juego, en <strong>Ajustes → Opinión</strong> (tu mensaje nos llega unido a tu partida, así sabemos cuáles son tus datos), o</li>
<li>por correo a <a href="mailto:{CORREU}">{CORREU}</a>.</li>
</ul>
<p>Mira también <a href="/eliminar-datos">cómo eliminar tus datos</a>. Si crees que no hemos tratado bien tus datos, puedes reclamar a la Agencia Española de Protección de Datos (<a href="https://www.aepd.es">www.aepd.es</a>).</p>

<h2>8. Menores</h2>
<p>El juego no está dirigido a menores de 14 años. Si tienes menos de 14 años, necesitas el permiso de tus padres o tutores para jugar.</p>

<h2>9. Seguridad</h2>
<p>Las conexiones con nuestros servidores van cifradas (HTTPS) y cada jugador solo puede acceder a sus propios datos.</p>

<h2>10. Cambios</h2>
<p>Si esta política cambia de forma importante, te lo avisaremos en el juego antes de que se aplique.</p>
''')

pagina("eliminar-datos.html","es","Eliminar tus datos · Idle Frogs","Cómo pedir que eliminemos tu cuenta y tus datos de Idle Frogs.","eliminar",f'''
<h1>Eliminar tu cuenta y tus datos</h1>
<p class="data">Idle Frogs · Ares Games</p>
<p>Puedes pedir en cualquier momento que borremos tu cuenta de Idle Frogs y todos los datos asociados. Lo hacemos en un plazo máximo de <strong>30 días</strong> y te confirmamos cuando esté hecho.</p>

<h2>Cómo pedirlo</h2>
<ol>
<li><strong>Desde el juego (la forma más fácil)</strong>: ve a <strong>Ajustes → Opinión</strong> y escribe <em>“Quiero borrar mis datos”</em>. El mensaje nos llega unido a tu partida, así sabemos exactamente qué borrar.</li>
<li><strong>Por correo</strong>: escribe a <a href="mailto:{CORREU}?subject=Eliminar%20mis%20datos%20de%20Idle%20Frogs">{CORREU}</a> con el asunto <em>“Eliminar mis datos de Idle Frogs”</em>. Si vinculaste la partida con Apple o Google, escríbenos desde ese correo (o indícanoslo) para que podamos encontrar tu cuenta.</li>
</ol>

<h2>Qué se borra</h2>
<ul>
<li>Tu cuenta (el identificador de jugador y, si la vinculaste, el enlace con Apple o Google y tu correo).</li>
<li>Tu partida guardada en la nube.</li>
<li>Los datos de uso, los errores y los comentarios asociados a tu cuenta.</li>
</ul>
<div class="destacat">Si borras los datos, perderás la partida y lo que hayas comprado dentro del juego, excepto las compras permanentes (como “sin anuncios”), que puedes recuperar con <strong>Ajustes → Restaurar compras</strong> si vuelves a jugar con la misma cuenta de Apple o Google.</div>

<h2>Qué no depende de nosotros</h2>
<ul>
<li>Los registros de compra los guardan Apple y Google según sus propias normas.</li>
<li>Los datos de publicidad los gestiona Google (puedes restablecer el identificador de publicidad en los ajustes de tu móvil).</li>
<li>Si solo quieres borrar la partida del móvil, basta con desinstalar el juego; para borrar también la copia de la nube, pídenoslo como se indica arriba.</li>
</ul>
''')

pagina("soporte.html","es","Soporte · Idle Frogs","Ayuda y contacto de Idle Frogs.","suport",f'''
<h1>Soporte</h1>
<p>¿Tienes un problema o una idea? Escríbenos desde el juego en <strong>Ajustes → Opinión</strong> (así vemos en qué punto de la partida estás) o por correo a <a href="mailto:{CORREU}">{CORREU}</a>. Respondemos lo antes posible.</p>

<h2>Preguntas frecuentes</h2>
<h3>He cambiado de móvil y no tengo mi partida</h3>
<p>Si habías vinculado la partida, ve a <strong>Ajustes → Cuenta → Entrar con Apple / Google</strong> con la misma cuenta y el juego te ofrecerá cargarla. Si no la habías vinculado, escríbenos y lo miramos.</p>
<h3>He comprado algo y no me ha llegado</h3>
<p>Cierra el juego del todo y vuelve a abrirlo: las compras pendientes se entregan al abrirlo. Si era una compra permanente (sin anuncios, ×2…), usa <strong>Ajustes → Restaurar compras</strong>. Si sigue sin llegar, escríbenos con la fecha y el recibo.</p>
<h3>Quiero que me devuelvan el dinero de una compra</h3>
<p>Los reembolsos los gestionan Apple (<a href="https://reportaproblem.apple.com">reportaproblem.apple.com</a>) o Google Play (desde el historial de pedidos de tu cuenta de Google).</p>
<h3>Los vídeos con recompensa no cargan</h3>
<p>Comprueba que tienes conexión a internet y vuelve a intentarlo pasados unos segundos: a veces no hay ningún anuncio disponible en ese momento.</p>
<h3>Quiero borrar mis datos</h3>
<p>Mira <a href="/eliminar-datos">cómo eliminar tus datos</a>.</p>
''')

pagina("aviso-legal.html","es","Aviso legal · Ares Games","Aviso legal del sitio web de Ares Games.","legal",f'''
<h1>Aviso legal</h1>
<p class="data">Última actualización: {DATA_ES}</p>
<h2>Titular</h2>
<p>En cumplimiento de la Ley 34/2002 de servicios de la sociedad de la información y de comercio electrónico (LSSI-CE):</p>
<ul>
<li>Titular: <strong>[NOMBRE Y APELLIDOS O RAZÓN SOCIAL]</strong> (nombre comercial: Ares Games)</li>
<li>NIF: <strong>[NIF]</strong></li>
<li>Domicilio: <strong>[DIRECCIÓN]</strong></li>
<li>Correo electrónico: <a href="mailto:{CORREU}">{CORREU}</a></li>
<li>Actividad: desarrollo y publicación de videojuegos.</li>
</ul>
<h2>Propiedad intelectual</h2>
<p>El juego Idle Frogs, sus textos, gráficos, personajes y el contenido de este sitio web son propiedad del titular o se usan con permiso. No se pueden reproducir ni distribuir sin autorización.</p>
<h2>Responsabilidad</h2>
<p>El titular procura que la información de este sitio sea correcta, pero no se hace responsable de los daños que pudieran derivarse de su uso ni del contenido de los sitios externos enlazados.</p>
<h2>Legislación</h2>
<p>Este sitio y el juego se rigen por la legislación española.</p>
''')

# ---------------- ENGLISH ----------------
pagina("en/index.html","en","Ares Games · Idle Frogs","Ares Games, makers of Idle Frogs: a game about frogs that catch flies, cook and serve customers.","inici",f'''
<h1>Idle Frogs</h1>
<p class="data">A game by Ares Games · in testing</p>
<p>Your frogs catch flies in the swamp, the train carries them to the station, and with what you earn you upgrade your swamps, hire managers and open new territories. Cook for your customers with what your frogs catch and discover the whole country.</p>
<p>We're currently testing the game with a group of testers. If you're one of them, thank you for helping! You can write to us from inside the game in <strong>Settings → Feedback</strong>.</p>
<h2>Information</h2>
<ul>
<li><a href="/en/privacy">Privacy policy</a></li>
<li><a href="/en/delete-data">How to delete your data</a></li>
<li><a href="/en/support">Support and contact</a></li>
<li><a href="/en/legal">Legal notice</a></li>
</ul>
''')

pagina("en/privacy.html","en","Privacy policy · Idle Frogs","What data Idle Frogs processes, why, and your rights.","privacitat",f'''
<h1>Idle Frogs privacy policy</h1>
<p class="data">Last updated: {DATA_EN}</p>
<p>This policy explains what data the game <strong>Idle Frogs</strong> (for iOS and Android) processes, what we use it for and what your rights are. If anything is unclear, write to us.</p>

<h2>1. Controller</h2>
<p><strong>[FULL NAME OR COMPANY NAME]</strong>, tax ID <strong>[NIF]</strong>, address <strong>[ADDRESS]</strong>, publishing the game under the trade name <strong>Ares Games</strong>.<br>
Contact: <a href="mailto:{CORREU}">{CORREU}</a></p>

<h2>2. What data we process and why</h2>
<p>The game doesn't ask for your name, phone number or any personal data to start playing. Nothing is sent to our servers until you accept the privacy notice shown the first time you open it.</p>
<table>
<tr><th>Data</th><th>Purpose</th></tr>
<tr><td><strong>Anonymous player ID</strong>, created when you accept the notice.</td><td>Keeping your account and your game.</td></tr>
<tr><td><strong>Your saved game</strong> (progress, swamps, items, gems…).</td><td>Keeping a cloud copy so you don't lose it and can recover it on another device.</td></tr>
<tr><td><strong>Gameplay data</strong>: screens you open, buttons you tap, your progress, tutorial steps, in-game purchases and videos, together with the game version, operating system, device model and language.</td><td>Understanding how the game is played and where the problems are, to improve it (we are in testing).</td></tr>
<tr><td><strong>Technical errors</strong> in the game.</td><td>Finding and fixing bugs.</td></tr>
<tr><td><strong>Feedback</strong> you send from <em>Settings → Feedback</em>, together with where you were in the game.</td><td>Reading your feedback, helping you and improving the game.</td></tr>
<tr><td>If you <strong>link your game with Apple or Google</strong>: that account's identifier and your email address (with Apple's “Hide My Email” we receive an Apple relay address). We never receive your password.</td><td>Letting you recover your game if you change phones or reinstall.</td></tr>
<tr><td><strong>In-game purchases</strong>: processed by Apple (App Store) or Google (Google Play). We receive the purchase confirmation and its ID, not your payment details.</td><td>Giving you what you bought and restoring permanent purchases.</td></tr>
<tr><td><strong>Advertising</strong> (rewarded videos, only if you choose to watch them): Google AdMob may process your device's advertising ID, IP address and technical data.</td><td>Showing and measuring ads. In the EU, Google asks for your permission for personalised ads; if you decline, ads are not personalised.</td></tr>
</table>
<p>We do not sell your data or use it for anything other than what is described here.</p>

<h2>3. Legal basis</h2>
<ul>
<li><strong>Providing the service</strong> you ask for (account, cloud save, purchases): Art. 6(1)(b) GDPR.</li>
<li><strong>Your consent</strong>: when you accept the notice at the start (gameplay data and errors in this test version) and in Google's form (personalised ads). You can withdraw it at any time by asking us to delete your data (see section 7); you can change personalised ads at any time in the game, in <strong>Settings → Ad privacy</strong>.</li>
<li><strong>Legitimate interest</strong> in the game's security and fixing errors.</li>
</ul>

<h2>4. Who helps us (processors)</h2>
<ul>
<li><strong>Supabase</strong>: hosts the account, saved game, gameplay data and feedback on servers in the European Union ([REGION, e.g. Frankfurt, Germany]).</li>
<li><strong>Google</strong>: AdMob (ads) and Sign in with Google. <a href="https://policies.google.com/privacy">Google Privacy Policy</a> · <a href="https://policies.google.com/technologies/partner-sites">How Google uses data from apps</a>.</li>
<li><strong>Apple</strong>: Sign in with Apple and App Store purchases. <a href="https://www.apple.com/legal/privacy/">Apple Privacy Policy</a>.</li>
<li><strong>Google Play</strong>: purchases on Android.</li>
</ul>

<h2>5. International transfers</h2>
<p>Google and Apple may process data outside the European Union (for example in the United States), with the safeguards required by the GDPR such as the EU-US Data Privacy Framework or the European Commission's standard contractual clauses.</p>

<h2>6. How long we keep it</h2>
<ul>
<li>Your account and saved game, while you keep playing or until you ask us to delete them.</li>
<li>Gameplay data, errors and feedback, for at most 24 months.</li>
<li>When you ask us to delete your data, we do so within 30 days at the latest.</li>
</ul>

<h2>7. Your rights</h2>
<p>You can request access, rectification, erasure, objection, restriction and portability of your data, and withdraw your consent:</p>
<ul>
<li>from the game, in <strong>Settings → Feedback</strong> (your message reaches us linked to your game, so we know which data is yours), or</li>
<li>by email to <a href="mailto:{CORREU}">{CORREU}</a>.</li>
</ul>
<p>See also <a href="/en/delete-data">how to delete your data</a>. If you think we haven't handled your data properly, you can complain to the Spanish Data Protection Agency (<a href="https://www.aepd.es">www.aepd.es</a>) or your local authority.</p>

<h2>8. Children</h2>
<p>The game is not directed at children under 14. If you are under 14, you need your parents' or guardians' permission to play.</p>

<h2>9. Security</h2>
<p>Connections to our servers are encrypted (HTTPS) and each player can only access their own data.</p>

<h2>10. Changes</h2>
<p>If this policy changes significantly, we will tell you in the game before the change applies.</p>
''')

pagina("en/delete-data.html","en","Delete your data · Idle Frogs","How to ask us to delete your Idle Frogs account and data.","eliminar",f'''
<h1>Delete your account and data</h1>
<p class="data">Idle Frogs · Ares Games</p>
<p>You can ask us at any time to delete your Idle Frogs account and all associated data. We do it within <strong>30 days</strong> at the latest and confirm when it's done.</p>

<h2>How to request it</h2>
<ol>
<li><strong>From the game (easiest)</strong>: go to <strong>Settings → Feedback</strong> and write <em>“Please delete my data”</em>. The message reaches us linked to your game, so we know exactly what to delete.</li>
<li><strong>By email</strong>: write to <a href="mailto:{CORREU}?subject=Delete%20my%20Idle%20Frogs%20data">{CORREU}</a> with the subject <em>“Delete my Idle Frogs data”</em>. If you linked your game with Apple or Google, write from that email address (or tell us which one) so we can find your account.</li>
</ol>

<h2>What gets deleted</h2>
<ul>
<li>Your account (the player ID and, if you linked it, the link to Apple or Google and your email).</li>
<li>Your saved game in the cloud.</li>
<li>Gameplay data, errors and feedback associated with your account.</li>
</ul>
<div class="destacat">If you delete your data you will lose your game and what you bought in it, except permanent purchases (such as “no ads”), which you can recover with <strong>Settings → Restore purchases</strong> if you play again with the same Apple or Google account.</div>

<h2>What doesn't depend on us</h2>
<ul>
<li>Purchase records are kept by Apple and Google under their own rules.</li>
<li>Advertising data is managed by Google (you can reset your advertising ID in your phone's settings).</li>
<li>If you only want to remove the game from your phone, uninstall it; to also delete the cloud copy, ask us as described above.</li>
</ul>
''')

pagina("en/support.html","en","Support · Idle Frogs","Idle Frogs help and contact.","suport",f'''
<h1>Support</h1>
<p>Got a problem or an idea? Write to us from the game in <strong>Settings → Feedback</strong> (that way we can see where you are in the game) or by email to <a href="mailto:{CORREU}">{CORREU}</a>. We'll answer as soon as we can.</p>

<h2>Frequently asked questions</h2>
<h3>I changed phones and my game is gone</h3>
<p>If you had linked your game, go to <strong>Settings → Account → Sign in with Apple / Google</strong> with the same account and the game will offer to load it. If you hadn't linked it, write to us and we'll look into it.</p>
<h3>I bought something and didn't get it</h3>
<p>Close the game completely and open it again: pending purchases are delivered on launch. If it was a permanent purchase (no ads, ×2…), use <strong>Settings → Restore purchases</strong>. If it still doesn't arrive, write to us with the date and the receipt.</p>
<h3>I want a refund</h3>
<p>Refunds are handled by Apple (<a href="https://reportaproblem.apple.com">reportaproblem.apple.com</a>) or Google Play (from your Google account's order history).</p>
<h3>Rewarded videos don't load</h3>
<p>Check your internet connection and try again after a few seconds: sometimes there is no ad available at that moment.</p>
<h3>I want my data deleted</h3>
<p>See <a href="/en/delete-data">how to delete your data</a>.</p>
''')

pagina("en/legal.html","en","Legal notice · Ares Games","Legal notice for the Ares Games website.","legal",f'''
<h1>Legal notice</h1>
<p class="data">Last updated: {DATA_EN}</p>
<h2>Owner</h2>
<ul>
<li>Owner: <strong>[FULL NAME OR COMPANY NAME]</strong> (trade name: Ares Games)</li>
<li>Tax ID (NIF): <strong>[NIF]</strong></li>
<li>Address: <strong>[ADDRESS]</strong></li>
<li>Email: <a href="mailto:{CORREU}">{CORREU}</a></li>
<li>Activity: video game development and publishing.</li>
</ul>
<h2>Intellectual property</h2>
<p>The game Idle Frogs, its texts, graphics, characters and the content of this website belong to the owner or are used with permission. They may not be reproduced or distributed without authorisation.</p>
<h2>Liability</h2>
<p>The owner tries to keep the information on this site accurate but is not liable for any damage arising from its use or for the content of linked external sites.</p>
<h2>Governing law</h2>
<p>This site and the game are governed by Spanish law.</p>
''')

# 404
pagina("404.html","es","Página no encontrada · Ares Games","","",'''
<h1>Esta página no existe</h1>
<p>Vuelve al <a href="/">inicio</a>. · <span lang="en">This page doesn't exist: go back <a href="/en/">home</a>.</span></p>
''')
