using FightingRivals.Characters;
using FightingRivals.Data;
using FightingRivals.UI;
using UnityEngine;

namespace FightingRivals.Core
{
    // Controla la pelea al mejor de 3 rondas: cuenta regresiva, detecta K.O. o fin
    // del tiempo, suma rondas ganadas y muestra el resultado final.
    // Va en el objeto GameSystems de FightScene.
    //
    // Cada ronda pasa por estas fases:
    //   Intro    -> se muestra "RONDA N" y luego "¡PELEA!"; nadie se puede mover.
    //   Fighting -> corre el tiempo y se pelea.
    //   Ending   -> se muestra "K.O." o "¡TIEMPO!" unos segundos. Si nadie ha
    //               ganado las rondas necesarias, empieza la siguiente ronda.
    //   Finished -> se muestra la pantalla de resultado de la pelea.
    // Una ronda empatada no le suma a nadie.
    public class RoundManager : MonoBehaviour
    {
        private enum RoundPhase
        {
            Intro,
            Fighting,
            Ending,
            Finished
        }

        private enum RoundResult
        {
            PlayerWins,
            CpuWins,
            Draw
        }

        public RoundSettings settings;
        public FighterController player;
        public FighterController cpu;
        public CombatHUD hud;
        public ResultPanelController resultPanel;

        public bool IsFighting => phase == RoundPhase.Fighting;
        public bool IsRoundOver => phase == RoundPhase.Ending || phase == RoundPhase.Finished;
        public float TimeLeft { get; private set; }
        public int CurrentRound { get; private set; } = 1;
        public int PlayerRoundWins { get; private set; }
        public int CpuRoundWins { get; private set; }

        private RoundPhase phase = RoundPhase.Intro;
        private RoundResult result;
        private float phaseTimer;
        private bool knockoutPending;
        private Vector3 playerStartPosition;
        private Vector3 cpuStartPosition;

        // Antes de que empiece todo, se pone a cada luchador el personaje elegido en la selección.
        private void Awake()
        {
            ApplyChosenCharacter(player, MatchSetup.PlayerCharacter);
            ApplyChosenCharacter(cpu, MatchSetup.CpuCharacter);
        }

        private static void ApplyChosenCharacter(FighterController fighter, CharacterData character)
        {
            if (fighter == null || character == null)
            {
                return;
            }

            fighter.SetCharacter(character);

            var visual = fighter.GetComponentInChildren<FighterVisual>(true);
            if (visual != null)
            {
                visual.ApplyCharacter(character);
            }
        }

        private void Start()
        {
            if (settings == null || player == null || cpu == null)
            {
                Debug.LogError("RoundManager: faltan referencias (settings, player o cpu).", this);
                enabled = false;
                return;
            }

            player.Health.Died += OnFighterDied;
            cpu.Health.Died += OnFighterDied;

            playerStartPosition = player.transform.position;
            cpuStartPosition = cpu.transform.position;

            // Modo prueba: cámara lenta (en el juego normal vale 1).
            Time.timeScale = MatchSetup.TimeScale;

            TimeLeft = settings.roundTime;
            UpdateTimerDisplay();
            StartIntro();
        }

        private void OnDestroy()
        {
            if (player != null && player.Health != null)
            {
                player.Health.Died -= OnFighterDied;
            }

            if (cpu != null && cpu.Health != null)
            {
                cpu.Health.Died -= OnFighterDied;
            }
        }

        private void Update()
        {
            // Modo prueba: barra de súper siempre llena para probar los súper.
            if (MatchSetup.TestFullSuper && player != null && !player.SuperReady)
            {
                player.AddSuperMeter(player.SuperMeterMax);
            }

            switch (phase)
            {
                case RoundPhase.Intro:
                    phaseTimer -= Time.deltaTime;
                    // La primera mitad dice "RONDA N", la segunda "¡PELEA!" (antes, "¡JEFE FINAL!" con el jefe).
                    if (phaseTimer <= settings.introDuration * 2f && phaseTimer > settings.introDuration * 1.9f)
                    {
                        ShowMessage(IsFinalRound() ? "RONDA FINAL" : "RONDA " + CurrentRound);
                    }

                    if (phaseTimer <= settings.introDuration * 0.5f)
                    {
                        ShowMessage("¡PELEA!");
                    }

                    if (phaseTimer <= 0f)
                    {
                        StartFighting();
                    }
                    break;

                case RoundPhase.Fighting:
                    TimeLeft = Mathf.Max(0f, TimeLeft - Time.deltaTime);
                    UpdateTimerDisplay();
                    if (TimeLeft <= 0f)
                    {
                        EndRound(true);
                    }
                    break;

                case RoundPhase.Ending:
                    phaseTimer -= Time.deltaTime;
                    if (phaseTimer <= 0f)
                    {
                        if (IsMatchOver())
                        {
                            ShowResult();
                        }
                        else
                        {
                            StartNextRound();
                        }
                    }
                    break;
            }
        }

        // Se revisa en LateUpdate para detectar un doble K.O. ocurrido en el mismo frame.
        private void LateUpdate()
        {
            if (knockoutPending && phase == RoundPhase.Fighting)
            {
                EndRound(false);
            }
        }

