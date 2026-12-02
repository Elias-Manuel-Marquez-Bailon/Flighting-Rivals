using FightingRivals.Core;
using UnityEngine;
using UnityEngine.UI;

namespace FightingRivals.UI
{
    // Pantalla de resultado (Ganaste / Perdiste / Empate) con Reintentar y Menú principal.
    // RoundManager decide el resultado y llama a ShowVictory, ShowDefeat o ShowDraw.
    public class ResultPanelController : MonoBehaviour
    {
        public GameManager gameManager;
        public GameObject resultPanel;
        public Text resultText;

        private bool resultShown;

        private void Awake()
        {
            if (resultPanel != null)
            {
                resultPanel.SetActive(false);
            }
        }

        public void ShowVictory()
        {
            // Desde el mapa se muestran también las estrellas ganadas (1 a 3).
            if (MatchSetup.IsFromMap && MatchSetup.LastStars > 0)
            {
                ShowResult("GANASTE  " + StarText(MatchSetup.LastStars));
                return;
            }

            ShowResult("GANASTE");
        }

        public void ShowDefeat()
        {
            ShowResult("PERDISTE");
        }

        public void ShowDraw()
        {
            ShowResult("EMPATE");
        }

        public void Retry()
        {
            GetGameManager().RestartFight();
        }

        public void ReturnToMenu()
        {
            GetGameManager().LoadMainMenu();
        }

        public void ReturnToMap()
        {
            GetGameManager().LoadMapScene();
        }

        // Estrellas como texto: "**-" = 2 de 3.
        public static string StarText(int stars)
        {
            return new string('*', stars) + new string('-', 3 - stars);
        }

        private void ShowResult(string message)
        {
            // El resultado solo se muestra una vez por pelea.
            if (resultShown)
            {
                return;
            }

            resultShown = true;

            if (resultText != null)
            {
                resultText.text = message;
            }

            if (resultPanel != null)
            {
                resultPanel.SetActive(true);
                AddMapButton();
            }
        }

        // Si la pelea vino del mapa, se agrega un botón "VOLVER AL MAPA" debajo de los otros dos.
        // Se crea copiando el botón "MenuButton" para no tener que editar la escena.
        private void AddMapButton()
        {
            var menuButton = resultPanel.transform.Find("MenuButton");
            if (!MatchSetup.IsFromMap || menuButton == null || resultPanel.transform.Find("MapButton") != null)
            {
                return;
            }

            var copy = Instantiate(menuButton.gameObject, resultPanel.transform);
            copy.name = "MapButton";

            var rect = copy.GetComponent<RectTransform>();
            rect.anchoredPosition = new Vector2(0f, rect.anchoredPosition.y - 110f);

            var button = copy.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(ReturnToMap);

            var label = copy.GetComponentInChildren<Text>(true);
            if (label != null)
            {
                label.text = "VOLVER AL MAPA";
            }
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
