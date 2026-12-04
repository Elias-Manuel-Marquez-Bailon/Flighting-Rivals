using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FightingRivals.UI
{
    // Fondo animado del menú principal tipo póster (los 6 personajes, la silueta del jefe y el título).
    // Se arma por código al abrir el menú, así no hay que modificar la escena MainMenu:
    //   - Usa las imágenes de Assets/_Project/Resources/Menu/.
    //   - Esconde el título de texto viejo y mueve los botones a la izquierda.
    //   - Anima: rayos que destellan, ojos del jefe que brillan, fuego y electricidad que titilan,
    //     título que late con un brillo, y partículas (brasas, lluvia y hojas volando).
    // Lo agrega MainMenuController. Si faltan las imágenes, el menú se queda como estaba.
    public class MainMenuPoster : MonoBehaviour
    {
        private const string Folder = "Menu/";
        private const float GroupHeight = 720f;
        private const float TitleWidth = 700f;
        private static readonly Vector2 TitlePosition = new Vector2(50f, -150f);

        private enum ParticleKind
        {
            Ember,
            Rain,
            Ripple,
            Paper
        }

        private class Particle
        {
            public RectTransform rect;
            public Image image;
            public ParticleKind kind;
            public Vector2 velocity;
            public float life;
            public float age;
            public float spin;
        }

        private readonly List<Particle> particles = new List<Particle>();
        private RectTransform canvasRect;
        // Un rayo (rojo o verde) que destella por su cuenta.
        private class Bolt
        {
            public Image image;
            public float level;     // 1 = destello completo, baja a 0.
            public float next;      // Segundos para el siguiente destello.
            public bool second;     // Trae un segundo destello rápido.
        }

        private readonly List<Bolt> bolts = new List<Bolt>();
        private Image eyes;
        private Image fireBreath;      // Llamarada de Pedro.
        private Image fireFist;        // Puño de fuego de Alex.
        private Image notes;           // Notas de Leo.
        private Image electricity;     // Electricidad de Elias.
        private Sprite rippleSprite;
        private Image flash;
        private RectTransform group;
        private RectTransform title;
        private RectTransform shine;
        private float titleHeight;
        private float time;
        private float lightning;   // El destello más fuerte de este momento (para el flash y los ojos).

        private void Start()
        {
            var canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                return;
            }

            canvasRect = (RectTransform)canvas.transform;
            var background = FindChild<Image>("Background");
            var backgroundSprite = LoadSprite("MenuFondo");
            if (background == null || backgroundSprite == null)
            {
                Debug.LogWarning("MainMenuPoster: faltan las imágenes en Resources/Menu; se deja el menú normal.");
                enabled = false;
                return;
            }

            // El título de texto y la barra de color del menú viejo ya no hacen falta.
            HideChild("Title");
            HideChild("Subtitle");
            HideChild("AccentBar");

            background.sprite = backgroundSprite;
            background.color = Color.white;

            // Capas en orden, justo encima del fondo y debajo de los botones.
            var index = background.transform.GetSiblingIndex() + 1;
            AddBolt("RayosRojos", LoadSprite("MenuRayosRojos"), index++, 1.2f);
            AddBolt("RayosVerdes", LoadSprite("MenuRayosVerdes"), index++, 2.6f);
            eyes = CreateFullScreen("OjosJefe", LoadSprite("MenuOjos"), index++);
            var particleLayer = CreateRect("Particulas", canvasRect, index++);
            Stretch(particleLayer);
            CreateLeftShade(index++);
            CreateGroup(index++);
            CreateTitle(index++);
            flash = CreateFullScreen("Destello", null, index++);
            flash.color = new Color(1f, 1f, 1f, 0f);

            MoveButtonsLeft();
            CreateParticles(particleLayer);
        }

        private void Update()
        {
            time += Time.unscaledDeltaTime;
            var dt = Time.unscaledDeltaTime;

            UpdateLightning(dt);

            if (eyes != null)
            {
                // Los ojos del jefe brillan despacio, y más fuerte con cada rayo.
                eyes.color = new Color(1f, 1f, 1f, Mathf.Clamp01(0.35f + 0.35f * Mathf.Sin(time * 2.5f) + lightning));
            }

            UpdateGroupEffects();

            if (group != null)
            {
                // Respiración muy suave del grupo (crece apenas desde los pies).
                group.localScale = new Vector3(1f, 1f + 0.004f * Mathf.Sin(time * 2f), 1f);
            }

            UpdateTitle();
            UpdateParticles(dt);
        }

        // ---------- Rayos ----------

        private void AddBolt(string objectName, Sprite sprite, int index, float firstDelay)
        {
            if (sprite == null)
            {
                return;
            }

            var bolt = new Bolt { image = CreateFullScreen(objectName, sprite, index), next = firstDelay };
            bolt.image.color = new Color(1f, 1f, 1f, 0f);
            bolts.Add(bolt);
        }

        // Cada rayo aparece de golpe, a veces con un segundo destello, y se apaga.
        private void UpdateLightning(float dt)
        {
            lightning = 0f;
            foreach (var bolt in bolts)
            {
                bolt.next -= dt;
                if (bolt.next <= 0f)
                {
                    bolt.level = 1f;
                    bolt.second = Random.value < 0.5f;
                    bolt.next = Random.Range(2f, 5f);
                }

                if (bolt.second && bolt.level < 0.45f)
                {
                    bolt.level = 0.95f;
                    bolt.second = false;
                }

                bolt.level = Mathf.Max(0f, bolt.level - dt * 2.5f);
                // Entre destellos queda un rastro muy tenue que tiembla.
                var idle = 0.08f * Mathf.PerlinNoise(time * 4f, bolt.next);
                bolt.image.color = new Color(1f, 1f, 1f, Mathf.Clamp01(idle + bolt.level));
                lightning = Mathf.Max(lightning, bolt.level);
            }

            if (flash != null)
            {
                flash.color = new Color(0.85f, 0.9f, 1f, lightning * lightning * 0.15f);
            }
        }

        // ---------- Título ----------

        private void CreateTitle(int index)
        {
            var sprite = LoadSprite("MenuTitulo");
            if (sprite == null)
            {
                return;
            }

            titleHeight = TitleWidth * sprite.rect.height / sprite.rect.width;
            title = CreateRect("TituloAnimado", canvasRect, index);
            title.anchorMin = title.anchorMax = new Vector2(0f, 1f);
            title.pivot = new Vector2(0.5f, 0.5f);
            title.sizeDelta = new Vector2(TitleWidth, titleHeight);
            title.anchoredPosition = TitlePosition + new Vector2(TitleWidth * 0.5f, -titleHeight * 0.5f);
            var image = title.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;

            // El brillo solo se ve dentro de las letras.
            title.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            shine = CreateRect("Brillo", title, 0);
            shine.sizeDelta = new Vector2(70f, titleHeight * 1.8f);
            shine.localRotation = Quaternion.Euler(0f, 0f, -20f);
            var shineImage = shine.gameObject.AddComponent<Image>();
            shineImage.color = new Color(1f, 1f, 0.9f, 0.55f);
            shineImage.raycastTarget = false;
        }

        private void UpdateTitle()
        {
            if (title == null)
            {
                return;
            }

            var pulse = 1f + 0.015f * Mathf.Sin(time * 2.4f);
            title.localScale = new Vector3(pulse, pulse, 1f);

            // El brillo cruza las letras cada 3.5 s.
            var t = Mathf.Repeat(time, 3.5f) / 1.2f;
            shine.gameObject.SetActive(t <= 1f);
            shine.anchoredPosition = new Vector2(Mathf.Lerp(-TitleWidth * 0.6f, TitleWidth * 0.6f, t), 0f);
        }

        // ---------- Grupo de personajes ----------

        private void CreateGroup(int index)
        {
            var sprite = LoadSprite("MenuGrupo");
            if (sprite == null)
            {
                return;
            }

            group = CreateRect("Personajes", canvasRect, index);
            group.anchorMin = group.anchorMax = new Vector2(1f, 0f);
            group.pivot = new Vector2(1f, 0f);
            group.sizeDelta = new Vector2(GroupHeight * sprite.rect.width / sprite.rect.height, GroupHeight);
            group.anchoredPosition = new Vector2(-20f, 20f);
            var image = group.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;

            // Efectos de cada personaje en capas propias. El pivote es el punto desde donde se mueven
            // (0..1 dentro de la imagen del grupo, medido desde abajo a la izquierda).
            fireBreath = CreateGroupEffect("LlamaradaPedro", "MenuFxLlama", new Vector2(0.12f, 0.66f));
            fireFist = CreateGroupEffect("PunoFuegoAlex", "MenuFxPuno", new Vector2(0.214f, 0.537f));
            notes = CreateGroupEffect("NotasLeo", "MenuFxNotas", new Vector2(0.634f, 0.576f));
            electricity = CreateGroupEffect("ElectricidadElias", "MenuFxElectricidad", new Vector2(0.75f, 0.25f));
        }

        private Image CreateGroupEffect(string objectName, string spriteName, Vector2 pivot)
        {
            var sprite = LoadSprite(spriteName);
            if (sprite == null)
            {
                return null;
            }

            var rect = CreateRect(objectName, group, group.childCount);
            Stretch(rect);
            rect.pivot = pivot;
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        private void UpdateGroupEffects()
        {
            if (fireBreath != null)
            {
                // La llamarada se estira y encoge desde la boca de Pedro.
                var stretch = 1f + 0.12f * Mathf.Sin(time * 9f) + 0.08f * (Mathf.PerlinNoise(time * 7f, 1f) - 0.5f);
                fireBreath.rectTransform.localScale = new Vector3(stretch, 1f + 0.07f * Mathf.Sin(time * 13f), 1f);
            }

            if (fireFist != null)
            {
                // El fuego del puño palpita y se aviva.
                var pulse = 1f + 0.06f * (Mathf.PerlinNoise(time * 8f, 2f) - 0.3f);
                fireFist.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
                fireFist.color = new Color(1f, 1f, 1f, 0.6f + 0.4f * Mathf.PerlinNoise(time * 10f, 5f));
            }

            if (notes != null)
            {
                // Las notas flotan arriba y abajo y se mecen.
                notes.rectTransform.anchoredPosition = new Vector2(3f * Mathf.Sin(time * 1.3f), 8f * Mathf.Sin(time * 2.2f));
                notes.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 3f * Mathf.Sin(time * 1.7f));
            }

            if (electricity != null)
            {
                // La electricidad parpadea a saltos, como chispazos.
                var on = Mathf.PerlinNoise(time * 14f, 9f) > 0.4f;
                electricity.color = new Color(1f, 1f, 1f, on ? 1f : 0.15f);
                electricity.rectTransform.anchoredPosition = on ? new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) : Vector2.zero;
            }
        }

        // Sombra a la izquierda para que se lean el título y los botones sobre la tormenta.
        private void CreateLeftShade(int index)
        {
            var texture = new Texture2D(64, 1) { wrapMode = TextureWrapMode.Clamp };
            for (var x = 0; x < 64; x++)
            {
                texture.SetPixel(x, 0, new Color(0f, 0f, 0f, 0.6f * (1f - x / 63f)));
            }

            texture.Apply();
            var shade = CreateRect("SombraIzquierda", canvasRect, index);
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = new Vector2(0.42f, 1f);
            shade.offsetMin = shade.offsetMax = Vector2.zero;
            var image = shade.gameObject.AddComponent<Image>();
            image.sprite = Sprite.Create(texture, new Rect(0, 0, 64, 1), new Vector2(0.5f, 0.5f));
            image.raycastTarget = false;
        }

        private void MoveButtonsLeft()
        {
            var container = FindChild<RectTransform>("MenuContainer");
            if (container == null)
            {
                return;
            }

            container.anchorMin = container.anchorMax = new Vector2(0f, 1f);
            container.pivot = new Vector2(0f, 1f);
            var top = TitlePosition.y - (titleHeight > 0f ? titleHeight : 200f) - 30f;
            container.anchoredPosition = new Vector2(40f, top);
            var image = container.GetComponent<Image>();
            if (image != null)
            {
                image.color = new Color(0f, 0f, 0f, 0f);
            }

            foreach (var button in container.GetComponentsInChildren<Button>(true))
            {
                StyleButton(button);
            }
        }

        // Botones a juego con el título: pixel art rojo oscuro con marco dorado; naranja al pasar el mouse.
        private static void StyleButton(Button button)
        {
            PixelUI.StyleButton(button);
        }

        // ---------- Partículas ----------

        private void CreateParticles(RectTransform layer)
        {
            for (var i = 0; i < 40; i++)
            {
                AddParticle(layer, ParticleKind.Ember, true);
            }

            for (var i = 0; i < 160; i++)
            {
                AddParticle(layer, ParticleKind.Rain, true);
            }

            rippleSprite = CreateRippleSprite();
            for (var i = 0; i < 30; i++)
            {
                AddParticle(layer, ParticleKind.Ripple, true);
            }

            for (var i = 0; i < 8; i++)
            {
                AddParticle(layer, ParticleKind.Paper, true);
            }
        }

        private void AddParticle(RectTransform layer, ParticleKind kind, bool anyAge)
        {
            var rect = CreateRect(kind.ToString(), layer, layer.childCount);
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            var image = rect.gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            var particle = new Particle { rect = rect, image = image, kind = kind };
            Respawn(particle);
            if (anyAge)
            {
                particle.age = Random.Range(0f, particle.life);
                rect.anchoredPosition += particle.velocity * particle.age;
            }

            particles.Add(particle);
        }

        private void Respawn(Particle p)
        {
            var size = canvasRect.rect.size;
            p.age = 0f;
            p.rect.localRotation = Quaternion.identity;
            switch (p.kind)
            {
                case ParticleKind.Ember:
                    // Brasas naranjas que suben y titilan.
                    var s = Random.Range(4f, 8f);
                    p.rect.sizeDelta = new Vector2(s, s);
                    p.rect.anchoredPosition = new Vector2(Random.Range(0f, size.x), Random.Range(-20f, size.y * 0.3f));
                    p.velocity = new Vector2(Random.Range(-20f, 30f), Random.Range(40f, 110f));
                    p.life = Random.Range(3f, 7f);
                    p.image.color = Color.Lerp(new Color(1f, 0.45f, 0.1f), new Color(1f, 0.85f, 0.3f), Random.value);
                    break;

                case ParticleKind.Rain:
                    // Gotas largas y brillantes, cayendo inclinadas por el viento.
                    p.rect.sizeDelta = new Vector2(Random.Range(2f, 3f), Random.Range(30f, 55f));
                    p.rect.localRotation = Quaternion.Euler(0f, 0f, 12f);
                    p.rect.anchoredPosition = new Vector2(Random.Range(0f, size.x * 1.15f), size.y + Random.Range(0f, 200f));
                    p.velocity = new Vector2(-280f, -1400f) * Random.Range(0.85f, 1.2f);
                    p.life = (size.y + 250f) / 1400f;
                    p.image.color = new Color(0.75f, 0.85f, 1f, Random.Range(0.25f, 0.5f));
                    break;

                case ParticleKind.Ripple:
                    // Ondas en el piso mojado donde caen las gotas.
                    p.image.sprite = rippleSprite;
                    var w = Random.Range(30f, 60f);
                    p.rect.sizeDelta = new Vector2(w, w * 0.3f);
                    p.rect.anchoredPosition = new Vector2(Random.Range(0f, size.x), Random.Range(20f, size.y * 0.33f));
                    p.velocity = Vector2.zero;
                    p.life = Random.Range(0.5f, 0.9f);
                    p.image.color = new Color(0.8f, 0.9f, 1f, 0.6f);
                    break;

                default:
                    // Hojas de examen que vuelan con el viento.
                    p.rect.sizeDelta = new Vector2(16f, 20f);
                    p.rect.anchoredPosition = new Vector2(-40f, Random.Range(size.y * 0.1f, size.y * 0.8f));
                    p.velocity = new Vector2(Random.Range(160f, 260f), Random.Range(-40f, 30f));
                    p.life = (size.x + 80f) / p.velocity.x;
                    p.spin = Random.Range(-220f, 220f);
                    p.image.color = new Color(0.95f, 0.95f, 0.92f, 0.9f);
                    break;
            }
        }

        private void UpdateParticles(float dt)
        {
            foreach (var p in particles)
            {
                p.age += dt;
                if (p.age >= p.life)
                {
                    Respawn(p);
                    continue;
                }

                var velocity = p.velocity;
                if (p.kind == ParticleKind.Paper)
                {
                    // Suben y bajan con el viento mientras giran.
                    velocity.y += Mathf.Sin((time + p.life) * 2f) * 60f;
                    p.rect.localRotation = Quaternion.Euler(0f, 0f, p.spin * p.age);
                }
                else if (p.kind == ParticleKind.Ripple)
                {
                    // Crece y se desvanece.
                    var k = p.age / p.life;
                    var grow = Mathf.Lerp(0.3f, 1.6f, k);
                    p.rect.localScale = new Vector3(grow, grow, 1f);
                    p.image.color = new Color(0.8f, 0.9f, 1f, 0.6f * (1f - k));
                }
                else if (p.kind == ParticleKind.Ember)
                {
                    var color = p.image.color;
                    color.a = (1f - p.age / p.life) * (0.6f + 0.4f * Mathf.Sin(time * 12f + p.life * 10f));
                    p.image.color = color;
                }

                p.rect.anchoredPosition += velocity * dt;
            }
        }

        // ---------- Ayudas ----------

        // Anillo ovalado (contorno) para las ondas del agua.
        private static Sprite CreateRippleSprite()
        {
            const int width = 48;
            const int height = 16;
            var texture = new Texture2D(width, height) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var dx = (x + 0.5f - width * 0.5f) / (width * 0.5f);
                    var dy = (y + 0.5f - height * 0.5f) / (height * 0.5f);
                    var distance = Mathf.Sqrt(dx * dx + dy * dy);
                    var ring = distance > 0.75f && distance < 1f;
                    texture.SetPixel(x, y, ring ? Color.white : Color.clear);
                }
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f));
        }

        // Carga una imagen de Resources/Menu como sprite con pixeles nítidos (sin difuminar).
        private static Sprite LoadSprite(string name)
        {
            var texture = Resources.Load<Texture2D>(Folder + name);
            if (texture == null)
            {
                return null;
            }

            texture.filterMode = FilterMode.Point;
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
        }

        private T FindChild<T>(string childName) where T : Component
        {
            var child = canvasRect.Find(childName);
            return child != null ? child.GetComponent<T>() : null;
        }

        private void HideChild(string childName)
        {
            var child = canvasRect.Find(childName);
            if (child != null)
            {
                child.gameObject.SetActive(false);
            }
        }

        private static RectTransform CreateRect(string objectName, Transform parent, int index)
        {
            var rect = new GameObject(objectName, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.SetSiblingIndex(index);
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private Image CreateFullScreen(string objectName, Sprite sprite, int index)
        {
            var rect = CreateRect(objectName, canvasRect, index);
            Stretch(rect);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            if (sprite == null && objectName != "Destello")
            {
                image.enabled = false;
            }

            return image;
        }
    }
}
