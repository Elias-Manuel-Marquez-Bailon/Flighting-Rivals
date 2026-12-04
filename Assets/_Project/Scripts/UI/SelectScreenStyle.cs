using UnityEngine;
using UnityEngine.UI;

namespace FightingRivals.UI
{
    // Estilo de la pantalla de selección: fondo del pasillo de noche (Resources/Select/SelectFondo)
    // y paneles/botones pixel art (PixelUI), a juego con el menú principal.
    // Se aplica por código al iniciar (lo agrega CharacterSelectController), así no se modifica SelectScene.unity.
    // Si falta la imagen, la pantalla se queda con su estilo de antes.
    public class SelectScreenStyle : MonoBehaviour
    {
        public static void Apply(Transform canvas)
        {
            var texture = Resources.Load<Texture2D>("Select/SelectFondo");
            if (texture == null)
            {
                Debug.LogWarning("SelectScreenStyle: falta Resources/Select/SelectFondo; se deja el estilo anterior.");
                return;
            }

            var background = Find<Image>(canvas, "Background");
            if (background != null)
            {
                background.sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
                background.color = Color.white;
                background.preserveAspect = false;
            }

            var title = Find<Text>(canvas, "Title");
            if (title != null)
            {
                title.color = PixelUI.Gold;
                PixelUI.AddShadow(title.gameObject);
            }

            StylePanel(Find<Image>(canvas, "PortraitPanel"));
            StylePanel(Find<Image>(canvas, "AbilitiesPanel"));
            PixelUI.StyleButton(Find<Button>(canvas, "StartButton"));
            PixelUI.StyleButton(Find<Button>(canvas, "BackButton"));
            PixelUI.StyleButton(Find<Button>(canvas, "RandomCard"));

            // Cartas de personaje: forma pixel y marco; el color lo pone CharacterSelectController.
            var cards = canvas.Find("Cards");
            if (cards != null)
            {
                foreach (var button in cards.GetComponentsInChildren<Button>(true))
                {
                    if (button.name != "RandomCard")
                    {
                        PixelUI.StyleShapeOnly(button);
                    }
                }
            }
        }

        private static void StylePanel(Image panel)
        {
            if (panel == null)
            {
                return;
            }

            PixelUI.StylePanel(panel, PixelUI.WinePanel);
            foreach (var text in panel.GetComponentsInChildren<Text>(true))
            {
                PixelUI.AddShadow(text.gameObject);
            }
        }

        private static T Find<T>(Transform canvas, string childName) where T : Component
        {
            var child = canvas.Find(childName);
            return child != null ? child.GetComponent<T>() : null;
        }
    }
}
