# Inventario de recursos externos

Este archivo registra todo recurso externo (sprites, animaciones, música,
efectos, fuentes, iconos) que se incorpore al proyecto. Sin una entrada
aquí, un recurso no debe considerarse aprobado.

## Reglas

-   No usar material extraído de juegos comerciales.
-   Verificar que la licencia permita uso académico y distribución en la
    entrega.
-   Registrar la URL exacta y la fecha de descarga.
-   Guardar los recursos del juego dentro de `Assets/_Project/Art/` o
    `Assets/_Project/Audio/`; los paquetes externos, en
    `Assets/_Project/ThirdParty/`.
-   Anotar cualquier modificación hecha al recurso original.

## Recursos registrados

| Recurso | Autor | URL | Licencia | Atribución | Fecha | Uso | Cambios |
| --- | --- | --- | --- | --- | --- | --- | --- |
| _Pendiente_ | | | | | | | |

## Plantilla de ficha

``` text
Nombre:
Autor:
URL de origen:
Licencia:
¿Requiere atribución?:
Fecha de descarga:
Uso en el juego:
Cambios realizados:
```

## Recursos integrados y generados

La UI usa componentes de `com.unity.ugui`, la fuente integrada
`LegacyRuntime.ttf` y los sprites por defecto de Unity UI (incluidos los
sliders de Opciones). No son recursos externos ni requieren atribución.

`Assets/_Project/Art/Placeholders/Square.png` es un cuadrado blanco de
16×16 generado por `GameSceneBuilder`. Se colorea para los luchadores y el
escenario provisionales; no es un recurso externo y se reemplazará por el
arte definitivo.

## Recursos de plantilla de Unity

Los archivos de `Assets/Welcome/`, `Assets/Settings/` y
`Assets/Scenes/SampleScene.unity` provienen de la plantilla 2D (URP) de
Unity. No forman parte del contenido del juego; `SampleScene` ya está
fuera de Build Settings y el resto se sustituirá durante el desarrollo.

## Sprites de personajes (PixelLab)

``` text
Nombre: Sprites de Leo (12 animaciones + proyectil «Onda Acústica»)
Autor: Generados por el equipo con PixelLab (plan de pago)
URL de origen: https://pixellab.ai
Licencia: Términos de servicio de PixelLab (https://pixellab.ai/termsofservice); uso propio con suscripción activa
¿Requiere atribución?: No
Fecha de descarga: 27/11/2026
Uso en el juego: Assets/_Project/Art/Characters/Leo/
Cambios realizados: Saturación +15 % (PIL); importados como Sprite, filtro Point, sin compresión
```

``` text
Nombre: Sprites de Alex (12 animaciones)
Autor: Generados por el equipo: poses clave con Gemini (convertidas a pixel art con script) y animaciones con PixelLab (plan de pago)
URL de origen: https://pixellab.ai · https://gemini.google.com
Licencia: Términos de servicio de PixelLab y de Google Gemini; uso propio
¿Requiere atribución?: No
Fecha de descarga: 27/11/2026
Uso en el juego: Assets/_Project/Art/Characters/Alex/
Cambios realizados: Selección de frames, efectos no deseados eliminados, «Recibir golpe» armado con pose de Gemini, saturación +15 %; importados como Sprite, filtro Point, sin compresión
```

``` text
Nombre: Sprites de Elias (14 animaciones)
Autor: Generados por el equipo: poses clave con Gemini (convertidas a pixel art con script) y animaciones con PixelLab (plan de pago)
URL de origen: https://pixellab.ai · https://gemini.google.com
Licencia: Términos de servicio de PixelLab y de Google Gemini; uso propio
¿Requiere atribución?: No
Fecha de descarga: 27/11/2026
Uso en el juego: Assets/_Project/Art/Characters/Elias/
Cambios realizados: Selección de frames, efectos no deseados eliminados con script, «Recibir golpe» armado con pose de Gemini, blanco del ojo retocado a mano en «Caminar», saturación +15 %; importados como Sprite, filtro Point, sin compresión
```

