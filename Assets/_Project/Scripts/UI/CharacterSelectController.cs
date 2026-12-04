using System.Collections;
using FightingRivals.Audio;
using FightingRivals.Core;
using FightingRivals.Data;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FightingRivals.UI
{
    // Pantalla de selección de personaje (modo historia, 1 jugador).
    // Izquierda: retrato grande y nombre. Centro: habilidades. Derecha: cartas 2x3 y la carta "?".
    // Moverse por las cartas (flechas o mouse) muestra al personaje; Enter/clic lo elige y
    // pasa a COMENZAR. La carta "?" hace una ruleta y elige uno al azar.
    // COMENZAR guarda el personaje en MatchSetup y abre el mapa.
    public class CharacterSelectController : MonoBehaviour
    {
        [System.Serializable]
        public class AbilityRow
        {
            public Image icon;
            public Text nameText;
            public Text typeText;
        }

        public GameManager gameManager;
        public CharacterRoster roster;

        public Button[] characterCards;
        public UIPortrait[] cardPortraits;
        public Button randomCard;
        public Button startButton;

        public UIPortrait bigPortrait;
        public Text nameText;
        public AbilityRow[] abilityRows;

        [Tooltip("Segundos que dura la ruleta de la carta \"?\".")]
        public float rouletteDuration = 1.2f;

        private static readonly Color EmptyIconColor = new Color(0.10f, 0.35f, 0.45f, 1f);
        private static readonly Color ChosenCardColor = new Color(0.95f, 0.45f, 0.1f, 1f);
        private static readonly Color CardColor = new Color(0.3f, 0.06f, 0.08f, 0.9f);

        private int chosenIndex;
        private bool rouletteRunning;
        private GameObject lastSelected;

        private void Start()
        {
            AudioManager.EnsureExists();

            if (roster == null || roster.characters == null || roster.characters.Length == 0)
            {
                Debug.LogError("CharacterSelectController: falta la lista de personajes.", this);
                enabled = false;
                return;
            }

            // Fondo del pasillo y paneles con borde dorado (por código, sin tocar la escena).
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                canvas = FindAnyObjectByType<Canvas>();
            }

            if (canvas != null)
            {
                SelectScreenStyle.Apply(canvas.transform);
            }

            for (int i = 0; i < cardPortraits.Length; i++)
            {
                bool hasCharacter = i < roster.characters.Length && roster.characters[i] != null;
                cardPortraits[i].Show(hasCharacter ? roster.characters[i] : null);
                characterCards[i].interactable = hasCharacter;
                AddHoverSelect(characterCards[i]);
            }

            // Si ya se había elegido antes (al volver del mapa), se empieza en ese.
            // Si no, el último personaje que usó la cuenta.
            chosenIndex = System.Array.IndexOf(roster.characters, MatchSetup.PlayerCharacter);
            if (chosenIndex < 0 && PlayerAccounts.HasCurrent)
            {
                chosenIndex = FindByName(PlayerAccounts.GetLastCharacter(PlayerAccounts.Current));
            }

            chosenIndex = Mathf.Max(0, chosenIndex);
            Choose(chosenIndex);
            Select(characterCards[chosenIndex].gameObject);
        }

        private void Update()
        {
            if (rouletteRunning || EventSystem.current == null)
            {
                return;
            }

            // Al pasar por una carta se muestra ese personaje (sin elegirlo todavía).
            var selected = EventSystem.current.currentSelectedGameObject;
            if (selected != lastSelected)
            {
                lastSelected = selected;
                int index = System.Array.IndexOf(characterCards, selected != null ? selected.GetComponent<Button>() : null);
                ShowCharacter(index >= 0 ? index : chosenIndex);
                if (index >= 0)
                {
                    PlayCardHover();
                }
            }
        }

        // Clic o Enter en una carta: se elige y el cursor pasa a COMENZAR.
        public void PickCharacter(int index)
        {
            if (rouletteRunning)
            {
                return;
            }

            Choose(index);
            Select(startButton.gameObject);
        }

        public void PickRandom()
        {
            if (!rouletteRunning)
            {
                StartCoroutine(Roulette());
            }
        }

        public void StartGame()
        {
            if (rouletteRunning)
            {
                return;
            }

            MatchSetup.PlayerCharacter = roster.characters[chosenIndex];
            if (PlayerAccounts.HasCurrent)
            {
                PlayerAccounts.SetLastCharacter(PlayerAccounts.Current, MatchSetup.PlayerCharacter.displayName);
            }

            GetGameManager().LoadMapScene();
        }

        public void BackToMenu()
        {
            GetGameManager().LoadMainMenu();
        }

        // Recorre las cartas cada vez más lento y se detiene en una al azar.
        private IEnumerator Roulette()
        {
            rouletteRunning = true;
            int count = roster.characters.Length;
            int index = chosenIndex;
            // Siempre cae en alguien distinto al que ya estaba elegido.
            int target = (chosenIndex + Random.Range(1, count)) % count;
            float elapsed = 0f;
            float step = 0.05f;

            while (elapsed < rouletteDuration || index != target)
            {
                index = (index + 1) % count;
                Choose(index);
                PlayCardHover();
                yield return new WaitForSeconds(step);
                elapsed += step;
                step = Mathf.Min(step * 1.12f, 0.2f);
            }

            rouletteRunning = false;
            Select(startButton.gameObject);
        }

        private void Choose(int index)
        {
            chosenIndex = index;
            for (int i = 0; i < characterCards.Length; i++)
            {
                characterCards[i].targetGraphic.color = i == chosenIndex ? ChosenCardColor : CardColor;
            }

            ShowCharacter(index);
        }

        private void ShowCharacter(int index)
        {
            if (index < 0 || index >= roster.characters.Length || roster.characters[index] == null)
            {
                return;
            }

            var character = roster.characters[index];
            bigPortrait.Show(character);
            nameText.text = character.displayName.ToUpper();

            for (int i = 0; i < abilityRows.Length; i++)
            {
                var row = abilityRows[i];
                bool hasAbility = character.abilities != null && i < character.abilities.Length;
                row.icon.gameObject.SetActive(hasAbility);
                row.nameText.gameObject.SetActive(hasAbility);
                row.typeText.gameObject.SetActive(hasAbility);
                if (!hasAbility)
                {
                    continue;
                }

                var ability = character.abilities[i];
                row.icon.sprite = ability.icon;
                row.icon.color = ability.icon != null ? Color.white : EmptyIconColor;
                row.nameText.text = ability.name;
                row.typeText.text = ability.type;
            }
        }

        // Al pasar el ratón por una carta, se selecciona (igual que con las flechas).
        private void AddHoverSelect(Button card)
        {
            var trigger = card.gameObject.AddComponent<EventTrigger>();
            var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            entry.callback.AddListener(_ =>
            {
                if (!rouletteRunning && card.interactable && EventSystem.current != null)
                {
                    EventSystem.current.SetSelectedGameObject(card.gameObject);
                }
            });
            trigger.triggers.Add(entry);
        }

        private static void PlayCardHover()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayCardHover();
            }
        }

        private int FindByName(string characterName)
        {
            for (int i = 0; i < roster.characters.Length; i++)
            {
                if (roster.characters[i] != null && roster.characters[i].displayName == characterName)
                {
                    return i;
                }
            }

            return -1;
        }

        private void Select(GameObject target)
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(target);
            }

            lastSelected = target;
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
