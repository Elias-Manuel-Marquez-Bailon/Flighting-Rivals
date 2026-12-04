using UnityEngine;
using UnityEngine.UI;

namespace FightingRivals.UI
{
    // Estilo pixel art para paneles y botones, a juego con los personajes.
    // Dibuja por código dos texturas pequeñas (sin archivos de arte):
    //   - Relleno: esquinas escalonadas, brillo arriba/izquierda y sombra abajo/derecha.
    //     Es gris/blanco para que el color del panel o del botón (incluido el naranja al
    //     pasar el mouse) se vea encima.
    //   - Marco: contorno negro + borde dorado con luz y sombra. Va en un hijo aparte para
    //     que no lo tiña el color del botón.
    // Las dos se estiran con "9-slice" (Image.Type.Sliced) y cada píxel de la textura
    // se ve de PixelSize x PixelSize en pantalla.
    public static class PixelUI
    {
        public const float PixelSize = 4f;

        public static readonly Color Gold = new Color(1f, 0.78f, 0.2f, 1f);
        public static readonly Color Cream = new Color(1f, 0.93f, 0.7f, 1f);
        public static readonly Color WinePanel = new Color(0.24f, 0.06f, 0.09f, 0.9f);
        public static readonly Color ButtonNormal = new Color(0.5f, 0.08f, 0.1f, 1f);
        public static readonly Color ButtonHover = new Color(0.95f, 0.45f, 0.1f, 1f);
        public static readonly Color ButtonPressed = new Color(1f, 0.75f, 0.2f, 1f);

        private const int Size = 12;    // Tamaño de las texturas (en píxeles de arte).
        private const int Border = 4;   // Parte que no se estira (esquinas y bordes).

        private static Sprite fillSprite;
        private static Sprite frameSprite;

        // Panel: relleno pixel del color dado + marco dorado.
        public static void StylePanel(Image panel, Color color)
        {
            if (panel == null)
            {
                return;
            }

            RemoveOldEffects(panel.gameObject);
            SetFill(panel);
            panel.color = color;
            AddFrame(panel.transform);
        }

        // Botón: rojo oscuro, naranja al pasar el mouse, texto crema con sombra.
        public static void StyleButton(Button button)
        {
            if (button == null)
            {
                return;
            }

            var image = button.targetGraphic as Image;
            if (image != null)
            {
                RemoveOldEffects(image.gameObject);
                SetFill(image);
                image.color = Color.white;   // El color lo ponen los estados de abajo.
            }

            var colors = button.colors;
            colors.normalColor = ButtonNormal;
            colors.highlightedColor = ButtonHover;
            colors.selectedColor = ButtonHover;
            colors.pressedColor = ButtonPressed;
            colors.disabledColor = new Color(0.35f, 0.35f, 0.38f, 1f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            AddFrame(button.transform);
            var label = button.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                label.color = Cream;
                AddShadow(label.gameObject);
            }
        }

        // Botón que ya maneja su propio color por código (cartas de personaje, puntos del mapa):
        // solo cambia la forma y pone el marco; el color lo sigue poniendo su script.
        public static void StyleShapeOnly(Button button)
        {
            if (button == null)
            {
                return;
            }

            var image = button.targetGraphic as Image;
            if (image != null)
            {
                RemoveOldEffects(image.gameObject);
                SetFill(image);
            }

            AddFrame(button.transform);
        }

        // Sombra de texto de 1 píxel de arte, dura (sin degradado), estilo pixel.
        public static void AddShadow(GameObject target)
        {
            if (target.GetComponent<Shadow>() != null)
            {
                return;
            }

            var shadow = target.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
            shadow.effectDistance = new Vector2(3f, -3f);
        }

        private static void SetFill(Image image)
        {
            image.sprite = GetFillSprite();
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            image.pixelsPerUnitMultiplier = 1f / PixelSize;
        }

        private static void AddFrame(Transform parent)
        {
            if (parent.Find("MarcoPixel") != null)
            {
                return;
            }

            var rect = new GameObject("MarcoPixel", typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.SetAsFirstSibling();   // Detrás del texto y de los retratos, encima del relleno.
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;

            var frame = rect.gameObject.AddComponent<Image>();
            frame.sprite = GetFrameSprite();
            frame.type = Image.Type.Sliced;
            frame.fillCenter = false;
            frame.pixelsPerUnitMultiplier = 1f / PixelSize;
            frame.raycastTarget = false;
        }

        // Quita el borde/sombra suave de la versión anterior del estilo.
        private static void RemoveOldEffects(GameObject target)
        {
            foreach (var effect in target.GetComponents<Shadow>())   // Outline también es Shadow.
            {
                Object.Destroy(effect);
            }
        }

        // ---------- Texturas dibujadas por código ----------

        // ¿El píxel (x, y) queda fuera por la esquina escalonada? (2 píxeles de escalón)
        private static bool IsCorner(int x, int y)
        {
            int cx = Mathf.Min(x, Size - 1 - x);
            int cy = Mathf.Min(y, Size - 1 - y);
            return cx + cy < 2;
        }

        private static Sprite GetFillSprite()
        {
            if (fillSprite != null)
            {
                return fillSprite;
            }

            var texture = NewTexture();
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float shade = 0.85f;
                    if (y >= Size - 3 || x <= 2)
                    {
                        shade = 1f;          // Brillo arriba e izquierda.
                    }
                    else if (y <= 2 || x >= Size - 3)
                    {
                        shade = 0.62f;       // Sombra abajo y derecha.
                    }

                    texture.SetPixel(x, y, IsCorner(x, y) ? Color.clear : new Color(shade, shade, shade, 1f));
                }
            }

