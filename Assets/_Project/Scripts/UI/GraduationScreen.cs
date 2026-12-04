using System.Collections;
using System.Collections.Generic;
using FightingRivals.Core;
using UnityEngine;
using UnityEngine.UI;

namespace FightingRivals.UI
{
    // Pantalla final al vencer al jefe (El Sinodal): "¡FELICIDADES! TE HAS GRADUADO DE LA UTEZ",
    // el nombre de la cuenta, birrete y diploma pixel art, confeti cayendo y estrellas que brillan.
    // Se crea por código encima del panel de resultado (no edita la escena).
    public class GraduationScreen : MonoBehaviour
    {
        private const int ConfettiCount = 90;

        private static readonly Color[] ConfettiColors =
        {
            new Color(1f, 0.82f, 0.2f), new Color(0.95f, 0.25f, 0.3f), new Color(0.3f, 0.75f, 1f),
            new Color(0.4f, 0.9f, 0.4f), new Color(0.85f, 0.45f, 1f), Color.white
        };

        private readonly List<RectTransform> confetti = new List<RectTransform>();
        private readonly List<Vector3> confettiSpeed = new List<Vector3>();   // x, y = velocidad; z = giro.
        private readonly List<RectTransform> sparkles = new List<RectTransform>();
        private RectTransform area;
        private RectTransform title;

        public static void Show(Transform canvas, Font font, ResultPanelController result)
        {
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            var root = NewRect("PantallaGraduacion", canvas);
            Stretch(root);
            root.SetAsLastSibling();
            var background = root.gameObject.AddComponent<Image>();
            background.color = new Color(0.03f, 0.04f, 0.12f, 0.93f);

            var screen = root.gameObject.AddComponent<GraduationScreen>();
            screen.Build(font, result);
        }

        // Al perder contra el jefe: tarjeta pixel del 7.º cuatrimestre (Resources/Resultado/Septimo)
        // y "LO SENTIMOS, <nombre>. TIENES QUE REPETIR LA INGENIERÍA... ¡TE REGRESAS A SÉPTIMO!".
        public static void ShowRepeat(Transform canvas, Font font, ResultPanelController result)
        {
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            var root = NewRect("PantallaRepetir", canvas);
            Stretch(root);
            root.SetAsLastSibling();
            var background = root.gameObject.AddComponent<Image>();
            background.color = new Color(0.08f, 0.02f, 0.03f, 0.94f);

            var screen = root.gameObject.AddComponent<GraduationScreen>();
            screen.BuildRepeat(font, result);
        }

        private void BuildRepeat(Font font, ResultPanelController result)
        {
            area = (RectTransform)transform;
            var red = new Color(1f, 0.3f, 0.25f);

            string playerName = PlayerAccounts.HasCurrent ? PlayerAccounts.Current : "ESTUDIANTE";
            AddText(font, "LO SENTIMOS, " + playerName.ToUpper(), 84, red, new Vector2(0f, 440f), new Vector2(1800f, 110f));
            AddText(font, "TIENES QUE REPETIR LA INGENIERÍA... ¡TE REGRESAS A SÉPTIMO!", 46, Color.white, new Vector2(0f, 355f), new Vector2(1800f, 70f));

            var texture = Resources.Load<Texture2D>("Resultado/Septimo");
            if (texture != null)
            {
                var card = NewRect("TarjetaSeptimo", area);
                card.sizeDelta = new Vector2(1000f, 1000f * texture.height / texture.width);
                var image = card.gameObject.AddComponent<Image>();
                image.sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
                image.raycastTarget = false;
                StartCoroutine(DropCard(card, new Vector2(0f, 20f)));
            }

            AddButton(font, "REINTENTAR", new Vector2(-440f, -420f), result.Retry);
            AddButton(font, "VOLVER AL MAPA", new Vector2(0f, -420f), result.ReturnToMap);
            AddButton(font, "MENÚ PRINCIPAL", new Vector2(440f, -420f), result.ReturnToMenu);
        }

        // La tarjeta cae desde arriba y rebota un poco al llegar.
        private static IEnumerator DropCard(RectTransform card, Vector2 target)
        {
            var start = target + new Vector2(0f, 900f);
            const float duration = 0.7f;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / duration)
            {
                // Rebote: baja, se pasa un poco y regresa.
                float k = 1f - Mathf.Pow(1f - t, 3f);
                float bounce = Mathf.Sin(t * Mathf.PI * 2.5f) * (1f - t) * 0.08f;
                card.anchoredPosition = Vector2.LerpUnclamped(start, target, k + bounce);
                yield return null;
            }

            card.anchoredPosition = target;
        }

