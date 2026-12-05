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
| `Assets/ShokuPan/Tests` | Pruebas de las reglas (EditMode) y una partida completa del bot en la escena (PlayMode). |
| `Tools` | Scripts para trabajar sin abrir el editor. |

## Balancear sin programar

Todo lo que el GDD marca como propuesta está en `GameData.asset`: precios, tiempos, clientes por día,
paciencia, límite del fiado, costo urgente, bono de 3 estrellas, panes por masa, etc.
Después de cambiar algo, **ShokuPan > Simular balance con el bot** escribe en la consola cuánto gana
y cuántos clientes pierde un bot experto, uno normal y uno novato en cada día.

## Herramientas

```powershell
# Pruebas de las reglas, en segundos y sin Unity
.\Tools\CoreRunner\run.ps1

# Simulador de balance: 10 días, 8 partidas por tipo de bot
.\Tools\CoreRunner\run.ps1 balance 10 8

# Lo mismo dentro de Unity, sin abrir el editor (con el editor cerrado)
.\Tools\unity.ps1 editmode
.\Tools\unity.ps1 playmode   # el bot juega el día 1; deja capturas en Logs\captures
.\Tools\unity.ps1 build      # configura el proyecto y regenera la escena

# Regenerar el arte provisional
python Tools\placeholder_art.py
```

`ShokuPan > Regenerar escena del prototipo` vuelve a generar `Bakery.unity` desde código:
los cambios hechos a mano en esa escena se pierden, los datos de balance no.