        private void OnFighterDied()
        {
            knockoutPending = true;
        }

        private void StartIntro()
        {
            phase = RoundPhase.Intro;
            // El intro dura el doble para que se lean "RONDA N" y "¡PELEA!".
            phaseTimer = settings.introDuration * 2f;
            SetFightersControl(false);
            // Contra el jefe, la primera ronda empieza con "¡JEFE FINAL!".
            if (CurrentRound == 1 && cpu.Character != null && cpu.Character.isBoss)
            {
                phaseTimer = settings.introDuration * 3f;
                ShowMessage("¡JEFE FINAL!");
                return;
            }

            ShowMessage(IsFinalRound() ? "RONDA FINAL" : "RONDA " + CurrentRound);
        }

        private void StartNextRound()
        {
            CurrentRound++;
            knockoutPending = false;
            player.ResetForNewRound(playerStartPosition);
            cpu.ResetForNewRound(cpuStartPosition);
            TimeLeft = settings.roundTime;
            UpdateTimerDisplay();
            StartIntro();
        }

        // Es la última ronda posible, o ambos están a una ronda de ganar.
        private bool IsFinalRound()
        {
            var lastWin = settings.roundsToWin - 1;
            return CurrentRound >= settings.maxRounds ||
                   (lastWin > 0 && PlayerRoundWins == lastWin && CpuRoundWins == lastWin);
        }

        private bool IsMatchOver()
        {
            return PlayerRoundWins >= settings.roundsToWin ||
                   CpuRoundWins >= settings.roundsToWin ||
                   CurrentRound >= settings.maxRounds;
        }

        private void StartFighting()
        {
            phase = RoundPhase.Fighting;
            HideMessage();
            SetFightersControl(true);
        }

        private void EndRound(bool timeUp)
        {
            phase = RoundPhase.Ending;
            phaseTimer = settings.resultDelay;
            SetFightersControl(false);

            knockoutPending = false;
            result = GetResult();

            if (result == RoundResult.PlayerWins)
            {
                PlayerRoundWins++;
            }
            else if (result == RoundResult.CpuWins)
            {
                CpuRoundWins++;
            }

            if (timeUp)
            {
                ShowMessage("¡TIEMPO!");
            }
            else
            {
                ShowMessage(result == RoundResult.Draw ? "DOBLE K.O." : "K.O.");
            }
        }

        // Gana quien tenga más vida. Con la misma vida es empate.
        private RoundResult GetResult()
        {
            var playerHealth = player.Health.CurrentHealth;
            var cpuHealth = cpu.Health.CurrentHealth;

            if (playerHealth > cpuHealth)
            {
                return RoundResult.PlayerWins;
            }

            if (cpuHealth > playerHealth)
            {
                return RoundResult.CpuWins;
            }

            return RoundResult.Draw;
        }

        private void ShowResult()
        {
            phase = RoundPhase.Finished;
            HideMessage();

            if (resultPanel == null)
            {
                return;
            }

            // El resultado de la pelea depende de las rondas ganadas, no de la última ronda.
            var matchResult = RoundResult.Draw;
            if (PlayerRoundWins > CpuRoundWins)
            {
                matchResult = RoundResult.PlayerWins;
            }
            else if (CpuRoundWins > PlayerRoundWins)
            {
                matchResult = RoundResult.CpuWins;
            }

            SaveMapProgress(matchResult == RoundResult.PlayerWins);

            switch (matchResult)
            {
                case RoundResult.PlayerWins:
                    resultPanel.ShowVictory();
                    break;
                case RoundResult.CpuWins:
                    resultPanel.ShowDefeat();
                    break;
                default:
                    resultPanel.ShowDraw();
                    break;
            }
        }

        // Si la pelea vino del mapa, calcula y guarda las estrellas:
        // 1 por ganar, 2 si no perdió ninguna ronda, 3 si además terminó con más de la mitad de vida.
        private void SaveMapProgress(bool playerWon)
        {
            MatchSetup.LastStars = 0;
            if (!playerWon || !MatchSetup.IsFromMap || MatchSetup.PlayerCharacter == null)
            {
                return;
            }

            int stars = 1;
            if (CpuRoundWins == 0)
            {
                stars = 2;
                if (player.Health.CurrentHealth * 2 > player.Health.MaxHealth)
                {
                    stars = 3;
                }
            }

            MatchSetup.LastStars = stars;
            CampaignProgress.SaveStars(PlayerAccounts.Current, MatchSetup.PlayerCharacter.displayName, MatchSetup.MapNodeIndex, stars);
        }

        private void SetFightersControl(bool enabled)
        {
            player.SetControlEnabled(enabled);
            cpu.SetControlEnabled(enabled);
        }

        private void UpdateTimerDisplay()
        {
            if (hud != null)
            {
                hud.SetTimer(TimeLeft);
            }
        }

        private void ShowMessage(string message)
        {
            if (hud != null)
            {
                hud.ShowMessage(message);
            }
        }

        private void HideMessage()
        {
            if (hud != null)
            {
                hud.HideMessage();
            }
        }
    }
}