        private void Build(Font font, ResultPanelController result)
        {
            area = (RectTransform)transform;

            // Confeti detrás del texto.
            for (int i = 0; i < ConfettiCount; i++)
            {
                var piece = NewRect("Confeti", area);
                piece.anchorMin = piece.anchorMax = new Vector2(0.5f, 0.5f);
                piece.sizeDelta = new Vector2(Random.Range(10f, 18f), Random.Range(16f, 28f));
                var image = piece.gameObject.AddComponent<Image>();
                image.color = ConfettiColors[Random.Range(0, ConfettiColors.Length)];
                image.raycastTarget = false;
                ResetConfetti(piece, true);
                confetti.Add(piece);
                confettiSpeed.Add(new Vector3(Random.Range(-60f, 60f), Random.Range(-260f, -140f), Random.Range(-240f, 240f)));
            }

            AddSprite("Birrete", GetCapSprite(), new Vector2(-560f, 230f), 260f, -12f);
            AddSprite("Diploma", GetDiplomaSprite(), new Vector2(560f, 230f), 300f, 14f);

            title = AddText(font, "¡FELICIDADES!", 130, PixelUI.Gold, new Vector2(0f, 300f), new Vector2(1100f, 170f));
            AddText(font, "TE HAS GRADUADO DE LA UTEZ", 70, Color.white, new Vector2(0f, 160f), new Vector2(1500f, 100f));

            string playerName = PlayerAccounts.HasCurrent ? PlayerAccounts.Current : "ESTUDIANTE";
            AddText(font, playerName.ToUpper(), 96, PixelUI.Cream, new Vector2(0f, 20f), new Vector2(1400f, 130f));

            string character = MatchSetup.PlayerCharacter != null ? MatchSetup.PlayerCharacter.displayName : "";
            if (character.Length > 0)
            {
                AddText(font, "con " + character, 44, new Color(0.8f, 0.85f, 1f), new Vector2(0f, -70f), new Vector2(1000f, 70f));
            }

            AddButton(font, "VOLVER AL MAPA", new Vector2(-230f, -300f), result.ReturnToMap);
            AddButton(font, "MENÚ PRINCIPAL", new Vector2(230f, -300f), result.ReturnToMenu);

            StartCoroutine(SparkleLoop());
        }

