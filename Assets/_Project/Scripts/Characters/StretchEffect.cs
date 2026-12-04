using System.Collections.Generic;
using FightingRivals.Data;
using UnityEngine;

namespace FightingRivals.Characters
{
    // Dibuja una extremidad que se estira (por ejemplo, el Tentáculo de Oscar).
    // No es un prefab: FighterAttack la crea por código si el ataque tiene "stretchSegment".
    //   - Repite el tramo en fila desde el inicio de la hitbox y pone la punta al final.
    //   - SetAmount(0 a 1) dice cuánto está estirada (FighterAttack la va cambiando).
    // Solo es visual: el golpe lo sigue dando la hitbox normal.
    public class StretchEffect : MonoBehaviour
    {
        private readonly List<SpriteRenderer> segments = new List<SpriteRenderer>();
        private SpriteRenderer tip;
        private float startX;
        private float fullLength;
        private float segmentLength;
        private float tipLength;

        public static StretchEffect Create(AttackData attack, FighterController owner)
        {
            var gameObject = new GameObject("Extremidad " + attack.attackName);
            gameObject.transform.SetParent(owner.transform, false);
            gameObject.transform.localPosition = new Vector3(0f, attack.hitboxOffset.y, 0f);

            // Mismo tamaño de pixel que el personaje, y volteado si mira a la izquierda.
            var visual = owner.GetComponentInChildren<FighterVisual>();
            var pixelScale = visual != null ? Mathf.Abs(visual.transform.lossyScale.y) : 1f;
            gameObject.transform.localScale = new Vector3(pixelScale * owner.FacingDirection, pixelScale, 1f);

            var effect = gameObject.AddComponent<StretchEffect>();
            effect.Build(attack, owner, visual, pixelScale);
            return effect;
        }

        private void Build(AttackData attack, FighterController owner, FighterVisual visual, float pixelScale)
        {
            var sortingOrder = 1;
            var sortingLayer = 0;
            var visualRenderer = visual != null ? visual.GetComponent<SpriteRenderer>() : null;
            if (visualRenderer != null)
            {
                sortingOrder = visualRenderer.sortingOrder + 1;
                sortingLayer = visualRenderer.sortingLayerID;
            }

            // Medidas en unidades "locales" (antes de la escala del pixel).
            startX = (attack.hitboxOffset.x - attack.hitboxSize.x * 0.5f) / pixelScale;
            fullLength = attack.hitboxSize.x / pixelScale;
            segmentLength = Mathf.Max(0.01f, attack.stretchSegment.bounds.size.x);
            tipLength = attack.stretchTip != null ? attack.stretchTip.bounds.size.x : 0f;

            var count = Mathf.CeilToInt(fullLength / segmentLength) + 1;
            for (var i = 0; i < count; i++)
            {
                segments.Add(CreatePiece("Tramo", attack.stretchSegment, sortingLayer, sortingOrder));
            }

            if (attack.stretchTip != null)
            {
                tip = CreatePiece("Punta", attack.stretchTip, sortingLayer, sortingOrder + 1);
            }

            SetAmount(0f);
        }

        private SpriteRenderer CreatePiece(string pieceName, Sprite sprite, int sortingLayer, int sortingOrder)
        {
            var piece = new GameObject(pieceName).AddComponent<SpriteRenderer>();
            piece.transform.SetParent(transform, false);
            piece.sprite = sprite;
            piece.sortingLayerID = sortingLayer;
            piece.sortingOrder = sortingOrder;
            return piece;
        }

        public void SetAmount(float amount)
        {
            var length = fullLength * Mathf.Clamp01(amount);
            var endX = startX + length;

            // Los tramos llegan hasta donde empieza la punta.
            var bodyEnd = endX - tipLength * 0.5f;
            for (var i = 0; i < segments.Count; i++)
            {
                var center = startX + segmentLength * (i + 0.5f);
                var visible = length > 0.01f && center - segmentLength * 0.5f < bodyEnd;
                segments[i].enabled = visible;
                segments[i].transform.localPosition = new Vector3(Mathf.Min(center, bodyEnd - segmentLength * 0.5f), 0f, 0f);
            }

            if (tip != null)
            {
                tip.enabled = length > 0.01f;
                tip.transform.localPosition = new Vector3(endX - tipLength * 0.5f, 0f, 0f);
            }
        }
    }
}
