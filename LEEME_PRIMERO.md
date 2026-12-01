# El Faro de Bruma 3D — Evaluación Sumativa N°04 (TILE22)

Continuación de la Evaluación 3 (mismo jugador, cámara y movimiento) con vidas, checkpoints,
dos escenarios conectados, temporizador, HUD en TextMeshPro y pantallas de Victoria/Derrota.

## Cómo abrirlo (Unity Hub, Unity 6000.2.3f1)
1. Descomprime el zip. Unity Hub > Añadir > Añadir proyecto desde el disco > carpeta `FarolBruma3D_Eval4`.
2. La primera vez demora. Al terminar, el proyecto **importa TextMeshPro solo y construye la escena**
   (aparece el aviso "Juego construido"). Si no pasa: menú **Farol Eval4 > 1. Construir el juego**.
   Si pide TextMeshPro: Window > TextMeshPro > Import TMP Essential Resources > Import, y vuelve a construir.
3. Abre `Assets/Scenes/Nivel_FarolDeBruma_Eval4` (menú Farol Eval4 > 2) y presiona Play.

Controles: WASD/flechas mover · Espacio saltar (solo apoyado) · Shift correr.

## Cómo está el juego
- Escenario 1 "Acantilado" (verde): plataforma baja, rampa, plataforma alta. 12 monedas.
- Compuerta roja al final del escenario 1: se abre sola al juntar las 12 monedas.
- Escenario 2 "Ruinas de Bruma" (morado): pasarela estrecha + arena circular con el Faro. 9 monedas.
- Victoria: todas las monedas (21). Derrota: 0 vidas o tiempo en 0.
- Tiempo inicial 180 s, 3 bonus de tiempo (cristal celeste, +15 s).

## Rúbrica -> dónde está
| Criterio | Implementación |
|---|---|
| A. Obstáculos | Barreras estáticas: `Escenario1/Barreras` (chicane, estrechamiento, bloques) y `Escenario2/Barreras` (pilares). 7 dinámicos en `Obstaculos`: patrullas (`ObstaculoPatrulla.cs`) y aspas giratorias (`ObstaculoGiratorio.cs`), tag `Peligro`, material "Peligro". |
| B. Vidas | `JuegoManager.PerderVida()`: 3 vidas, -1 por choque con `Peligro` (`Recolector.cs`) o caída (`Movimiento.cs`). Reaparece en el último `Checkpoint` con `ReaparecerEn()` (velocidad en cero). 0 vidas = Derrota. |
| C. Escenarios | `Compuerta.cs` bloqueada al inicio; `JuegoManager.RecogerMoneda()` la abre al juntar las monedas del escenario 1. `Checkpoint_3_Escenario2` actualiza el punto de reaparición al entrar. Cámara y control siguen igual. |
| D. Tiempo | `JuegoManager.Update()` descuenta `Time.deltaTime`; a 0 = Derrota. `BonusTiempo` (tag) suma 15 s en `SumarTiempo()`. |
| E. HUD | Canvas con TextMeshPro (CanvasScaler 1920x1080): Monedas x/21 + estado de la compuerta, Vidas y Tiempo en formato mm:ss. |
| F. Fin | `Panel_Victoria` / `Panel_Derrota` ocultos; se activan al terminar, muestran resumen, `Time.timeScale = 0` congela todo y el botón llama a `JuegoManager.Reiniciar()`. |

## Para la demostración
- Probar la derrota por tiempo rápido: selecciona `JuegoManager` en la Jerarquía y pon `Tiempo Inicial` = 20.
- Derrota por vidas: choca 3 veces con un obstáculo rojo o cáete 3 veces.
- Cada evento imprime en la Consola ([MONEDA], [VIDA], [CHECKPOINT], [COMPUERTA], [BONUS], [VICTORIA], [DERROTA]).
