using FightingRivals.Characters;
using FightingRivals.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace FightingRivals.UI
{
    // Barra de vida de UN luchador. Hay una para el jugador y otra para la CPU.
    // Escucha los cambios de vida del luchador y ajusta el ancho del relleno.
    // También crea por código la barra de súper debajo de la de vida (así no hay que tocar la escena).
    public class HealthBarUI : MonoBehaviour
    {
        public FighterController fighter;
        [Tooltip("Rectángulo de relleno (hijo de la barra).")]
        public RectTransform fill;
        public Text nameText;
        [Tooltip("Actívalo en la barra derecha para que se vacíe hacia la derecha.")]
        public bool fillFromRight;

        private static readonly Color SuperColor = new Color(0.2f, 0.6f, 1f, 1f);
        private static readonly Color SuperReadyColor = new Color(1f, 0.85f, 0.1f, 1f);

        private Health health;
        private RectTransform secondFill;   // Segunda barra del jefe (fase 2), detrás de la primera.
        private static readonly Color SecondBarColor = new Color(0.85f, 0.15f, 0.2f, 1f);
        private RectTransform superFill;
        private Image superFillImage;
        private Text superText;

        private static readonly Color SpecialChargingColor = new Color(0.45f, 0.45f, 0.5f, 1f);
        private static readonly Color SpecialReadyColor = new Color(0.25f, 0.85f, 0.35f, 1f);
        private RectTransform specialFill;
        private Image specialFillImage;
        private Text specialText;
        private float specialCooldown;

        private void Start()
        {
            if (fighter == null)
            {
                Debug.LogError("HealthBarUI: falta asignar el luchador.", this);
                return;
            }

            health = fighter.Health;
            CreateSecondBar();
            health.HealthChanged += Refresh;
            Refresh(health.CurrentHealth, health.MaxHealth);

            CreateSuperBar();
            CreateSpecialBar();
            fighter.SuperMeterChanged += RefreshSuper;
            RefreshSuper(fighter.SuperMeter, fighter.SuperMeterMax);

            if (nameText != null && fighter.stats != null)
            {
                nameText.text = fighter.stats.displayName;
            }
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.HealthChanged -= Refresh;
            }

            if (fighter != null)
            {
                fighter.SuperMeterChanged -= RefreshSuper;
            }
        }

        private void Update()
        {
            RefreshSpecial();

            // Cuando la barra está llena, el texto parpadea para avisar que ya se puede usar.
            if (superText != null && fighter != null && fighter.SuperReady)
            {
                superText.enabled = Mathf.Repeat(Time.unscaledTime, 0.6f) < 0.4f;
            }
        }

        private void CreateSuperBar()
        {
            CreateSmallBar("SuperBar", 0, SuperColor, out superFill, out superFillImage, out superText);
            superText.text = "  SÚPER  ";
        }

        // Barra de carga del especial: solo si el especial del personaje tiene tiempo de espera (p. ej. la moto de Pedro).
        private void CreateSpecialBar()
        {
            var special = fighter.Character != null ? fighter.Character.specialAttack : null;
            if (special == null || special.cooldown <= 0f)
            {
                return;
            }

            specialCooldown = special.cooldown;
            CreateSmallBar("SpecialBar", 1, SpecialReadyColor, out specialFill, out specialFillImage, out specialText);
        }

        // Crea una barra delgada debajo de la de vida. row 0 = primera fila (súper), 1 = segunda (especial).
        private void CreateSmallBar(string barName, int row, Color color, out RectTransform fillRect, out Image fillImage, out Text text)
        {
            var bar = new GameObject(barName, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            bar.SetParent(transform, false);
            // Debajo de la barra de vida, con el mismo ancho y 40 % de su alto.
            bar.anchorMin = new Vector2(0f, 0f);
            bar.anchorMax = new Vector2(1f, 0f);
            bar.pivot = new Vector2(0.5f, 1f);
            var height = Mathf.Max(14f, ((RectTransform)transform).rect.height * 0.4f);
            bar.sizeDelta = new Vector2(0f, height);
            bar.anchoredPosition = new Vector2(0f, -8f - row * (height + 6f));
            bar.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);

            fillRect = new GameObject("Fill", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            fillRect.SetParent(bar, false);
            fillImage = fillRect.GetComponent<Image>();
            fillImage.color = color;

            text = new GameObject("Texto", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            var textRect = text.rectTransform;
            textRect.SetParent(bar, false);
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            text.font = nameText != null ? nameText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = Mathf.RoundToInt(height * 0.8f);
            text.fontStyle = FontStyle.Bold;
            text.alignment = fillFromRight ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            text.color = Color.white;
        }

        private void RefreshSpecial()
        {
            if (specialFill == null)
            {
                return;
            }

            var left = fighter.SpecialCooldownLeft;
            SetFill(specialFill, 1f - Mathf.Clamp01(left / specialCooldown));
            specialFillImage.color = left > 0f ? SpecialChargingColor : SpecialReadyColor;
            var charges = fighter.SpecialChargesLeft;
            var chargesText = fighter.Character.specialAttack.charges > 1 ? " x" + charges : "";
            specialText.text = left > 0f
                ? "  ESPECIAL " + Mathf.CeilToInt(left) + " s  "
                : "  ESPECIAL LISTO (E)" + chargesText + "  ";
        }

        private void RefreshSuper(int current, int max)
        {
            if (superFill == null)
            {
                return;
            }

            var amount = max > 0 ? Mathf.Clamp01((float)current / max) : 0f;
            SetFill(superFill, amount);

            var ready = current >= max;
            superFillImage.color = ready ? SuperReadyColor : SuperColor;
            superText.text = ready ? "  SÚPER LISTO (S)  " : "  SÚPER  ";
            superText.enabled = true;
        }

        private void Refresh(int current, int max)
        {
            if (fill == null)
            {
                return;
            }

            // Jefe con barra doble: la de arriba es la fase 1 y debajo queda la roja de la fase 2.
            var phaseTwo = PhaseTwoHealth;
            if (secondFill != null && phaseTwo > 0 && phaseTwo < max)
            {
                SetFill(fill, Mathf.Clamp01((float)(current - phaseTwo) / (max - phaseTwo)));
                SetFill(secondFill, Mathf.Clamp01((float)current / phaseTwo));
                return;
            }

            var amount = max > 0 ? Mathf.Clamp01((float)current / max) : 0f;
            SetFill(fill, amount);
        }

        private int PhaseTwoHealth => fighter != null && fighter.Character != null ? fighter.Character.phaseTwoHealth : 0;

        // Copia del relleno en rojo, puesta detrás: se ve cuando se vacía la primera barra.
        private void CreateSecondBar()
        {
            if (PhaseTwoHealth <= 0 || fill == null)
            {
                return;
            }

            secondFill = Instantiate(fill.gameObject, fill.parent).GetComponent<RectTransform>();
            secondFill.name = "FillFase2";
            secondFill.SetSiblingIndex(fill.GetSiblingIndex());
            var image = secondFill.GetComponent<Image>();
            if (image != null)
            {
                image.color = SecondBarColor;
            }
        }

        // Ajusta el ancho del relleno (desde la izquierda, o desde la derecha en la barra de la CPU).
        private void SetFill(RectTransform target, float amount)
        {
            if (fillFromRight)
            {
                target.anchorMin = new Vector2(1f - amount, 0f);
                target.anchorMax = Vector2.one;
            }
            else
            {
                target.anchorMin = Vector2.zero;
                target.anchorMax = new Vector2(amount, 1f);
            }

            target.offsetMin = Vector2.zero;
            target.offsetMax = Vector2.zero;
        }
    }
}
