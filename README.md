# Flappy Bird – Joviat 26/27

Versió ampliada del Flappy Bird treballat a classe.

- **Versió de Unity:** 6000.3.25f1 (Unity 6.3), Universal Render Pipeline 2D
- **Escena:** `Assets/Scenes/SampleScene.unity`
- **Plataformes:** editor de Unity i Android (APK, orientació horitzontal)

## Controls

| Acció | Editor / PC | Android |
|---|---|---|
| Començar la partida | Botó **Start**, clic a la pantalla o tecla **Espai** | Botó **Start** o tocar la pantalla |
| Impuls de l'ocell | Clic esquerre o tecla **Espai** | Tocar la pantalla |
| Tancar el diàleg de nou rècord | Botó **OK** | Botó **OK** |
| Reiniciar | Botó **Restart** | Botó **Restart** |

Els tocs sobre botons no compten com a impuls.

## Funcionalitats

1. **Fons amb paral·laxi** (`Background.cs`). En arrencar es creen prou còpies del sprite del fons per cobrir la càmera més un període sencer. Totes es col·loquen a partir del mateix desplaçament (`offset`), així que no hi pot haver espais entre elles. Les còpies alternen `flipX`, de manera que la vora dreta d'una rajola coincideix píxel a píxel amb la vora esquerra de la següent encara que la imatge no sigui *tileable*. El fons va a 0,6 u/s i les canonades a 3 u/s, que dona la sensació de profunditat. S'atura en acabar la partida.
2. **Puntuació i rècord** (`GameManager.cs`). *Score* i *Best* es veuen sempre a dalt a l'esquerra. Cada parella de canonades té un trigger al pas i suma un punt una sola vegada (`scored`). El rècord es desa amb `PlayerPrefs` (clau `BestScore`) i, si no n'hi ha cap, val 0. La puntuació actual es reinicia a 0 en cada partida.
3. **Diàleg de nou rècord.** Només apareix si `score > best` (igualar el rècord no compta). Es desa el nou rècord, s'actualitza el marcador, es mostra el diàleg amb la puntuació i sona l'efecte de nou rècord. `StopGame()` és idempotent, així que el diàleg només surt una vegada per partida.
4. **Efectes de so** (`Assets/Audio`). Impuls, col·lisió, inici, punt i nou rècord, reproduïts amb `PlayOneShot` des del `GameManager`. Cada so té el seu volum ajustable a l'Inspector. El so de nou rècord es reprodueix 0,6 s després del de col·lisió perquè no se solapin. Els sons s'han generat proceduralment per a aquest projecte (sense llicències de tercers).
5. **Animacions de l'ocell** (`Player.cs`). Animació per fotogrames amb els sprites del projecte: `flap-1…4` en bucle a 12 fps per al vol, i `got-hit-1/2` quan xoca (es reprodueix un cop i es queda a l'últim fotograma). Cada impuls reinicia el cicle d'ales. En reiniciar es carrega l'escena de nou i l'ocell torna a l'estat de vol.
6. **Inclinació.** L'angle objectiu és `velocitat_vertical × 6`, limitat a l'interval [-70°, +25°]. S'hi arriba amb una interpolació exponencial, ràpida quan puja (14) i més lenta quan cau (5), com a l'original.
7. **Física i jugabilitat.** Vegeu l'apartat següent.

## Paràmetres ajustats

Tots els valors es poden modificar a l'Inspector.

