# Plan de pruebas

Las pruebas combinan validación automática en batch y comprobaciones
manuales en el editor. Cada fase debe probarse antes de avanzar a la
siguiente.

## Fase 0 --- Preparación

-   [x] El proyecto importa y compila en Unity 6000.6.0f1 sin errores.
-   [x] El Input System sigue activo (Project Settings > Player > Active
    Input Handling = Input System Package).
-   [x] `Product Name` es `Fighting Rivals`.
-   [x] El identificador Android es `com.fightingrivals.game`.
-   [x] La orientación está limitada a horizontal y la autorrotación está
    desactivada.
-   [x] `Docs/PROJECT_MASTER.md`, `Docs/ASSET_SOURCES.md` y
    `Docs/TEST_PLAN.md` existen.
-   [x] `git status` no muestra `Library/`, `Temp/`, `Logs/`,
    `UserSettings/` ni archivos `.csproj`.

## Fase 1 --- Esqueleto navegable (histórico)

La validación de la Fase 1 (`Phase1Validator`, `PHASE1_VALIDATION_OK`) fue
reemplazada por `GameSceneValidator` al llegar el combate real. El
simulador temporal "Ganaste / Perdiste" ya no existe.

## Fases 2 a 6 --- Prototipo jugable

Validación automática (`GameSceneValidator`, menú
`Fighting Rivals > Validar escenas del prototipo` o en batch):

-   [x] `MainMenu.unity` y `FightScene.unity` están en Build Settings.
-   [x] Existen los controles (`Fighter/Move`, `Jump`, `LightAttack`,
    `HeavyAttack`, `Block`, `Game/Pause`), los datos de luchadores, ataques,
    round y CPU, y los prefabs `PlayerFighter` / `CPUFighter`.
-   [x] `FightScene` tiene arena con suelo y límites, 2 luchadores con
    oponente asignado, `RoundManager`, HUD, 2 barras de vida, pausa y
    resultado conectados; paneles de pausa y resultado inician ocultos.
-   [x] Ya no existe el simulador temporal de resultado.
-   [x] Resultado: `SCENE_VALIDATION_OK`.

Prueba automática de pelea (ejecutada una vez en batch durante el
desarrollo, Play mode sin ventana): la CPU se acerca y ataca, ambos reciben
daño, el K.O. termina el round y se muestra el resultado (`SMOKE_OK`).

Pruebas manuales en Play mode (pendientes de hacer con teclado):

Movimiento y arena

-   [ ] A/D y flechas mueven al jugador; caminar hacia atrás es un poco más
    lento.
-   [ ] Espacio salta; no se puede saltar en el aire.
-   [ ] Ningún luchador atraviesa el suelo ni sale por los lados.
-   [ ] Los luchadores no se quedan uno dentro del otro, ni encima de la
    cabeza del otro.
-   [ ] Cada luchador gira para mirar al rival al cruzarse.

Ataques, daño y bloqueo

-   [ ] J lanza un ataque ligero; K uno pesado más lento. El rectángulo
    amarillo aparece solo durante la parte activa del golpe.
-   [ ] Un golpe quita vida una sola vez (50 ligero, 120 pesado).
-   [ ] El rival golpeado parpadea, retrocede y no puede actuar un momento.
-   [ ] Mantener L bloquea (luchador azulado): un golpe de frente no quita
    vida; un golpe por la espalda sí.
-   [ ] No se puede atacar ni moverse mientras se bloquea o se está
    aturdido.

CPU

-   [ ] La CPU se acerca, ataca con pausas, a veces bloquea y a veces
    retrocede.
-   [ ] La CPU no vibra en el sitio ni ataca en todos los frames.
-   [ ] La CPU puede ganar si el jugador no hace nada.

Round y resultado

-   [ ] Al iniciar aparece "¡PELEA!" y nadie se mueve hasta que desaparece.
-   [ ] El temporizador baja de 60 a 0.
-   [ ] Al llegar una vida a 0: "K.O.", el perdedor cae, nadie se mueve y
    luego aparece GANASTE o PERDISTE.
-   [ ] Al acabarse el tiempo: "¡TIEMPO!" y gana quien tenga más vida
    (EMPATE si es igual).
-   [ ] Reintentar reinicia la pelea con vida completa y controles
    funcionando; Menú principal regresa al menú.

Pausa y opciones

-   [ ] Esc o el botón PAUSA congelan la pelea (el tiempo no baja).
-   [ ] Continuar reanuda; Reintentar y Menú principal funcionan desde la
    pausa.
-   [ ] No se puede pausar con la pantalla de resultado visible.
-   [ ] En Opciones, los sliders de Música y Efectos se guardan al volver a
    entrar al juego (se escuchan cuando haya audio asignado).

## Pelea al mejor de 3 rondas

- [ ] Al empezar se muestra "RONDA 1" y luego "¡PELEA!"; nadie se mueve hasta "¡PELEA!".
- [ ] Al ganar una ronda (K.O. o tiempo), ambos vuelven a su posición inicial con la vida llena y empieza "RONDA 2".
- [ ] Ganar 2 rondas termina la pelea: aparece GANASTE o PERDISTE.
- [ ] Con 1-1 la tercera ronda dice "RONDA FINAL".
- [ ] Una ronda empatada no suma; al terminar la ronda 3 gana quien lleve más rondas (con las mismas rondas: EMPATE).
- [ ] El luchador que quedó en K.O. se levanta (anima Idle) al empezar la siguiente ronda.

## Personaje elegido en la pelea

- [ ] `Fighting Rivals > Sprites en combate...` → "Generar los 6 personajes" crea `Data/Characters/<Nombre>.asset` y `CharacterRoster.asset` sin errores.
- [ ] "Probar pelea" con cualquier combinación (p. ej. Pedro vs Oscar) abre FightScene y cada lado muestra el personaje elegido, del mismo tamaño y con los pies en el suelo.
- [ ] Caminar, saltar, atacar ligero/pesado, bloquear, recibir golpe y K.O. usan las animaciones del personaje elegido.
- [ ] Entrar a Play normal (sin "Probar pelea", tras reiniciar Unity) usa los personajes de los prefabs.

## Especiales y barra de súper

Probar con "Probar pelea" (o desde la selección); sin personaje elegido no hay especial.

- [ ] Debajo de cada barra de vida aparece la barra de SÚPER vacía.
- [ ] La barra sube al golpear (+8), al recibir golpe (+5) y al bloquear (+3); al llenarse se pone amarilla y parpadea "SÚPER LISTO (S)".
- [ ] La barra se conserva entre rondas.
- [ ] **Leo — Onda Acústica (E / botón East):** anima el especial y lanza el proyectil hacia donde mira; hace 60 de daño; se puede bloquear (efecto azul, sin daño).
- [ ] Solo hay una onda de Leo en pantalla: pulsar E mientras vuela no lanza otra.
- [ ] La onda desaparece al chocar con el rival o al salir de la arena, y al empezar una ronda nueva.
- [ ] La CPU con Leo lanza ondas cuando el jugador está lejos.
- [ ] Un personaje sin especial todavía no hace nada al pulsar E.

## Fase 7 --- Android (pendiente)

Se añadirá cuando existan controles táctiles y una build de Android.
