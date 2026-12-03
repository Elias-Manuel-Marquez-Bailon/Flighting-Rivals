using UnityEngine;

namespace FightingRivals.Combat
{
    // Hace temblar la cámara un momento (por ejemplo, con el azote final del súper de Panchito).
    // Se agrega sola a la cámara principal la primera vez que se usa y regresa la cámara a su lugar al terminar.
    public class CameraShake : MonoBehaviour
    {
        private Vector3 basePosition;
        private float timeLeft;
        private float duration;
        private float strength;

        public static void Shake(float seconds, float magnitude)
        {
            var camera = Camera.main;
            if (camera == null)
            {
                return;
            }

            var shake = camera.GetComponent<CameraShake>();
            if (shake == null)
            {
                shake = camera.gameObject.AddComponent<CameraShake>();
            }

            if (shake.timeLeft <= 0f)
            {
                shake.basePosition = camera.transform.position;
            }

            shake.duration = seconds;
            shake.timeLeft = seconds;
            shake.strength = magnitude;
        }

        private void LateUpdate()
        {
            if (timeLeft <= 0f)
            {
                return;
            }

            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f)
            {
                transform.position = basePosition;
                return;
            }

            // Cada vez tiembla menos hasta detenerse.
            var power = strength * (timeLeft / duration);
            var offset = (Vector3)(Random.insideUnitCircle * power);
            transform.position = basePosition + offset;
        }
    }
}