``` text
Nombre: Sprites de Oscar (13 animaciones + piezas de biomasa)
Autor: Generados por el equipo: poses clave con Gemini (convertidas a pixel art con script) y animaciones con PixelLab (plan de pago)
URL de origen: https://pixellab.ai · https://gemini.google.com
Licencia: Términos de servicio de PixelLab y de Google Gemini; uso propio
¿Requiere atribución?: No
Fecha de descarga: 27/11/2026
Uso en el juego: Assets/_Project/Art/Characters/Oscar/
Cambios realizados: Selección de frames, efectos no deseados eliminados con script, «Recibir golpe» armado con pose de Gemini, antebrazos del bloqueo recoloreados a biomasa, piel y tenis del super recoloreados a los tonos de la pose base, piezas del tentáculo (Biomasa/) recortadas del látigo, saturación +15 %; importados como Sprite, filtro Point, sin compresión
```

``` text
Nombre: Efecto de impacto (7 cuadros golpe + 7 cuadros bloqueo)
Autor: Generado por el equipo con el VFX workbench de PixelLab (preset impact_burst ajustado; plan de pago)
URL de origen: https://pixellab.ai
Licencia: Términos de servicio de PixelLab; uso propio
¿Requiere atribución?: No
Fecha de descarga: 01/12/2026
Uso en el juego: Assets/_Project/Art/Efectos/Impacto/
Cambios realizados: Escalado a 96x96, cuadros vacíos del final quitados; versión de bloqueo (ImpactoBloqueo_XX) con el tono girado de naranja a azul por script; importados como Sprite, filtro Point, sin compresión
```

``` text
Nombre: Destello eléctrico del Blink de Elias (22 cuadros)
Autor: Generado por el equipo con el VFX workbench de PixelLab (preset volt_impact ajustado; plan de pago)
URL de origen: https://pixellab.ai
Licencia: Términos de servicio de PixelLab; uso propio
¿Requiere atribución?: No
Fecha de descarga: 02/12/2026
Uso en el juego: Assets/_Project/Art/Characters/Elias/Efectos/DestelloElectrico/
Cambios realizados: Cortado de la hoja de 32 cuadros (se quitaron los 10 finales casi vacíos); importados como Sprite, filtro Point, sin compresión
```

``` text
Nombre: Aura de fuego y golpe de fuego del súper de Alex (8 + 9 cuadros)
Autor: Generados por el equipo con el VFX workbench de PixelLab (presets aura y explosion ajustados; plan de pago)
URL de origen: https://pixellab.ai
Licencia: Términos de servicio de PixelLab; uso propio
¿Requiere atribución?: No
Fecha de descarga: 03/12/2026
Uso en el juego: Assets/_Project/Art/Characters/Alex/Efectos/AuraFuego/ y GolpeFuego/
Cambios realizados: Cortados de sus hojas (se quitaron los cuadros vacíos del golpe); importados como Sprite, filtro Point, sin compresión
```

``` text
Nombre: Zarpazo del súper de Oscar (6 cuadros)
Autor: Generado por el equipo con el VFX workbench de PixelLab (preset slash_arc en rojo y blanco; plan de pago)
URL de origen: https://pixellab.ai
Licencia: Términos de servicio de PixelLab; uso propio
¿Requiere atribución?: No
Fecha de descarga: 03/12/2026
Uso en el juego: Assets/_Project/Art/Characters/Oscar/Efectos/Zarpazo/
Cambios realizados: Cortado de su hoja (se quitó el cuadro vacío final); importados como Sprite, filtro Point, sin compresión
```

``` text
Nombre: Terremoto del súper de Panchito (13 cuadros)
Autor: Generado por el equipo con el VFX workbench de PixelLab (preset shockwave + piezas ground_cracks y debris_burst en tonos de piedra; plan de pago)
URL de origen: https://pixellab.ai
Licencia: Términos de servicio de PixelLab; uso propio
¿Requiere atribución?: No
Fecha de descarga: 03/12/2026
Uso en el juego: Assets/_Project/Art/Characters/Panchito/Efectos/Terremoto/
Cambios realizados: Cortado de su hoja (se quitó el cuadro vacío final); importados como Sprite, filtro Point, sin compresión
```
