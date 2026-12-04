using System.Collections.Generic;
using FightingRivals.Audio;
using FightingRivals.Core;
using FightingRivals.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FightingRivals.UI
{
    // Mapa del campus (modo historia). Cada punto es una pelea en un escenario.
    // Los puntos se desbloquean en orden; se puede volver a cualquiera ya desbloqueado.
    // PC: flechas + Enter (navegación de botones de Unity). Android: tocar el punto.
    //
    // Rivales: los personajes de la lista menos el que juegas, en orden, con Pedro
    // siempre en el penúltimo punto. El último punto es el jefe (El Sinodal).
    // Mientras no exista El Sinodal, el último punto usa al rival del penúltimo.
    //
    // El personaje viene de la selección (MatchSetup.PlayerCharacter).
    public class CampusMapController : MonoBehaviour
    {
        [System.Serializable]
        public class MapNode
        {
            public string placeName = "Lugar";
            public StageData stage;
            public Button button;
            public Text label;
        }

        public GameManager gameManager;
        public CharacterRoster roster;
        [Tooltip("Jefe final del último punto. Vacío = usa al rival del penúltimo punto.")]
        public CharacterData bossCharacter;
        [Tooltip("Personaje que va en el penúltimo punto.")]
        public string penultimateRivalName = "Pedro";
        public MapNode[] nodes;

        public Text characterText;
        public Text infoText;

        private static readonly Color LockedColor = new Color(0.35f, 0.35f, 0.38f, 1f);
        private static readonly Color OpenColor = new Color(0.86f, 0.22f, 0.26f, 1f);
        private static readonly Color DoneColor = new Color(0.98f, 0.78f, 0.18f, 1f);

        private int characterIndex;
        private readonly List<CharacterData> rivals = new List<CharacterData>();
        private GameObject lastSelected;

        private CharacterData Player => roster.characters[characterIndex];

        private void Start()
        {
            AudioManager.EnsureExists();

            if (roster == null || roster.characters == null || roster.characters.Length == 0)
            {
                Debug.LogError("CampusMapController: falta la lista de personajes.", this);
                enabled = false;
                return;
            }

            // Si ya se eligió personaje antes (por ejemplo, al volver de una pelea), se conserva.
            characterIndex = System.Array.IndexOf(roster.characters, MatchSetup.PlayerCharacter);
            if (characterIndex < 0)
            {
                characterIndex = 0;
            }

            ShowAccountInTitle();
            ApplyPixelStyle();
            Refresh();
        }

        // Barras y botones estilo pixel art (por código, sin tocar MapScene.unity).
        private void ApplyPixelStyle()
        {
            var canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                return;
            }

            foreach (var barName in new[] { "TopBar", "BottomBar" })
            {
                var bar = canvas.transform.Find(barName);
                if (bar != null)
                {
                    PixelUI.StylePanel(bar.GetComponent<Image>(), PixelUI.WinePanel);
                    foreach (var button in bar.GetComponentsInChildren<Button>(true))
                    {
                        PixelUI.StyleButton(button);
                    }

                    foreach (var text in bar.GetComponentsInChildren<Text>(true))
                    {
                        PixelUI.AddShadow(text.gameObject);
                    }
                }
            }

            var title = canvas.transform.Find("TopBar/Title");
            if (title != null)
            {
                title.GetComponent<Text>().color = PixelUI.Gold;
            }

            // Los puntos del mapa: forma pixel y marco; el color (bloqueado/abierto/ganado) lo pone Refresh.
            foreach (var node in nodes)
            {
                PixelUI.StyleShapeOnly(node.button);
            }
        }

        // "MAPA DEL CAMPUS - Nombre de la cuenta" (el título está junto al nombre del personaje en la barra de arriba).
        private void ShowAccountInTitle()
        {
            if (!PlayerAccounts.HasCurrent || characterText == null)
            {
                return;
            }

            var title = characterText.transform.parent.Find("Title");
            var titleText = title != null ? title.GetComponent<Text>() : null;
            if (titleText != null)
            {
                titleText.text = "MAPA DEL CAMPUS - " + PlayerAccounts.Current.ToUpper();
                titleText.horizontalOverflow = HorizontalWrapMode.Overflow;
            }
        }

        private void Update()
        {
            // Al moverse con flechas (o pasar el mouse) se muestra la info del punto.
            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (selected != lastSelected)
            {
                lastSelected = selected;
                ShowInfo(FindNode(selected));
            }
        }

        public void PreviousCharacter()
        {
            characterIndex = (characterIndex - 1 + roster.characters.Length) % roster.characters.Length;
            Refresh();
        }

        public void NextCharacter()
        {
            characterIndex = (characterIndex + 1) % roster.characters.Length;
            Refresh();
        }

        public void PlayNode(int index)
        {
            if (index < 0 || index >= nodes.Length || !CampaignProgress.IsUnlocked(PlayerAccounts.Current, Player.displayName, index))
            {
                return;
            }

            MatchSetup.PlayerCharacter = Player;
            if (PlayerAccounts.HasCurrent)
            {
                PlayerAccounts.SetLastCharacter(PlayerAccounts.Current, Player.displayName);
            }

            MatchSetup.CpuCharacter = GetRival(index);
            MatchSetup.Stage = nodes[index].stage;
            MatchSetup.MapNodeIndex = index;
            MatchSetup.LastStars = 0;
            GetGameManager().LoadFightScene();
        }

        // Regresa a la selección de personaje.
        public void ChangeCharacter()
        {
            GetGameManager().LoadSelectScene();
        }

        public void ResetProgress()
        {
            CampaignProgress.ResetCharacter(PlayerAccounts.Current, Player.displayName, nodes.Length);
            Refresh();
        }

        public void BackToMenu()
        {
            MatchSetup.Clear();
            GetGameManager().LoadMainMenu();
        }

        private void Refresh()
        {
            BuildRivalList();

            if (characterText != null)
            {
                characterText.text = Player.displayName;
            }

            GameObject firstToSelect = null;
            for (int i = 0; i < nodes.Length; i++)
            {
                var node = nodes[i];
                bool unlocked = CampaignProgress.IsUnlocked(PlayerAccounts.Current, Player.displayName, i);
                int stars = CampaignProgress.GetStars(PlayerAccounts.Current, Player.displayName, i);

                if (node.button != null)
                {
                    node.button.interactable = unlocked;
                    node.button.targetGraphic.color = !unlocked ? LockedColor : stars > 0 ? DoneColor : OpenColor;

                    // Se selecciona el último punto desbloqueado (la siguiente pelea).
                    if (unlocked)
                    {
                        firstToSelect = node.button.gameObject;
                    }
                }

                if (node.label != null)
                {
                    node.label.text = stars > 0 ? (i + 1) + "\n" + ResultPanelController.StarText(stars) : (i + 1).ToString();
                }
            }

            if (EventSystem.current != null && firstToSelect != null)
            {
                EventSystem.current.SetSelectedGameObject(firstToSelect);
            }

            lastSelected = null;
        }

        // Rivales en orden de la lista, sin el personaje del jugador; el penúltimo es Pedro.
        private void BuildRivalList()
        {
            rivals.Clear();
            CharacterData penultimate = null;

            foreach (var character in roster.characters)
            {
                if (character == null || character == Player)
                {
                    continue;
                }

                if (character.displayName == penultimateRivalName)
                {
                    penultimate = character;
                }
                else
                {
                    rivals.Add(character);
                }
            }

            if (penultimate != null)
            {
                rivals.Add(penultimate);
            }
        }

        private CharacterData GetRival(int index)
        {
            bool isBoss = index == nodes.Length - 1;
            if (isBoss && bossCharacter != null)
            {
                return bossCharacter;
            }

            if (rivals.Count == 0)
            {
                return null;
            }

            return rivals[Mathf.Min(index, rivals.Count - 1)];
        }

        private int FindNode(GameObject selected)
        {
            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i].button != null && nodes[i].button.gameObject == selected)
                {
                    return i;
                }
            }

            return -1;
        }

        private void ShowInfo(int index)
        {
            if (infoText == null)
            {
                return;
            }

            if (index < 0)
            {
                infoText.text = "Elige un punto del campus";
                return;
            }

            var rival = GetRival(index);
            string rivalName = rival != null ? rival.displayName : "?";
            if (index == nodes.Length - 1)
            {
                rivalName = bossCharacter != null ? bossCharacter.displayName : "El Sinodal (provisional: " + rivalName + ")";
            }

            int stars = CampaignProgress.GetStars(PlayerAccounts.Current, Player.displayName, index);
            infoText.text = (index + 1) + ". " + nodes[index].placeName +
                            "   |   Rival: " + rivalName +
                            "   |   Estrellas: " + ResultPanelController.StarText(stars);
        }

        private GameManager GetGameManager()
        {
            if (gameManager == null)
            {
                gameManager = FindAnyObjectByType<GameManager>();
            }

            return gameManager;
        }
    }
}
