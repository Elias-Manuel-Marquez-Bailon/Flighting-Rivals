# Ideas para sprites (PixelLab) y ficha del jefe final

> Notas de la sesión del 21/11/2026. Punto de partida para retomar el trabajo de arte.

## 1. Dónde me quedé
- Prueba gratis de PixelLab casi agotada: quedan **~7 generaciones**.
- **Decisión:** pagar **un solo mes** de PixelLab cuando estén definidos los diseños. Todavía no se ha pagado.
- **Antes de pagar:** definir a los personajes y generar bocetos de referencia con Gemini (hoja de personaje en vista lateral + poses clave).
- **Pendiente:** recibir las imágenes de Gemini, guardarlas en `Docs/Personajes/Referencias/` y crear los personajes en PixelLab a partir de ellas.

## 2. Resultados de la prueba de PixelLab
Personaje de prueba: **"Elias prototipo"** (id `c4d4f4c1-7340-4354-97bd-74c1acb895ef`), 96x96, vista lateral.

| Aspecto | Resultado |
| --- | --- |
| Mismo personaje en todos los frames | ✅ Excelente |
| Ataque (jab) | ✅ Sirve tal cual |
| Fondo/nivel | ✅ Sirve, 1 generación cada uno |
| Recibir golpe | ⚠️ Usar solo los frames 1–3 y el último (después el modelo inventa un golpe) |
| Bola de fuego | ⚠️ El efecto se ve bien, pero el proyectil debe ser un **sprite aparte** |

**Lo que funciona mejor:**
- Animación por texto (v3), con la pose de guardia como frame inicial y final, describiendo qué pasa en cada frame. Cuesta ~2–3 generaciones.
- Las animaciones prediseñadas (templates) son baratas pero no respetan la vista lateral.
- Solo hace falta generar mirando a la derecha. En Unity se voltea con `flipX`.
- En la prueba gratis solo corre 1 trabajo a la vez.

**Fondos:**
- El prompt debe decir "flat side-scrolling, eye-level, empty scene, no people, no top-down". Si no, sale visto desde arriba.
- Fondo bueno (campus con mural): https://api.pixellab.ai/mcp/images/d2e51e1e-cde7-4625-a8b4-57dcc51a2fa5/download
- **Escenario más largo que la pantalla con cámara que sigue a los peleadores:** sí se puede en Unity. La cámara va al punto medio entre los dos, con límites en las orillas; se puede hacer con un script corto o con Cinemachine. Para alargar el fondo: extenderlo a los lados con inpaint (recomendado) o hacer capas con parallax.

**Presupuesto para el mes pagado:**

| Qué | Generaciones |
| --- | --- |
| 7 personajes × ~25 | ~175 |
| 7 niveles × ~2 | ~14 |
| Especiales y repeticiones | ~20 |
| **Total** | **~200–210** |

## 3. Cómo pedirle bocetos a Gemini
A Gemini solo hay que pedirle **una hoja de personaje** por luchador y, opcionalmente, **3–5 poses clave** de sus ataques únicos. PixelLab resuelve las poses comunes (caminar, saltar, recibir golpe, KO).

Prompt base:
```
2D fighting game character sheet, 16-bit pixel art style, full body,
side view facing right, fighting guard stance, plain white background,
one character only, clear readable silhouette.
Character: [DESCRIPCIÓN]
```

Reglas: un personaje por imagen, mirando a la derecha, fondo liso, colores sólidos (máx. 16), sin personajes famosos ni logos reales.

**Poses clave por personaje** (cada uno: L + F + 1 especial + super, decidido el 23/11/2026; prompts listos en `Docs/Personajes/Prompts_Gemini.md`):
- **Elias:** guardia, empujón a dos manos, desaparecer en destello (blink), embestida del super.
  ✅ Decidido: sudadera **gris** y jeans (ver `Docs/Personajes/Referencias/Elias/`). El prototipo azul marino de PixelLab se descarta.
- **Leo:** guardia con la guitarra a la espalda, guitarrazo, rasgueo que lanza la onda, solo de guitarra (super).
- **Oscar:** guardia, brazo en garra, brazo látigo, tentáculo, forma monstruosa (super).
- **Panchito:** definir su apariencia primero. Poses: guardia con el arma, martillazo, tornado.
- **Personajes 5–7:** pendientes (sugerencia: uno con arma de alcance largo y otro defensivo con contraataques).

## 4. Jefe final: «El Sinodal»

> ✅ **Actualizado el 23/11/2026:** la ficha vigente está en `Docs/Personajes/Ficha_Boss.md`, adaptada a la imagen de Gemini (martillo de gabinete de PC, ropa negra, bandas de exámenes). Lo de abajo queda como historial.
Basado en un compañero de clase (confirmar que está de acuerdo antes de usar su cara).

