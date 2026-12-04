using FightingRivals.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FightingRivals.UI
{
    // Panel "ELIGE TU CUENTA" que aparece al dar JUGAR en el menú principal.
    // Arriba: escribir un nombre y CREAR CUENTA. Abajo: las cuentas ya creadas con su
    // puntaje (estrellas) y nivel. Al elegir una cuenta se pasa a la selección de personaje.
    //
    // Se arma por código (lo crea MainMenuController), así no hay que modificar MainMenu.unity.
    public class AccountPanel : MonoBehaviour
    {
        private const float BoxWidth = 920f;
        private const float RowHeight = 78f;

        private static readonly Color BoxColor = new Color(0.16f, 0.04f, 0.06f, 0.96f);
        private static readonly Color Gold = new Color(1f, 0.78f, 0.2f, 1f);
        private static readonly Color Cream = new Color(1f, 0.93f, 0.7f, 1f);
        private static readonly Color ErrorColor = new Color(1f, 0.45f, 0.4f, 1f);

        private GameManager gameManager;
        private Font font;
        private RectTransform box;
        private RectTransform list;
        private InputField nameField;
        private Text messageText;

        public static AccountPanel Create(Canvas canvas, GameManager gameManager)
        {
            var root = new GameObject("AccountPanel", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(canvas.transform, false);
            var panel = root.AddComponent<AccountPanel>();
            panel.gameManager = gameManager;
            panel.Build();
            return panel;
        }

        public void Open()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            messageText.text = "";
            nameField.text = "";
            RefreshList();
        }

        public void Close()
        {
            gameObject.SetActive(false);
            var play = GameObject.Find("PlayButton");
            if (EventSystem.current != null && play != null)
            {
                EventSystem.current.SetSelectedGameObject(play);
            }
        }

        // ---------- Acciones ----------

        private void CreateAccount()
        {
            var name = PlayerAccounts.CleanName(nameField.text);
            var error = PlayerAccounts.Create(name);
            if (error != null)
            {
                messageText.color = ErrorColor;
                messageText.text = error;
                return;
            }

            // Una cuenta nueva entra directo a escoger su primer personaje.
            ChooseAccount(name);
        }

        private void ChooseAccount(string name)
        {
            PlayerAccounts.Current = name;
            MatchSetup.Clear();   // Para no arrastrar el personaje de otra cuenta.
            gameManager.LoadSelectScene();
        }

        // ---------- Armado de la interfaz ----------

        private void Build()
        {
            var existingText = FindAnyObjectByType<Text>();
            font = existingText != null ? existingText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Fondo oscuro de toda la pantalla (también bloquea los clics al menú de atrás).
            var rect = (RectTransform)transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);

            box = CreateRect("Caja", transform, new Vector2(0f, 0f), new Vector2(BoxWidth, 980f));
            PixelUI.StylePanel(box.gameObject.AddComponent<Image>(), BoxColor);

            CreateText("Titulo", box, "ELIGE TU CUENTA", 54, Gold, new Vector2(0f, 420f), new Vector2(BoxWidth, 80f));

            // Crear cuenta (siempre lo primero).
            nameField = CreateInputField(box, new Vector2(-150f, 320f), new Vector2(560f, 72f));
            CreateButton(box, "CREAR CUENTA", 30, new Vector2(300f, 320f), new Vector2(260f, 72f), CreateAccount);
            messageText = CreateText("Mensaje", box, "", 26, ErrorColor, new Vector2(0f, 262f), new Vector2(BoxWidth, 40f));

            CreateText("Subtitulo", box, "CUENTAS GUARDADAS", 30, Cream, new Vector2(0f, 212f), new Vector2(BoxWidth, 44f));
            list = CreateRect("Lista", box, new Vector2(0f, -40f), new Vector2(BoxWidth - 80f, 440f));

            CreateButton(box, "VOLVER", 30, new Vector2(0f, -420f), new Vector2(300f, 72f), Close);
        }

        private void RefreshList()
        {
            for (int i = list.childCount - 1; i >= 0; i--)
            {
                Destroy(list.GetChild(i).gameObject);
            }

            var accounts = PlayerAccounts.GetAll();
            GameObject first = null;

            if (accounts.Count == 0)
            {
                CreateText("SinCuentas", list, "Aún no hay cuentas.\nEscribe tu nombre y presiona CREAR CUENTA.", 28, Cream, Vector2.zero, new Vector2(BoxWidth - 80f, 120f));
            }

            float top = 220f - RowHeight * 0.5f;
            for (int i = 0; i < accounts.Count; i++)
            {
                var account = accounts[i];
                var label = account.ToUpper() +
                            "      Estrellas: " + PlayerAccounts.GetTotalStars(account) +
                            "   ·   Nivel " + PlayerAccounts.GetLevel(account) + "/" + CampaignProgress.NodeCount;
                var button = CreateButton(list, label, 28, new Vector2(0f, top - i * (RowHeight + 8f)), new Vector2(BoxWidth - 80f, RowHeight), () => ChooseAccount(account));
                if (first == null)
                {
                    first = button.gameObject;
                }
            }

            // Con cuentas se empieza en la primera; sin cuentas, en el cuadro del nombre.
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(first != null ? first : nameField.gameObject);
            }
        }

        private static RectTransform CreateRect(string objectName, Transform parent, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(objectName, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private Text CreateText(string objectName, Transform parent, string content, int fontSize, Color color, Vector2 position, Vector2 size)
        {
            var text = CreateRect(objectName, parent, position, size).gameObject.AddComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            return text;
        }

        // Mismo estilo que los botones del menú: rojo oscuro con borde dorado, naranja al pasar.
        private Button CreateButton(Transform parent, string label, int fontSize, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            var rect = CreateRect("Boton_" + label, parent, position, size);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rect.gameObject.AddComponent<Image>();
            button.onClick.AddListener(onClick);
            CreateText("Texto", rect, label, fontSize, Cream, Vector2.zero, size);
            PixelUI.StyleButton(button);
            return button;
        }

        private InputField CreateInputField(Transform parent, Vector2 position, Vector2 size)
        {
            var rect = CreateRect("Nombre", parent, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            PixelUI.StylePanel(image, new Color(0.98f, 0.94f, 0.85f, 1f));

            var textSize = size - new Vector2(30f, 10f);
            var placeholder = CreateText("Placeholder", rect, "Tu nombre...", 30, new Color(0.3f, 0.3f, 0.3f, 0.7f), Vector2.zero, textSize);
            placeholder.fontStyle = FontStyle.Italic;
            placeholder.alignment = TextAnchor.MiddleLeft;
            var text = CreateText("Texto", rect, "", 30, new Color(0.1f, 0.05f, 0.05f, 1f), Vector2.zero, textSize);
            text.alignment = TextAnchor.MiddleLeft;
            text.supportRichText = false;

            var field = rect.gameObject.AddComponent<InputField>();
            field.targetGraphic = image;
            field.textComponent = text;
            field.placeholder = placeholder;
            field.characterLimit = PlayerAccounts.MaxNameLength;
            field.lineType = InputField.LineType.SingleLine;
            return field;
        }
    }
}
