# Esdeveniments de joc (v1 de testers)

Cada esdeveniment és una fila de `public.esdeveniments`:
`user_id` (el jugador), `sessio` (una per obertura del joc), `moment` (hora del mòbil, UTC),
`nom`, `dades` (JSON), `versio` i `plataforma`.

Dins de `dades`, a més del que diu cada esdeveniment, sempre hi va el **context**:

| camp | què és |
|---|---|
| `zona` | país·territori on és (0 = primer territori del primer país) |
| `pas_guia` | pas de la guia inicial (i si ja s'ha acabat, el total) |
| `pantans` | pantans comprats al territori |
| `nivell_tren` | nivell del tren |
| `doblers` | log10 dels diners (12 = un bilió): per comparar sense números gegants |
| `gemes` | gemes que té |
| `t` | segons des que ha obert el joc |

Els esdeveniments es guarden al mòbil i s'envien en lots (cada 30 s, o en passar a segon pla).
Sense connexió s'acumulen (fins a 1000) i surten quan torna.

## Sessió

| nom | quan | dades |
|---|---|---|
| `sessio_inici` | obre el joc | `primera_vegada`, `segons_fora`, `dispositiu`, `so`, `idioma` |
| `sessio_pausa` | passa a segon pla (o es tanca: `tancat`) | `segons_de_sessio` |
| `sessio_represa` | torna al joc sense tancar-lo | `segons_fora` |
| `offline_recollit` | recull el que ha guanyat fora | `doblers` (log10), `x2`, `segons_fora` |

## Guies

`guia`: `inicial`, `client` (el primer client), `auto` (Recollir sol), `cuina`, `pa`.
`pas`: el número del pas dins de la guia (a `cuina` i `pa`, l'ordre dels passos del codi).

| nom | quan | dades |
|---|---|---|
| `guia_pas` | surt un pas | `guia`, `pas` |
| `guia_fet` | el pas s'acaba (o la guia s'amaga) | `guia`, `pas`, `segons` |
| `guia_saltat` | prem saltar | `guia`, `pas` |

## Progrés i economia

| nom | quan | dades |
|---|---|---|
| `panta_comprat` | compra un pantà | `index`, `preu` (log10) |
| `millora` | puja de nivell | `unitat` (`panta_3`, `tren`...), `de`, `a` |
| `encarregat_contractat` | contracta | `lloc`, `raresa`, `efecte`, `preu` (log10) |
| `encarregat_assignat` | n'assigna o en treu un | `lloc`, `index`, `treure` |
| `habilitat` | activa una habilitat | `lloc`, `efecte`, `raresa` |
| `barrera` | una barrera | `nom`, `accio` (`inicia` / `video` / `gemes` / `oberta`), `segons` (que dura o que quedaven), `gemes_pagades` |
| `territori_comprat` | compra un territori al mapa | `pais`, `territori` |
| `viatge` | canvia de territori o país | `de`, `a` (zones) |
| `restaurant_reparat` | repara el restaurant | — |

## Cuina i comandes

| nom | quan | dades |
|---|---|---|
| `granota_assignada` | mou una granota al panell del pantà | `panta`, `granota`, `a` (id de mosca o `or`) |
| `caca_acabada` | una granota porta una mosca | `id`, `panta`, `granota`, `auto` (al rebost directament) |
| `caca_accelerada` | l'acaba abans d'hora | `id`, `via` (`gemes` / `video` / `gratis`), `segons` que quedaven |
| `recollida` | recull bombolles | `panta`, `quantes` |
| `rebost_ple` | vol recollir i el rebost és ple | `panta` |
| `plat_encuat` / `plat_cancellat` | cuina o en treu un | `id`; al cancel·lar, `perduts` |
| `comanda_servida` | serveix un client | `rang`, `linies`, `diners` (log10), `guiada`, `completada_amb` (`res` / `gemes` / `video`) |
| `comanda_rebutjada` | rebutja un client | `rang`, `guiada` |

## Botiga, gemes i anuncis

| nom | quan | dades |
|---|---|---|
| `compra` | compra a la botiga | `producte`, `pagament`, `doble`, `preu` (gemes) |
| `calendari` | recull el dia | `dia`, `x2` |
| `anunci` | prem un vídeo | `resultat` (`vist` / `tancat` / `no_disponible`: encara no n'hi havia cap de carregat / `error` / `sense_anuncis`) |
| `anunci_error` | AdMob falla (com a molt 30 per sessió) | `fase` (`consentiment` / `formulari` / `sense_consentiment` / `carrega` / `mostrar` / `opcions_de_privacitat`), `codi`, `missatge` |
| `gemes` | gasta gemes | `quantes` (on: l'esdeveniment del costat, p. ex. `caca_accelerada` o `barrera`) |

## Interfície

| nom | quan | dades |
|---|---|---|
| `panell` | obre o tanca un panell | `nom` (`Millora`, `Encarregats`, `Botiga`, `Panta`, `Cuina`, `Comandes`, `Inventari`, `Calendari`, `Produccio`, `Compte`, `Ajustos`, `InfoDeProducte`), `obert`, `segons` (en tancar) |
| `toc` | prem un botó o una casella de la UI, o toca alguna cosa del món | `boto`: el camí (`CanvasCuina/PanellDeCuina/BotoTancar`; al món, `mon/...`); a les caselles, `valor` |

## Compte i errors

| nom | quan | dades |
|---|---|---|
| `compte` | vincula, entra, carrega del núvol o tanca la sessió | `accio` (`vincular` / `entrar` / `carregar_del_nuvol` / `tancar_sessio`); a `entrar`, `mateix` (era el mateix compte) |
| `compte_error` | entrar, vincular o eliminar falla | `fase` (`apple` / `web` / `tornada` / `entrar` / `vincular` / `baixar` / `eliminar`), `detall` |
| `error` | una excepció o un error del joc | `missatge`, `on` (les 3 primeres línies), com a molt 20 per sessió |

## Consultes (SQL Editor)

Embut de la guia inicial (quants jugadors arriben a cada pas):

```sql
select (dades->>'pas')::int as pas, count(distinct user_id) as jugadors
from esdeveniments
where nom = 'guia_pas' and dades->>'guia' = 'inicial'
group by 1 order by 1;
```

On ho deixen: l'últim esdeveniment de cada jugador que fa més d'un dia que no torna:

```sql
with ultim as (
  select distinct on (user_id) user_id, moment, nom, dades
  from esdeveniments order by user_id, moment desc
)
select nom, dades->>'pas_guia' as pas_guia, dades->>'pantans' as pantans, count(*) as jugadors
from ultim
where moment < now() - interval '1 day'
group by 1, 2, 3 order by jugadors desc;
```

Botons més i menys tocats:

```sql
select dades->>'boto' as boto, count(*) as tocs, count(distinct user_id) as jugadors
from esdeveniments where nom = 'toc'
group by 1 order by tocs desc;
```

Durada de les sessions per jugador:

```sql
select user_id, count(*) as sessions, round(avg((dades->>'segons_de_sessio')::numeric)) as segons_de_mitjana
from esdeveniments where nom = 'sessio_pausa'
group by 1 order by sessions desc;
```

Errors:

```sql
select dades->>'missatge' as missatge, versio, count(*) as vegades, count(distinct user_id) as jugadors
from esdeveniments where nom = 'error'
group by 1, 2 order by vegades desc;
```

Per què fallen els vídeos:

```sql
select moment, plataforma, dades->>'fase' as fase, dades->>'codi' as codi, dades->>'missatge' as missatge
from esdeveniments where nom = 'anunci_error' order by moment desc limit 50;
```