| Paràmetre | On | Abans | Ara | Efecte |
|---|---|---|---|---|
| Impuls | `Player.flapVelocity` | `AddForce(300)` | velocitat vertical = 7 u/s | Abans la força se sumava a la velocitat que ja tenia l'ocell: si queia ràpid, l'impuls quedava gairebé anul·lat. Ara cada pulsació **fixa** la velocitat vertical, i l'impuls és immediat i sempre igual. |
| Gravetat | `Player.gravityScale` | 1 | 2,6 | Caiguda més ràpida i progressiva. Amb 7 u/s d'impuls l'ocell puja uns 0,95 u (~1/10 de la pantalla) en ~0,27 s i després cau accelerant. |
| Velocitat màxima de caiguda | `Player.maxFallSpeed` | – | 10 u/s | Evita que l'ocell travessi la pantalla de cop després d'una caiguda llarga, i la jugada es pot recuperar. |
| Caixa de col·lisió de l'ocell | `Player.hitboxScale` | mida completa | 85 % del sprite | El sprite té vores transparents. Una caixa una mica més petita fa que els xocs coincideixin amb el que es veu. |
| Col·lisió de les canonades | `Pipe.Awake` | caixa més ampla que el sprite | mida exacta del sprite | Abans l'ocell podia xocar contra l'aire del voltant de la canonada. |
| Velocitat de les canonades | `Pipe.speed` | 0,02 u per pas de física (~1 u/s) | 3 u/s × `fixedDeltaTime` | Ritme més proper a l'original. Ara s'expressa en unitats per segon i el moviment es fa amb `Rigidbody2D.MovePosition`. |
| Freqüència d'aparició | `PipeSpawner.timeToSpawn` | 3 s | 1,5 s | Separació de 4,5 u entre canonades: hi ha temps per corregir l'altura entre una parella i la següent, però sense pauses llargues. |
| Mida del pas | `PipeSpawner.gapSize` | fixa al prefab (~4,9 u) | 2,7 u | Unes 4 vegades l'alçada de l'ocell, com a l'original. Exigent, però sempre es pot passar. |
| Altura del pas | marcadors `Top` / `Bottom` del spawner | – | entre -2,56 i 2,86 | El pas no queda mai enganxat al terra o al sostre, i les peces sempre cobreixen la pantalla. |
| Punt d'aparició | `PipeSpawner` | x = 4,8 (dins la pantalla) | vora dreta de la càmera + 1 | Les canonades ja no apareixen ni desapareixen dins de la pantalla en mòbils panoràmics. Es destrueixen quan surten per l'esquerra. |
| Fons | `Background.scrollSpeed` | estàtic | 0,6 u/s | 1/5 de la velocitat de les canonades, per a l'efecte de paral·laxi. |

### Independència dels FPS (editor vs Android)

- Tota la física (impuls, gravetat, moviment de les canonades i inclinació) es fa a `FixedUpdate` amb `Time.fixedDeltaTime` (50 Hz). Funciona igual a 30, 60 o 144 FPS.
- L'ocell i les canonades tenen **interpolació** al Rigidbody2D, perquè el moviment es vegi fluid encara que els FPS no coincideixin amb la física.
- L'entrada es llegeix a `Update` (no es perd cap toc) i l'impuls s'aplica al següent pas de física.
- `Application.targetFrameRate = 60`, perquè Android limita per defecte a 30 FPS.
- L'ocell té la posició X congelada i detecció de col·lisions contínua.

### Després de morir

En xocar, l'estat passa a `GameOver`:

- s'ignoren els tocs i no es donen més impulsos;
- les canonades i el fons s'aturen;
- deixen d'aparèixer canonades i els triggers ja no sumen punts;
- l'ocell cau amb l'animació d'impacte.

## Estructura de scripts

| Script | Responsabilitat |
|---|---|
| `GameManager` | Estats (Ready / Playing / GameOver), entrada, puntuació, `PlayerPrefs`, UI (Best, pantalla d'inici, diàleg de rècord) i sons |
| `Player` | Física de l'impuls, inclinació i animació per fotogrames |
| `Pipe` | Moviment, col·locació del pas, trigger de punt i autodestrucció |
| `PipeSpawner` | Aparició de canonades a intervals regulars i a una altura aleatòria |
| `PipeCollider` / `Border` | Avisen el `GameManager` quan l'ocell xoca |
| `Background` | Desplaçament continu del fons (paral·laxi) |

## Compilar l'APK

1. *File → Build Profiles → Android* (cal el mòdul Android instal·lat al Unity Hub) → *Switch Platform*.
2. *Build* → genera l'APK.

L'orientació està limitada a horitzontal (*Landscape Left/Right*).

Per esborrar el rècord durant les proves: *Edit → Clear All PlayerPrefs*.

## Entrega

- APK: _(enllaç)_
- Vídeo: _(enllaç YouTube)_
