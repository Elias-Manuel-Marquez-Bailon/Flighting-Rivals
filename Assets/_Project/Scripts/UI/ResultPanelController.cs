using System.Collections;
using FightingRivals.Audio;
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
            // Si se le ganó al jefe final, después de las estrellas sale la pantalla de graduación.
            if (!resultShown && MatchSetup.CpuCharacter != null && MatchSetup.CpuCharacter.isBoss)
            {
                StartCoroutine(ShowEndScreenLater(true));
            }

            // Desde el mapa se muestran también las estrellas ganadas (1 a 3).
            if (MatchSetup.IsFromMap && MatchSetup.LastStars > 0 && !resultShown)
            {
                ShowResult("GANASTE");
                StartCoroutine(ShowStars(MatchSetup.LastStars));
                return;
            }

            ShowResult("GANASTE");
        }

        public void ShowDefeat()
        {
            if (AudioManager.Instance != null && !resultShown)
            {
                AudioManager.Instance.PlayDefeatMusic();
            }

            // Si perdiste contra el jefe final: "te regresas a séptimo".
            if (!resultShown && MatchSetup.CpuCharacter != null && MatchSetup.CpuCharacter.isBoss)
            {
                StartCoroutine(ShowEndScreenLater(false));
            }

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

        // Pantalla final contra el jefe: graduación si ganaste, "repetir séptimo" si perdiste.
        private IEnumerator ShowEndScreenLater(bool won)
        {
            yield return new WaitForSecondsRealtime(won ? 2.5f : 1.5f);

            var canvas = resultPanel != null ? resultPanel.GetComponentInParent<Canvas>() : FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                yield break;
            }

            Font font = resultText != null ? resultText.font : null;
            if (won)
            {
                GraduationScreen.Show(canvas.rootCanvas.transform, font, this);
            }
            else
            {
                GraduationScreen.ShowRepeat(canvas.rootCanvas.transform, font, this);
            }
        }

        // Estrellas como texto: "**-" = 2 de 3.
        public static string StarText(int stars)
        {
            return new string('*', stars) + new string('-', 3 - stars);
        }

        // Tres estrellas pixel art arriba de "GANASTE": las ganadas aparecen una por una con rebote.
        private IEnumerator ShowStars(int earned)
        {
            if (resultPanel == null || resultText == null)
            {
                yield break;
            }

            const float starSize = 120f;
            const float spacing = 150f;
            var center = resultText.rectTransform.anchoredPosition + new Vector2(0f, 150f);
            var stars = new RectTransform[3];

            for (int i = 0; i < 3; i++)
            {
                var star = new GameObject("Estrella" + (i + 1), typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
                star.SetParent(resultPanel.transform, false);
                star.anchorMin = star.anchorMax = resultText.rectTransform.anchorMin;
                star.anchoredPosition = center + new Vector2((i - 1) * spacing, 0f);
                star.sizeDelta = new Vector2(starSize, starSize);
                var image = star.GetComponent<Image>();
                image.sprite = PixelUI.GetStarSprite(i < earned);
                image.raycastTarget = false;
                image.preserveAspect = true;
                star.localScale = i < earned ? Vector3.zero : Vector3.one;
                stars[i] = star;
            }

            // Tiempo sin escala: funciona aunque el juego esté en cámara lenta o pausado.
            for (int i = 0; i < earned; i++)
            {
                yield return new WaitForSecondsRealtime(0.35f);
                for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.3f)
                {
                    // Crece un poco más de su tamaño (~1.2) y regresa a 1 (rebote).
                    stars[i].localScale = Vector3.one * (Mathf.Sin(t * Mathf.PI) * 0.6f + t);
                    yield return null;
                }

                stars[i].localScale = Vector3.one;
            }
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