        // Tiempo sin escala: el juego puede quedar en cámara lenta al terminar la pelea.
        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < confetti.Count; i++)
            {
                var piece = confetti[i];
                var speed = confettiSpeed[i];
                float sway = Mathf.Sin(Time.unscaledTime * 2f + i) * 40f;
                piece.anchoredPosition += new Vector2(speed.x + sway, speed.y) * dt;
                piece.localRotation *= Quaternion.Euler(0f, 0f, speed.z * dt);
                if (piece.anchoredPosition.y < -600f)
                {
                    ResetConfetti(piece, false);
                }
            }

            if (title != null)
            {
                title.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 3f) * 0.04f);
            }
        }

        private static void ResetConfetti(RectTransform piece, bool anywhere)
        {
            float y = anywhere ? Random.Range(-540f, 700f) : Random.Range(560f, 700f);
            piece.anchoredPosition = new Vector2(Random.Range(-980f, 980f), y);
            piece.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        }

        // Estrellitas que aparecen, giran y se desvanecen alrededor del título.
        private IEnumerator SparkleLoop()
        {
            while (true)
            {
                var star = NewRect("Estrellita", area);
                star.anchorMin = star.anchorMax = new Vector2(0.5f, 0.5f);
                star.anchoredPosition = new Vector2(Random.Range(-850f, 850f), Random.Range(-220f, 450f));
                float size = Random.Range(50f, 110f);
                star.sizeDelta = new Vector2(size, size);
                var image = star.gameObject.AddComponent<Image>();
                image.sprite = PixelUI.GetStarSprite(true);
                image.raycastTarget = false;
                image.preserveAspect = true;
                StartCoroutine(Sparkle(star, image));
                yield return new WaitForSecondsRealtime(Random.Range(0.12f, 0.3f));
            }
        }

        private static IEnumerator Sparkle(RectTransform star, Image image)
        {
            const float duration = 1.2f;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / duration)
            {
                star.localScale = Vector3.one * Mathf.Sin(t * Mathf.PI);
                star.localRotation = Quaternion.Euler(0f, 0f, t * 90f);
                image.color = new Color(1f, 1f, 1f, 1f - t * t);
                yield return null;
            }

            Destroy(star.gameObject);
        }

        // ---------- Piezas de UI ----------

        private static RectTransform NewRect(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private RectTransform AddText(Font font, string text, int size, Color color, Vector2 position, Vector2 box)
        {
            var rect = NewRect("Texto", area);
            rect.anchoredPosition = position;
            rect.sizeDelta = box;
            var label = rect.gameObject.AddComponent<Text>();
            label.font = font;
            label.text = text;
            label.fontSize = size;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = color;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.raycastTarget = false;
            var outline = rect.gameObject.AddComponent<Outline>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(4f, -4f);
            return rect;
        }

        private void AddSprite(string name, Sprite sprite, Vector2 position, float size, float angle)
        {
            var rect = NewRect(name, area);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(size, size);
            rect.localRotation = Quaternion.Euler(0f, 0f, angle);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }

        private void AddButton(Font font, string text, Vector2 position, UnityEngine.Events.UnityAction onClick)
        {
            var rect = NewRect("Boton", area);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(400f, 100f);
            var image = rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);
            PixelUI.StyleButton(button);

            var label = NewRect("Texto", rect);
            Stretch(label);
            var labelText = label.gameObject.AddComponent<Text>();
            labelText.font = font;
            labelText.text = text;
            labelText.fontSize = 40;
            labelText.fontStyle = FontStyle.Bold;
            labelText.alignment = TextAnchor.MiddleCenter;
            labelText.color = Color.white;
            labelText.raycastTarget = false;
        }

        // ---------- Pixel art dibujado con código ----------
        // Cada letra es un color; '.' es transparente. Se agrega un contorno automático.

        private static readonly string[] CapShape =
        {
            "..........GG..........",
            "........GGBBGG........",
            "......GGBBBBBBGG......",
            "....GGBBBBYYBBBBGG....",
            "..GGBBBBBBYYBBBBBBGG..",
            "GGBBBBBBBBBYYBBBBBBBGG",
            "..BBBBBBBBBBYYYBBBBB..",
            "....BBBBBBBBBBBYYYB...",
            "....DBBBBBBBBBBBDYY...",
            "....DBBBBBBBBBBBDYY...",
            "....DBBBBBBBBBBBDYYY..",
            ".....DBBBBBBBBBD.YYY..",
            "......DDDDDDDDD..YYY..",
            ".................YYY..",
        };

        private static readonly string[] DiplomaShape =
        {
            "DDCCCCCCCCRRCCCCCCCCDD",
            "DLLLLLLLLYYYYLLLLLLLLD",
            "DCCCCCCCYOOOOYCCCCCCCD",
            "DLLLLLLLYOOOOYLLLLLLLD",
            "DCCCCCCCCYYYYCCCCCCCCD",
            "DLLLLLLLLRRRRLLLLLLLLD",
            "DDCCCCCCRR..RRCCCCCCDD",
            ".......RR....RR.......",
            "......RR......RR......",
        };

        private static Sprite capSprite;
        private static Sprite diplomaSprite;

        private static Sprite GetCapSprite()
        {
            if (capSprite == null)
            {
                capSprite = DrawShape(CapShape, new Color(0.85f, 0.8f, 0.6f));
            }

            return capSprite;
        }

        private static Sprite GetDiplomaSprite()
        {
            if (diplomaSprite == null)
            {
                diplomaSprite = DrawShape(DiplomaShape, Color.black);
            }

            return diplomaSprite;
        }

        private static Color ColorFor(char c)
        {
            switch (c)
            {
                case 'B': return new Color(0.13f, 0.13f, 0.16f);   // Negro del birrete.
                case 'G': return new Color(0.35f, 0.35f, 0.4f);    // Brillo del birrete.
                case 'D': return new Color(0.07f, 0.07f, 0.09f);   // Sombra.
                case 'Y': return new Color(1f, 0.8f, 0.15f);       // Dorado (borla y sello).
                case 'O': return new Color(0.95f, 0.55f, 0.1f);    // Centro del sello.
                case 'R': return new Color(0.8f, 0.15f, 0.12f);    // Listón rojo.
                case 'C': return new Color(0.96f, 0.88f, 0.66f);   // Papel.
                case 'L': return new Color(1f, 0.96f, 0.82f);      // Papel claro.
                default: return Color.clear;
            }
        }

        private static Sprite DrawShape(string[] shape, Color outline)
        {
            int rows = shape.Length;
            int cols = shape[0].Length;
            int width = cols + 2;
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
                    char c = CharAt(shape, x, y);
                    Color color = ColorFor(c);
                    if (c == '.' && (CharAt(shape, x - 1, y) != '.' || CharAt(shape, x + 1, y) != '.' ||
                                     CharAt(shape, x, y - 1) != '.' || CharAt(shape, x, y + 1) != '.'))
                    {
                        color = outline;
                    }

                    texture.SetPixel(x, y, color);
                }
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        // (x, y) en la textura (y = 0 abajo, 1 píxel de margen); fuera del dibujo devuelve '.'.
        private static char CharAt(string[] shape, int x, int y)
        {
            int col = x - 1;
            int row = shape.Length - y;
            if (row < 0 || row >= shape.Length || col < 0 || col >= shape[row].Length)
            {
                return '.';
            }

            return shape[row][col];
        }
    }
}