            fillSprite = Finish(texture);
            return fillSprite;
        }

        private static Sprite GetFrameSprite()
        {
            if (frameSprite != null)
            {
                return frameSprite;
            }

            var light = new Color(1f, 0.92f, 0.55f, 1f);
            var dark = new Color(0.62f, 0.38f, 0.06f, 1f);
            var texture = NewTexture();
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    int edge = Mathf.Min(Mathf.Min(x, Size - 1 - x), Mathf.Min(y, Size - 1 - y));
                    Color color = Color.clear;
                    if (!IsCorner(x, y))
                    {
                        bool outer = edge == 0 || (Mathf.Min(x, Size - 1 - x) + Mathf.Min(y, Size - 1 - y) == 2);
                        if (outer)
                        {
                            color = Color.black;                                          // Contorno.
                        }
                        else if (edge == 1)
                        {
                            color = (y >= Size - 2 || x <= 1) ? light : Gold;             // Luz.
                        }
                        else if (edge == 2)
                        {
                            color = (y <= 2 || x >= Size - 3) ? dark : Gold;              // Sombra.
                        }
                    }

                    texture.SetPixel(x, y, color);
                }
            }

            frameSprite = Finish(texture);
            return frameSprite;
        }

        // ---------- Estrella (pantalla de resultado) ----------

        // Forma de la estrella: # = relleno. El contorno negro y la luz/sombra se calculan solos.
        private static readonly string[] StarShape =
        {
            ".......#.......",
            "......###......",
            "......###......",
            ".....#####.....",
            "###############",
            ".#############.",
            "..###########..",
            "...#########...",
            "...#########...",
            "..###########..",
            "..#####.#####..",
            ".####.....####.",
            ".###.......###.",
        };

        private static Sprite starOn;
        private static Sprite starOff;

        // Estrella ganada (dorada) o no ganada (gris).
        public static Sprite GetStarSprite(bool earned)
        {
            if (earned && starOn != null)
            {
                return starOn;
            }

            if (!earned && starOff != null)
            {
                return starOff;
            }

            var main = earned ? new Color(0.97f, 0.84f, 0.15f, 1f) : new Color(0.42f, 0.42f, 0.46f, 1f);
            var light = earned ? new Color(1f, 0.95f, 0.6f, 1f) : new Color(0.62f, 0.62f, 0.66f, 1f);
            var dark = earned ? new Color(0.96f, 0.66f, 0.15f, 1f) : new Color(0.28f, 0.28f, 0.32f, 1f);

            int rows = StarShape.Length;
            int cols = StarShape[0].Length;
            int width = cols + 2;    // +1 píxel de contorno por lado.
            int height = rows + 2;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Color color = Color.clear;
                    if (IsStar(x, y))
                    {
                        color = main;
                        if (!IsStar(x - 1, y) || !IsStar(x, y + 1))
                        {
                            color = light;       // Borde de arriba o de la izquierda.
                        }
                        else if (!IsStar(x + 1, y) || !IsStar(x, y - 1))
                        {
                            color = dark;        // Borde de abajo o de la derecha.
                        }
                    }
                    else if (IsStar(x - 1, y) || IsStar(x + 1, y) || IsStar(x, y - 1) || IsStar(x, y + 1))
                    {
                        color = Color.black;     // Contorno.
                    }

                    texture.SetPixel(x, y, color);
                }
            }

            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
            if (earned)
            {
                starOn = sprite;
            }
            else
            {
                starOff = sprite;
            }

            return sprite;
        }

        // (x, y) en coordenadas de la textura (y = 0 abajo), con 1 píxel de margen.
        private static bool IsStar(int x, int y)
        {
            int col = x - 1;
            int row = StarShape.Length - y;   // La fila 0 del dibujo es la de arriba.
            return row >= 0 && row < StarShape.Length && col >= 0 && col < StarShape[0].Length && StarShape[row][col] == '#';
        }

        private static Texture2D NewTexture()
        {
            return new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,   // Píxeles nítidos, sin difuminar.
                wrapMode = TextureWrapMode.Clamp
            };
        }

        private static Sprite Finish(Texture2D texture)
        {
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(Border, Border, Border, Border));
        }
    }
}
