# ShokuPan, el juego

Arcade idle de cocina para celular (vertical, una mano): llevas una panadería japonesa, horneas pan de nube
y atiendes clientes en días de 2 a 3 minutos. Este repositorio contiene el prototipo jugable con arte provisional.

El GDD no está en el repositorio porque incluye costos reales del negocio; se guarda en `Docs/` solo de forma local.

## Abrir y jugar

1. Abrir la carpeta con **Unity 6000.5.2f1** (URP con renderizador 2D).
2. Abrir la escena `Assets/ShokuPan/Scenes/Bakery.unity`.
3. Poner la vista Game en vertical (por ejemplo 1080 × 1920) y dar Play.

Controles en el editor: arrastrar con el mouse (joystick flotante) o WASD / flechas.
Para ver al bot jugar solo, activar **Bot Plays** en el objeto `Juego`.

## Estructura

| Carpeta | Qué hay |
| --- | --- |
| `Assets/ShokuPan/Scripts/Core` | Las reglas del juego en C# puro, sin Unity: fases, estaciones, anillos, clientes, economía, cierre. |
| `Assets/ShokuPan/Scripts/Game` | Lo que se ve y se toca: vistas, joystick, HUD, menú del cierre, luces por fase, guardado. |
| `Assets/ShokuPan/Scripts/Editor` | Menú **ShokuPan**: generar la escena, configurar el proyecto, simular el balance. |
| `Assets/ShokuPan/Data/GameData.asset` | **Datos de balance editables**: recetas, ingredientes, estaciones, mejoras, skills, días y reglas. |
| `Assets/ShokuPan/Art/Placeholder` | Arte provisional. Se reemplaza sobrescribiendo cada PNG con el mismo nombre. |
| `Assets/ShokuPan/Audio/Music` | Las 4 pistas de música (`abuela`, `cocina`, `lleno`, `cierre`). Se cambian sobrescribiendo el WAV con el mismo nombre. |
| `Assets/Plugins/iOS` | La vibración en iOS (UIKit). |
| `Assets/ShokuPan/Tests` | Pruebas de las reglas (EditMode) y una partida completa del bot en la escena (PlayMode). |
| `Tools` | Scripts para trabajar sin abrir el editor. |

## Contenido

Una partida nueva empieza con el **tutorial de la abuela**: el panadero es un niño que sigue a su abuela
por la cocina, hace un solo pan, lo vende a un cliente, friega y cierra la caja. Ella explica cada paso en un
cuadro de diálogo (retrato, nombre y texto que se escribe letra por letra) y camina hasta el mueble que toca.
Una historia corta lleva al **día 1**, que ya es tuyo: 5 clientes, sin prisa, con la flecha y los consejos
en la barra de arriba. Lo que se gana y se gasta en el tutorial no cuenta (`grandmaTutorial`,
`tutorialBreads` y `tutorialCustomers` en `GameData.asset`).

Días 1 a 21 con las 11 recetas del GDD:

- **Mesa de moldeado por familia** (Panes, Sandos, Rellenos, Plancha): cada puesto moldea la receta de su
  familia que más falta y la muestra en la repisa de arriba.
- **Puesto de matcha** (día 11) junto a la mesa de amasado: hace masa verde, que solo sirve para el Shokupan matcha.
- **Plancha** (día 13): cocina el chorizo o la chuleta; se lleva a la mesa de la Plancha y luego se trae la masa.
- **Familiar** (día 21): cada masa da 1 familiar y 2 Shokupan.
- La flecha del tutorial guía el día 1 y el primer uso de cada estación nueva.
- **Fila frente a la caja:** los clientes hacen fila por orden de llegada, el primero frente a la
  registradora, y avanzan cuando alguien se va. Es solo la vista: se puede atender a cualquiera cuyo
  pedido esté listo.

## Presentación

- **Tipografía:** [monogram](Assets/ShokuPan/Art/Fonts/monogram-LICENCIA.txt) (CC0, de Vinicius Menezio) en todo el juego,
  como asset SDF de TextMeshPro con una variante con contorno para los textos sobre la cocina.
  `ShokuPan > Regenerar escena del prototipo` la crea si falta y la deja como fuente por defecto.
- **Caminata en cuatro direcciones** para el panadero, el niño, la abuela y los clientes (de frente, de espaldas y de perfil).
- **Game feel** hecho a mano en [Juice.cs](Assets/ShokuPan/Scripts/Game/Juice.cs) y
  [KitchenView.Feel.cs](Assets/ShokuPan/Scripts/Game/KitchenView.Feel.cs): rebotes, vuelos, partículas por estación,
  carteles de fase, monedas que suben contando y estrellas que aparecen una por una. En la tienda del cierre,
  las monedas vuelan de la billetera a lo comprado y el contador baja; una mejora o habilidad además destella,
  suelta confeti y suena una fanfarria.
  Sin post-procesado ni sacudidas de cámara.