### Prompt para Gemini
```
Create a 2D fighting game FINAL BOSS character in 16-bit pixel art style,
like a classic arcade fighting game sprite.

Base the face and body on the man in the middle of the attached photo:
short black hair, medium-brown skin, round friendly face, clean-shaven,
stocky solid build. Keep his face recognizable but slightly caricatured
and more intimidating (serious frown, glowing golden eyes).

Character concept: "El Sinodal" — the all-powerful thesis examiner who
rules the university. Costume:
- Long dark navy coat with gold trim, inspired by a varsity college jacket:
  white sleeves with navy and white stripes at the cuffs.
- Gold academic sash across the chest with a large seal emblem (no real logos).
- Dark trousers, polished black boots.
- Weapon: a giant rubber stamp held like a war hammer, its face reads "REPROBADO".
- Floating exam papers swirling around him with faint golden aura.

Pose: full body, side view facing right, powerful fighting stance,
stamp-hammer resting on his shoulder.
Plain white background, one character only, clear readable silhouette,
limited palette (max 16 solid colors), no text other than "REPROBADO" on the stamp.
```

Hoja de poses (opcional):
```
Now draw a 4-panel pose sheet of the same character, side view facing right:
1) slamming the stamp-hammer down, 2) throwing exam papers like shurikens,
3) raising the stamp to the sky with a golden aura, 4) victory pose with arms crossed.
```

### Ficha (borrador)
- **Arquetipo:** jefe / peso pesado con proyectil. Solo lo controla la CPU, en el último combate del torneo.
- **Concepto:** el sinodal que decide quién se gradúa y quién reprueba; pelea con un sello gigante de "REPROBADO" y una lluvia de exámenes.
- **Apariencia:** abrigo largo azul marino con ribete dorado (estilo chamarra universitaria, mangas blancas con franjas), banda dorada con sello, pantalón oscuro, botas negras, ojos dorados, aura dorada.

| Campo | Valor |
| --- | --- |
| HP | 1500 |
| Velocidad de caminar (u/s) | 2.8 |
| Fuerza de salto | 11 |
| Gravity scale | 3 |
| Hurtbox | 1.0 × 2.0 u (el arma no tiene hurtbox) |

| Ataque | Input | Daño | Inicio | Activo | Recup. | Hitbox | Efecto |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Codazo de Autoridad | L | 60 | 6 | 3 | 10 | 0.7×0.5, X+0.6 | Rápido para interrumpir |
| Sellazo | F | 140 | 16 | 4 | 20 | 1.0×0.8, X+0.8 | Derriba. Super armor frames 1–12 (aguanta 1 golpe) |
| **Lluvia de Exámenes** | E | 40 c/u | 12 | — | 16 | 0.4×0.4 proyectil | 3 hojas en abanico. Máx. 1 ráfaga en pantalla |
| **Sello de Reprobado** | E + adelante | 120 | 18 | 5 | 24 | 1.2×0.6 en el suelo, X+1.0 | Salta y aplasta con onda en el piso. Hay que saltarla. Castigable |
| **Examen Extraordinario** (Super) | S | 350 | 10 | 6 | 35 | Pantalla completa | Pantalla oscura 1 s y lluvia de hojas; si conecta, sello final de 100 con "REPROBADO" |

- **Combo:** L → L → F.
- **Excepción de jefe (decidido el 23/11/2026):** conserva **2 especiales** (E = Lluvia de Exámenes, E + adelante = Sello de Reprobado), aunque los demás personajes solo tienen 1. Pendiente: decidir si también será jugable o solo CPU; si se vuelve jugable, revisar su balance.
- **Balance:** más vida y daño que nadie, pero lento y castigable. La CPU usa el super en cuanto llena la barra.
- **Fase 2 (opcional):** bajo 40% de vida, el aura se vuelve roja y camina un 15% más rápido (estado `Enraged`).
- **Animaciones extra:** idle con el sello al hombro y hojas flotando; lanzamiento de hojas + sprite de la hoja (2 frames en bucle); salto pesado + onda en el suelo (reutilizable con Panchito); super; intro "Su calificación es…".
- **Visión final:** diálogo con cada personaje; tercera fase en una sala de titulación.

## 5. Siguientes pasos
1. Definir el diseño de los 7 personajes + el jefe (Gemini).
2. Pasar las imágenes de referencia y elegir el plan de PixelLab (~200+ generaciones al mes).
3. Crear en PixelLab: personaje base → idle → caminar → ataques → recibir golpe → KO → especiales.
4. Fondos: extender el del campus y hacer los demás niveles.
