using System.Collections;
using FightingRivals.Core;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FightingRivals.Audio
{
    // Reproduce la música de la escena y los efectos de sonido.
    // Hay uno en cada escena (en el objeto GameSystems).
    //
    // PARA EL EQUIPO DE AUDIO:
    //   - Arrastra la música de la escena al campo "Music".
    //   - "Ui Click Clip" suena al pulsar botones del menú.
    //   - Los sonidos de golpes, saltos, etc. se asignan en FighterAudio (en cada luchador)
    //     y en los archivos de ataque (Data/Combat).
    //   - Si un campo está vacío simplemente no suena nada; no da error.
    public class AudioManager : MonoBehaviour
    {
        public const string MusicVolumeKey = "MusicVolume";
        public const string SfxVolumeKey = "SfxVolume";
        private const float DefaultMusicVolume = 0.6f;
        private const float DefaultSfxVolume = 0.8f;

        public static AudioManager Instance { get; private set; }

        [Header("Música")]
        public AudioClip music;

        [Header("Interfaz")]
        public AudioClip uiClickClip;

        private AudioSource musicSource;
        private AudioSource sfxSource;

        public static float MusicVolume => PlayerPrefs.GetFloat(MusicVolumeKey, DefaultMusicVolume);
        public static float SfxVolume => PlayerPrefs.GetFloat(SfxVolumeKey, DefaultSfxVolume);

        // Para escenas que no traen AudioManager (selección y mapa): crea uno al vuelo.
        public static void EnsureExists()
        {
            if (Instance == null)
            {
                new GameObject("AudioManager").AddComponent<AudioManager>();
            }
        }

        private void Awake()
        {
            Instance = this;

            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;

            ApplyVolumes();
        }

        private void Start()
        {
            // Si la escena no trae música asignada, se busca la música local (solo demo en clase).
            AudioClip clip = music != null ? music : LoadLocalMusic(GetLocalMusicName());
            PlayMusic(clip, true);
        }

        // ---------- Música local (canciones con copyright, NO están en git) ----------
        // Van en Assets/_Project/Audio/Musica_Local/Resources/MusicaLocal/ (carpeta ignorada por git).
        // Si alguien del equipo no tiene esa carpeta, simplemente no suena música.
        private const string LocalMusicFolder = "MusicaLocal/";
        private const int FightSongCount = 5;

        private static AudioClip LoadLocalMusic(string songName)
        {
            return string.IsNullOrEmpty(songName) ? null : Resources.Load<AudioClip>(LocalMusicFolder + songName);
        }

        private static string GetLocalMusicName()
        {
            switch (SceneManager.GetActiveScene().name)
            {
                case GameManager.MainMenuSceneName:
                    return "Menu";
                case GameManager.SelectSceneName:
                case GameManager.MapSceneName:
                    return "Seleccion";
                case GameManager.FightSceneName:
                    return GetFightSongName();
                default:
                    return null;
            }
        }

        // Jefe → su canción. Mapa → una canción por punto del mapa. Pelea suelta → al azar.
        private static string GetFightSongName()
        {
            if (IsBossFight())
            {
                return "Jefe";
            }

            int index = MatchSetup.IsFromMap ? MatchSetup.MapNodeIndex % FightSongCount : Random.Range(0, FightSongCount);
            return "Pelea" + (index + 1);
        }

        private static bool IsBossFight()
        {
            return MatchSetup.CpuCharacter != null && MatchSetup.CpuCharacter.isBoss;
        }

        // Al perder: suena "Derrota" una vez y luego "Continuar" en bucle mientras eliges qué hacer.
        // Si perdiste contra el jefe final suena "FinDelJuego".
        public void PlayDefeatMusic()
        {
            StopAllCoroutines();

            if (IsBossFight())
            {
                PlayMusic(LoadLocalMusic("FinDelJuego"), false);
                return;
            }

            StartCoroutine(DefeatThenContinue());
        }

        private IEnumerator DefeatThenContinue()
        {
            AudioClip defeat = LoadLocalMusic("Derrota");
            PlayMusic(defeat, false);

            if (defeat != null)
            {
                // Tiempo real: el juego puede estar en cámara lenta o pausado al terminar.
                yield return new WaitForSecondsRealtime(defeat.length);
            }

            PlayMusic(LoadLocalMusic("Continuar"), true);
        }

        private void PlayMusic(AudioClip clip, bool loop)
        {
            musicSource.Stop();
            musicSource.clip = clip;
            musicSource.loop = loop;

            if (clip != null)
            {
                musicSource.Play();
            }
        }

        // Cualquier botón de la UI (de la escena o creado por código) suena al pulsarlo:
        // clic del ratón, toque en pantalla o Enter sobre el botón seleccionado.
        private readonly List<RaycastResult> uiHits = new List<RaycastResult>();

        private void Update()
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                return;
            }

            GameObject pressed = null;

            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                pressed = FindUIUnder(eventSystem, Mouse.current.position.ReadValue());
            }
            else if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                pressed = FindUIUnder(eventSystem, Touchscreen.current.primaryTouch.position.ReadValue());
            }
            else if (Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame))
            {
                pressed = eventSystem.currentSelectedGameObject;
            }

            Button button = pressed != null ? pressed.GetComponentInParent<Button>() : null;
            if (button != null && button.IsInteractable())
            {
                PlayUIClick();
            }
        }

        private GameObject FindUIUnder(EventSystem eventSystem, Vector2 screenPosition)
        {
            var pointer = new PointerEventData(eventSystem) { position = screenPosition };
            uiHits.Clear();
            eventSystem.RaycastAll(pointer, uiHits);
            return uiHits.Count > 0 ? uiHits[0].gameObject : null;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void PlaySfx(AudioClip clip)
        {
            if (clip != null)
            {
                sfxSource.PlayOneShot(clip);
            }
        }

        public void PlayUIClick()
        {
            // "Seleccionar-boton" es local (no está en git); si no lo tienes, suena el clic común.
            AudioClip click = SfxLibrary.Get(SfxLibrary.UIClick);
            PlaySfx(uiClickClip != null ? uiClickClip : click != null ? click : SfxLibrary.Get(SfxLibrary.UIClickFallback));
        }

        public void PlayCardHover()
        {
            PlaySfx(SfxLibrary.Get(SfxLibrary.CardHover));
        }

        public void SetMusicVolume(float volume)
        {
            PlayerPrefs.SetFloat(MusicVolumeKey, Mathf.Clamp01(volume));
            PlayerPrefs.Save();
            ApplyVolumes();
        }

        public void SetSfxVolume(float volume)
        {
            PlayerPrefs.SetFloat(SfxVolumeKey, Mathf.Clamp01(volume));
            PlayerPrefs.Save();
            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            musicSource.volume = MusicVolume;
            sfxSource.volume = SfxVolume;
        }
    }
}