## Idiomas y ajustes

- **Español e inglés.** El juego arranca en el idioma del teléfono (español si está en español, catalán
  o vasco; si no, inglés) y se cambia desde el **engranaje** de arriba a la derecha, incluso a mitad de una
  frase de la abuela o en el menú del cierre. Los textos de la interfaz están en
  [Texts.cs](Assets/ShokuPan/Scripts/Game/Texts.cs). Los de los datos (recetas, ingredientes, mejoras,
  habilidades y avisos de los días) tienen su campo en inglés en `GameData.asset`: `nameEn`, `originEn`,
  `howToEn`, `descriptionEn` y `popupEn`. Si un campo en inglés queda vacío, se muestra el español.
- **Ajustes** (engranaje): música y efectos en 5 barritas (el ícono silencia y vuelve al nivel de antes),
  vibración sí/no e idioma. Con el menú abierto el día se detiene. Se guardan en el teléfono (PlayerPrefs),
  no en la partida: borrar la partida no los cambia.
- **Vibración** ([Haptics.cs](Assets/ShokuPan/Scripts/Game/Haptics.cs)), solo en momentos clave:

  | Momento | Vibración |
  | --- | --- |
  | Cobrar a un cliente; la fermentadora, el horno o la plancha terminan solos | toque suave |
  | Algo se está quemando o pasando | aviso |
  | Algo se echó a perder | aviso doble |
  | Se fue un cliente | golpe fuerte |
  | Día superado; mejora o habilidad nueva | éxito |
  | Día perdido | error |
  | Un ingrediente comprado llega a la despensa | toque suave |

  Android usa el vibrador del sistema (efectos predefinidos desde Android 10) e iOS los generadores de
  UIKit ([ShokuPanHaptics.mm](Assets/Plugins/iOS/ShokuPanHaptics.mm)). En el editor no vibra.
- **Música** ([MusicPlayer.cs](Assets/ShokuPan/Scripts/Game/MusicPlayer.cs)): `abuela` en el tutorial y su
  historia, `cocina` en la preparación, `lleno` con la tienda abierta y `cierre` desde que se cierra el local
  hasta el menú del cierre (sin cortarse en medio), también al perder el día. Las pistas se funden al cambiar;
  cocina y lleno siguen donde quedaron. Cada pista se repite fundiéndose consigo misma antes de terminar.
  El volumen relativo de cada una se ajusta en el objeto `Juego/Música`.

## Balancear sin programar

Todo lo que el GDD marca como propuesta está en `GameData.asset`: precios, tiempos, clientes por día,
paciencia, límite del fiado, costo urgente, bono de 3 estrellas, panes por masa, etc.
Después de cambiar algo, **ShokuPan > Simular balance con el bot** escribe en la consola cuánto gana
y cuántos clientes pierde un bot experto, uno normal y uno novato en cada día.

Con muchas recetas y masas de 6 panes, la dificultad sube por la variedad. Tres reglas lo controlan:

| Regla | Por defecto | Qué hace |
| --- | --- | --- |
| `fadeAfterDays` | 8 | Las recetas con 8 días o más se piden menos (el Shokupan del día 1 no). |
| `fadedRecipeWeight` | 0.15 | Cuánto se piden esas recetas viejas (1 = como cualquier otra). |
| `repeatItemChance` | 0.6 | Probabilidad de que un artículo extra del pedido repita el primero ("dos iguales"). |

Para volver a la regla del GDD sin cambios (los clientes piden cualquier receta por igual), poner
`fadeAfterDays` en 0 y `repeatItemChance` en 0.

## Herramientas

```powershell
# Pruebas de las reglas, en segundos y sin Unity
.\Tools\CoreRunner\run.ps1

# Simulador de balance: 21 días, 8 partidas por tipo de bot (acepta ajustes, p. ej. fade=0 repeat=0 bot=normal)
.\Tools\CoreRunner\run.ps1 balance 21 8

# Qué pedían los clientes que se fueron (días 11 a 21, 4 partidas, bot con 0.6 s de demora)
.\Tools\CoreRunner\run.ps1 lost 11 21 4 0.6

# Lo mismo dentro de Unity, sin abrir el editor (con el editor cerrado)
.\Tools\unity.ps1 editmode
.\Tools\unity.ps1 playmode   # el bot juega el tutorial y el día 1 (también en inglés); deja capturas en Logs\captures
.\Tools\unity.ps1 build      # configura el proyecto y regenera la escena

# Regenerar el arte provisional
python Tools\placeholder_art.py
```

`ShokuPan > Regenerar escena del prototipo` vuelve a generar `Bakery.unity` desde código:
los cambios hechos a mano en esa escena se pierden, los datos de balance no.
