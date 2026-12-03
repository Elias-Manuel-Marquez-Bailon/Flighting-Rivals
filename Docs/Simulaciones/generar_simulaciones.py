# Genera GIFs de animaciones y simulaciones de especial/súper por personaje.
import os, sys, glob, math
from PIL import Image, ImageDraw, ImageFont, ImageEnhance

ART = sys.argv[1]
OUT = sys.argv[2]
FPS = 20
DT = 1.0 / FPS
W, H, FLOOR = 1000, 340, 310
PPU = 44.0          # pixeles por unidad del juego (personaje ~3.8 u = ~167 px)
CHAR_H = 3.8
SIZE = {'Panchito': 1.15, 'Sinodal': 1.3}

def opaque_box(im):
    return im.getchannel('A').point(lambda a: 255 if a > 20 else 0).getbbox()

class Char:
    def __init__(self, name):
        self.name = name
        idle = self.raw('Idle')
        hmax = max(opaque_box(i)[3] - opaque_box(i)[1] for i in idle)
        self.s = CHAR_H * PPU * SIZE.get(name, 1.0) / hmax
        self.cache = {}

    def raw(self, folder):
        return [Image.open(p).convert('RGBA') for p in sorted(glob.glob(f'{ART}/{self.name}/{folder}/*.png'))]

    def anim(self, folders):
        # Cuadros escalados con el ancla en los pies (fila más baja de la carpeta, centro de los pies).
        key = folders
        if key in self.cache:
            return self.cache[key]
        out = []
        for folder in folders.split('+'):
            frames = self.raw(folder)
            for f in frames:
                # Fila más baja entre los cuadros del mismo tamaño de lienzo.
                bottom = max(opaque_box(g)[3] for g in frames if g.size == f.size)
                row = [x for x in range(f.width) if f.getpixel((x, bottom - 1))[3] > 20] if f.getpixel else []
                b = opaque_box(f)
                fx = (min(row) + max(row)) / 2 if row else (b[0] + b[2]) / 2
                if folder == 'KO':
                    fx = (b[0] + b[2]) / 2
                img = f.resize((max(1, round(f.width * self.s)), max(1, round(f.height * self.s))), Image.NEAREST)
                out.append((img, fx * self.s, bottom * self.s))
        self.cache[key] = out
        return out

def load_fx(path, height_units=None, scale=None):
    frames = [Image.open(p).convert('RGBA') for p in sorted(glob.glob(f'{ART}/{path}/*.png'))]
    res = []
    for f in frames:
        k = (height_units * PPU / f.height) if height_units else scale
        res.append(f.resize((max(1, round(f.width * k)), max(1, round(f.height * k))), Image.NEAREST))
    return res

def tint(img, color, amount):
    r, g, b, a = img.split()
    solid = Image.new('RGBA', img.size, color + (255,))
    mixed = Image.blend(img, solid, amount)
    mixed.putalpha(a)
    return mixed

FONT = None
for f in ['C:/Windows/Fonts/arialbd.ttf', 'C:/Windows/Fonts/arial.ttf']:
    if os.path.exists(f):
        FONT = f
        break

def font(size):
    return ImageFont.truetype(FONT, size) if FONT else ImageFont.load_default()

class Scene:
    """Escena con atacante a la izquierda (mira a la derecha) y rival a la derecha."""
    def __init__(self, attacker, rival_name, rival_dist, title):
        self.a = attacker
        self.r = Char(rival_name)
        self.ax = 230.0
        self.rx = self.ax + rival_dist * PPU
        self.frames = []
        self.title = title
        self.texts = []      # (texto, x, y, color, frames restantes, total)
        self.shake = 0
        self.rival_state = 'idle'
        self.rival_t = 0.0
        self.rival_flash = 0
        self.rival_vx = 0.0
        self.rival_color = None
        self.rival_face = -1
        self.rival_anim = None

    def bg(self):
        c = Image.new('RGBA', (W, H), (26, 30, 46, 255))
        d = ImageDraw.Draw(c)
        d.rectangle([0, FLOOR, W, H], fill=(44, 46, 62, 255))
        d.line([0, FLOOR, W, FLOOR], fill=(95, 98, 125, 255), width=2)
        if getattr(self, 'dark', 0):
            # Como en el juego: se oscurece el fondo, los personajes quedan encima.
            c.alpha_composite(Image.new('RGBA', (W, H), (0, 0, 0, self.dark)))
        d.text((16, 10), self.title, font=font(22), fill=(235, 235, 245, 255))
        return c

    def draw_char(self, c, ch, entry, x, face=1, color=None, amount=0.0, alpha=1.0, y=0):
        img, fx, fy = entry
        if face < 0:
            img = img.transpose(Image.FLIP_LEFT_RIGHT)
            fx = img.width - fx
        if color is not None and amount > 0:
            img = tint(img, color, amount)
        if alpha < 1.0:
            a = img.getchannel('A').point(lambda v: int(v * alpha))
            img = img.copy(); img.putalpha(a)
        c.alpha_composite(img, (int(x - fx), int(FLOOR - fy - y)))

    def fx(self, c, img, x, y_units, flip=False, alpha=1.0):
        # Efecto con pivote al centro; y en unidades sobre el piso.
        if flip:
            img = img.transpose(Image.FLIP_LEFT_RIGHT)
        if alpha < 1.0:
            a = img.getchannel('A').point(lambda v: int(v * alpha))
            img = img.copy(); img.putalpha(a)
        c.alpha_composite(img, (int(x - img.width / 2), int(FLOOR - y_units * PPU - img.height / 2)))

    def text(self, msg, x, y_units, color, frames=18):
        self.texts.append([msg, x, y_units, color, frames, frames])

    def hit_rival(self, knock=2.0, stun=0.4, color=None):
        self.rival_state = 'hit'
        self.rival_t = stun
        self.rival_flash = 2
        self.rival_vx = knock * PPU
        self.rival_color = color

    def rival_frame(self, c, t):
        if self.rival_anim is not None:
            frames, t0 = self.rival_anim
            i = min(len(frames) - 1, int((t - t0) * 12))
            entry = frames[i]
        elif self.rival_state == 'hit':
            hit = self.r.anim('RecibirGolpe')
            entry = hit[min(len(hit) - 1, 1)]
            self.rival_t -= DT
            if self.rival_t <= 0:
                self.rival_state = 'idle'
                self.rival_color = None
        else:
            idle = self.r.anim('Idle')
            entry = idle[int(t * 6) % len(idle)]
        # Se desliza por el empujón y frena.
        self.rx += self.rival_vx * DT * self.rival_face * -1
        self.rival_vx = max(0.0, self.rival_vx - 20 * PPU * DT)
        self.rx = max(60, min(W - 60, self.rx))
        if self.rival_flash > 0:
            self.draw_char(c, self.r, entry, self.rx, self.rival_face, (255, 255, 255), 0.8)
            self.rival_flash -= 1
        elif self.rival_color:
            self.draw_char(c, self.r, entry, self.rx, self.rival_face, self.rival_color, 0.5)
        else:
            self.draw_char(c, self.r, entry, self.rx, self.rival_face)

    def finish(self, c, dark=0):
        if dark:
            c.alpha_composite(Image.new('RGBA', (W, H), (0, 0, 0, dark)))
        d = ImageDraw.Draw(c)
        for t in self.texts:
            msg, x, yu, col, left, total = t
            k = left / total
            y = FLOOR - yu * PPU - (1 - k) * 30
            f = font(34)
            w = d.textlength(msg, font=f)
            d.text((x - w / 2 + 2, y + 2), msg, font=f, fill=(0, 0, 0, int(255 * k)))
            d.text((x - w / 2, y), msg, font=f, fill=col + (int(255 * min(1, k * 1.5)),))
            t[4] -= 1
        self.texts = [t for t in self.texts if t[4] > 0]
        if self.shake > 0:
            off = 6 if self.shake % 2 else -6
            c2 = Image.new('RGBA', (W, H), (26, 30, 46, 255))
            c2.alpha_composite(c, (off, off // 2))
            c = c2
            self.shake -= 1
        self.frames.append(c.convert('RGB'))

    def save(self, path):
        self.frames[0].save(path, save_all=True, append_images=self.frames[1:], duration=int(DT * 1000), loop=0)

def anim_index(n, t, duration):
    return min(n - 1, int(t / duration * n)) if duration > 0 else 0

def idle_pad(sc, seconds, t0=0.0):
    idle = sc.a.anim('Idle')
    t = t0
    for _ in range(int(seconds * FPS)):
        c = sc.bg()
        sc.draw_char(c, sc.a, idle[int(t * 6) % len(idle)], sc.ax)
        sc.rival_frame(c, t)
        sc.finish(c)
        t += DT
    return t

def super_flash(sc):
    sc.text('¡SÚPER!', sc.ax, CHAR_H + 0.9, (255, 217, 26), 20)

def run_attack(sc, folders, duration, events=None, total=None, dark_until=0.0, order=None,
               draw_back=None, draw_front=None, ax_func=None, invisible=None, start_t=0.0):
    """Reproduce una animación del atacante 'duration' s (cuadros repartidos); events(t) dispara cosas."""
    frames = sc.a.anim(folders)
    total = total or duration
    t = 0.0
    while t < total:
        sc.dark = 150 if t < dark_until else 0
        c = sc.bg()
        if draw_back:
            draw_back(c, t)
        if order:
            idx = order[min(len(order) - 1, int(t / duration * len(order)))]
        else:
            idx = anim_index(len(frames), t, duration)
        if ax_func:
            sc.ax = ax_func(t, sc.ax)
        if not (invisible and invisible(t)):
            sc.draw_char(c, sc.a, frames[min(idx, len(frames) - 1)], sc.ax)
        sc.rival_frame(c, start_t + t)
        if draw_front:
            draw_front(c, t)
        if events:
            events(t)
        sc.finish(c)
        t += DT
    sc.dark = 0
    return t

def once(fn):
    done = set()
    def wrapper(key, cond, *args):
        if cond and key not in done:
            done.add(key)
            fn(*args)
    return wrapper

# ---------------- Simulaciones ----------------

def sim_leo(kind):
    a = Char('Leo')
    if kind == 'especial':
        sc = Scene(a, 'Alex', 7.0, 'Leo · Especial: Onda Acústica (60)')
        idle_pad(sc, 0.4)
        wave = load_fx('Leo/Proyectil', 0.9)
        state = {'x': None}
        dur = (14/60 + 0.05 + 20/60) / 1.3
        def front(c, t):
            if t >= 14/60 and state['x'] is not None:
                state['x'] += 12 * PPU * DT
                if state['x'] < sc.rx - 30:
                    self_y = 1.7 + 0.5 + math.sin(t * 18) * 0.08
                    sc.fx(c, wave[int(t * 16) % len(wave)], state['x'], self_y)
                else:
                    state['x'] = None
                    sc.hit_rival(3, 0.3)
            elif t >= 14/60 and state.get('spawned') is None:
                state['spawned'] = True
                state['x'] = sc.ax + 1.2 * PPU
        run_attack(sc, 'OndaAcustica', dur, total=1.2, draw_front=front)
        idle_pad(sc, 0.6)
        return sc
    sc = Scene(a, 'Alex', 2.6, 'Leo · Súper: Concierto Final (5 x 60)')
    idle_pad(sc, 0.4)
    wave = load_fx('Leo/Proyectil', 1.4)
    waves = []
    hits = [0.3 + i * 0.12 for i in range(5)]
    def front(c, t):
        for h in hits:
            if abs(t - h) < DT / 2:
                sx = sc.ax + (1.8 - 1.3) * PPU
                for size, rise, yo in ((1, 0, 0.25 if len(waves) % 2 == 0 else -0.25), (0.7, 1.2, 0), (0.7, -1.0, 0)):
                    waves.append([sx, 1.7 + 0.4 + yo, 0.0, size, rise])
                sc.hit_rival(0.6, 0.45)
        for w in waves:
            w[2] += DT
            k = w[2] / 0.3
            if k <= 1:
                img = wave[int(w[2] * 24) % len(wave)]
                sz = w[3] * (0.6 + 0.6 * k)
                img = img.resize((max(1, int(img.width * sz)), max(1, int(img.height * sz))), Image.NEAREST)
                x = w[0] + 2.6 * PPU * w[3] * k
                sc.fx(c, img, x, w[1] + w[4] * k, alpha=max(0, min(1, 2 * (1 - k))))
    def ev(t):
        if t < DT: super_flash(sc)
    run_attack(sc, 'ConciertoFinal', 1.4, draw_front=front, events=ev, dark_until=1.0)
    idle_pad(sc, 0.6)
    return sc

def sim_alex(kind):
    a = Char('Alex')
    if kind == 'especial':
        sc = Scene(a, 'Leo', 2.4, 'Alex · Especial: Guardia del Dragón (contra 130)')
        idle_pad(sc, 0.4)
        guard = a.anim('GuardiaDelDragon')
        punch = sc.r.anim('Punetazo')
        fire = load_fx('Alex/Efectos/GolpeFuego', 2.2)
        t = 0.0
        # Postura de guardia brillando naranja; el rival lanza un golpe.
        while t < 0.45:
            c = sc.bg()
            pulse = 0.35 + 0.25 * math.sin(t * 30)
            sc.draw_char(c, a, guard[min(1, int(t * 8))], sc.ax, 1, (255, 128, 26), pulse)
            if t > 0.15:
                sc.draw_char(c, sc.r, punch[min(len(punch) - 1, int((t - 0.15) * 14))], sc.rx, -1)
            else:
                sc.rival_frame(c, t)
            sc.finish(c)
            t += DT
        sc.text('¡CONTRA!', sc.ax, CHAR_H + 0.6, (255, 140, 26), 18)
        counter = a.anim('Contraataque')
        fr = []
        t2 = 0.0
        frozen = punch[-1]
        while t2 < 0.9:
            c = sc.bg()
            sc.draw_char(c, a, counter[min(len(counter) - 1, int(t2 / 0.3 * len(counter)))], sc.ax)
            if t2 < 0.35:
                sc.draw_char(c, sc.r, frozen, sc.rx, -1, (140, 217, 255), 0.55)
            else:
                if t2 - DT < 0.35:
                    sc.hit_rival(9, 0.5)
                    fr.append(0.0)
                sc.rival_frame(c, t2)
            for i in range(len(fr)):
                k = int(fr[i] * 20)
                if k < len(fire):
                    sc.fx(c, fire[k], sc.ax + 2.4 * PPU, 2.3)
                fr[i] += DT
            sc.finish(c)
            t2 += DT
        idle_pad(sc, 0.6)
        return sc
    sc = Scene(a, 'Leo', 5.0, 'Alex · Súper: Dragón Carmesí (6 x 50)')
    idle_pad(sc, 0.4)
    order = [0, 2, 4, 5, 6, 5, 6, 5, 6, 5, 6, 5, 6, 5, 6, 7]
    aura = [f.resize((int(f.width * a.s * 1.6), int(f.height * a.s * 1.6)), Image.NEAREST) for f in load_fx('Alex/Efectos/AuraFuego', scale=1)]
    fire = load_fx('Alex/Efectos/GolpeFuego', 2.2)
    st = {'stopped': False, 'hits': 0, 'fx': []}
    def axf(t, x):
        if 0.3 <= t < 0.9 and not st['stopped']:
            x += 4 / 0.6 * PPU * DT
            if sc.rx - x < 2.6 * PPU:
                st['stopped'] = True
        return x
    def back(c, t):
        img = aura[int(t * 12) % len(aura)]
        sc.fx(c, img, sc.ax, img.height / PPU * 0.36 + 0.0)
    def front(c, t):
        if st['stopped'] and 0.3 <= t < 0.9 and st['hits'] < 6 and t >= 0.3 + st['hits'] * 0.1:
            st['hits'] += 1
            sc.hit_rival(0.4, 0.45)
            st['fx'].append(0.0)
        for i in range(len(st['fx'])):
            k = int(st['fx'][i] * 20)
            if k < len(fire):
                sc.fx(c, fire[k], sc.ax + 2.2 * PPU, 1.7 + 1.2)
            st['fx'][i] += DT
    def ev(t):
        if t < DT: super_flash(sc)
    run_attack(sc, 'DragonCarmesi', 1.4, order=order, draw_back=back, draw_front=front, ax_func=axf, events=ev, dark_until=1.0)
    idle_pad(sc, 0.6)
    return sc

def sim_elias(kind):
    a = Char('Elias')
    spark_big = load_fx('Elias/Efectos/DestelloElectrico', 1.9)
    if kind == 'especial':
        sc = Scene(a, 'Leo', 4.0, 'Elias · Especial: Blink Trasero (reaparece detrás)')
        idle_pad(sc, 0.4)
        fl = []
        dis = a.anim('Desaparecer'); rea = a.anim('Reaparecer')
        t = 0.0
        while t < 0.25 + 0.1:
            c = sc.bg()
            if t < 0.25:
                sc.draw_char(c, a, dis[min(3, int(t / 0.35 * 4))], sc.ax)
            elif not fl:
                fl.append([sc.ax, 0.0])
            sc.rival_frame(c, t)
            for f in fl:
                k = int(f[1] * 30)
                if k < len(spark_big): sc.fx(c, spark_big[k], f[0], 1.9)
                f[1] += DT
            sc.finish(c)
            t += DT
        sc.ax = sc.rx + 1.8 * PPU
        fl.append([sc.ax, 0.0])
        t2 = 0.0
        while t2 < 0.9:
            c = sc.bg()
            sc.draw_char(c, a, rea[min(3, int(t2 / 0.35 * 4))], sc.ax, -1)
            sc.rival_frame(c, t + t2)
            for f in fl:
                k = int(f[1] * 30)
                if k < len(spark_big): sc.fx(c, spark_big[k], f[0], 1.9)
                f[1] += DT
            sc.finish(c)
            t2 += DT
        idle = a.anim('Idle')
        for i in range(10):
            c = sc.bg(); sc.draw_char(c, a, idle[(i // 3) % 4], sc.ax, -1); sc.rival_frame(c, 2 + i * DT); sc.finish(c)
        return sc
    sc = Scene(a, 'Leo', 2.4, 'Elias · Súper: Sobredosis de Temp V (12 x 25)')
    idle_pad(sc, 0.4)
    order = [0, 1, 2, 3, 3, 3, 3, 3, 3, 3, 3, 3, 8, 9, 10, 11, 12]
    ghosts = a.anim('SuperAereo+SuperRemate')
    spark = load_fx('Elias/Efectos/DestelloElectrico', 0.8)
    st = {'hits': 0, 'items': [], 'fl': []}
    import random
    random.seed(3)
    def front(c, t):
        if abs(t - 0.3) < DT / 2 or abs(t - 1.2) < DT / 2:
            st['fl'].append([sc.ax, 0.0])
        if 0.3 <= t < 1.2 and st['hits'] < 12 and t >= 0.3 + st['hits'] * 0.075:
            st['hits'] += 1
            side = 1 if st['hits'] % 2 else -1
            g = ghosts[st['hits'] % len(ghosts)]
            st['items'].append(['g', g, sc.rx + side * 1.6 * PPU, -side, 0.0])
            st['items'].append(['s', None, sc.rx + random.uniform(-0.6, 0.6) * PPU, random.uniform(1.0, 3.2), 0.0])
            sc.hit_rival(0.2, 0.45)
        for it in st['items']:
            if it[0] == 'g' and it[4] < 0.25:
                sc.draw_char(c, a, it[1], it[2], it[3], (80, 160, 255), 0.55, alpha=1 - it[4] / 0.25)
            elif it[0] == 's':
                k = int(it[4] * 40)
                if k < len(spark): sc.fx(c, spark[k], it[2], it[3])
            it[4] += DT
        for f in st['fl']:
            k = int(f[1] * 30)
            if k < len(spark_big): sc.fx(c, spark_big[k], f[0], 1.9)
            f[1] += DT
    def ev(t):
        if t < DT: super_flash(sc)
    run_attack(sc, 'SuperGancho+SuperAereo+SuperRemate', 1.7, order=order, draw_front=front, events=ev,
               dark_until=1.0, invisible=lambda t: 0.3 <= t < 1.2)
    idle_pad(sc, 0.6)
    return sc

def sim_oscar(kind):
    a = Char('Oscar')
    claw = load_fx('Oscar/Efectos/Zarpazo', 2.6)
    if kind == 'especial':
        sc = Scene(a, 'Leo', 5.6, 'Oscar · Especial: Tentáculo Atractor + Zarpazo (20 + 60)')
        idle_pad(sc, 0.4)
        seg = Image.open(f'{ART}/Oscar/Biomasa/Tentaculo_Tramo.png').convert('RGBA')
        tip = Image.open(f'{ART}/Oscar/Biomasa/Tentaculo_Punta.png').convert('RGBA')
        k = a.s
        seg = seg.resize((int(seg.width * k), int(seg.height * k)), Image.NEAREST)
        tip = tip.resize((int(tip.width * k), int(tip.height * k)), Image.NEAREST)
        startup, active, recovery = 14/60, 0.12, 26/60
        st = {'pulled': False, 'fx': []}
        def amount(t):
            if t < startup: return max(0, (t / startup - 0.5) * 2)
            if t < startup + active: return 1
            return max(0, 1 - (t - startup - active) / (recovery * 0.5))
        def front(c, t):
            am = amount(t)
            if am > 0.01:
                x0 = sc.ax + (4.1 - 1.9) * PPU
                length = 3.8 * PPU * am
                y = 1.7 + 1.2
                x = x0
                while x < x0 + length - tip.width:
                    sc.fx(c, seg, x + seg.width / 2, y); x += seg.width
                sc.fx(c, tip, x0 + length - tip.width / 2, y)
            if t >= startup and not st['pulled']:
                st['pulled'] = True
                sc.hit_rival(0, 0.8)
            if st['pulled'] and t < startup + 0.45:
                target = sc.ax + 1.8 * PPU
                sc.rx += (target - sc.rx) * 0.25
        dur = (startup + active + recovery) / 1.3
        run_attack(sc, 'Tentaculo', dur, total=startup + 0.45, draw_front=front)
        def front2(c, t):
            if abs(t - 0.08) < DT / 2:
                sc.hit_rival(5, 0.45); st['fx'].append(0.0)
            for i in range(len(st['fx'])):
                kk = int(st['fx'][i] * 40)
                if kk < len(claw): sc.fx(c, claw[kk], sc.ax + 2.0 * PPU, 2.3)
                st['fx'][i] += DT
        run_attack(sc, 'Zarpazo', 0.26 / 1.9, total=0.6, draw_front=front2)
        idle_pad(sc, 0.6)
        return sc
    sc = Scene(a, 'Leo', 2.6, 'Oscar · Súper: Frenesí Simbiótico (6 x 50)')
    idle_pad(sc, 0.4)
    import random
    random.seed(5)
    st = {'hits': 0, 'fx': []}
    def front(c, t):
        if 0.3 <= t < 0.9 and st['hits'] < 6 and t >= 0.3 + st['hits'] * 0.1:
            st['hits'] += 1
            sc.hit_rival(0.4, 0.45)
            st['fx'].append([sc.rx + random.uniform(-0.5, 0.5) * PPU, random.uniform(1.2, 3.0), 0.0])
        for f in st['fx']:
            kk = int(f[2] * 40)
            if kk < len(claw): sc.fx(c, claw[kk], f[0], f[1])
            f[2] += DT
    def ev(t):
        if t < DT: super_flash(sc)
    run_attack(sc, 'SuperTransformacion+SuperLevantar+SuperAzoton', 1.4 / 1.6, total=1.4, draw_front=front, events=ev, dark_until=1.0)
    idle_pad(sc, 0.6)
    return sc

def sim_panchito(kind):
    a = Char('Panchito')
    if kind == 'especial':
        sc = Scene(a, 'Leo', 4.2, 'Panchito · Especial: Tornado (4 golpes de 35 a 10)')
        idle_pad(sc, 0.4)
        frames = a.anim('Tornado')
        st = {'hits': 0}
        startup, active = 10/60, 40/60
        def ev(t):
            if startup <= t < startup + active and st['hits'] < 4 and t >= startup + st['hits'] * active / 4:
                st['hits'] += 1
                sc.hit_rival(1, 0.25)
        t = 0.0
        while t < startup + active + 24/60:
            c = sc.bg()
            sc.draw_char(c, a, frames[int(t * 16) % len(frames)], sc.ax)
            sc.rival_frame(c, t)
            ev(t)
            sc.finish(c)
            t += DT
        idle_pad(sc, 0.6)
        return sc
    sc = Scene(a, 'Leo', 6.5, 'Panchito · Súper: Demolición (3 x 40 + azote 200)')
    idle_pad(sc, 0.4)
    quake = load_fx('Panchito/Efectos/Terremoto', 3.2 * 80 / 164)
    st = {'stopped': False, 'hits': 0, 'fx': []}
    def axf(t, x):
        if 0.35 <= t < 0.95 and not st['stopped']:
            x += 5 / 0.6 * PPU * DT
            if sc.rx - x < 3.0 * PPU:
                st['stopped'] = True
        return x
    def front(c, t):
        if st['stopped'] and 0.35 <= t < 0.95 and st['hits'] < 4 and t >= 0.35 + st['hits'] * 0.15:
            st['hits'] += 1
            if st['hits'] == 4:
                sc.hit_rival(3, 0.6); st['fx'].append(0.0); sc.shake = 7
            else:
                sc.hit_rival(0.5, 0.45)
        for i in range(len(st['fx'])):
            kk = int(st['fx'][i] * 16)
            if kk < len(quake): sc.fx(c, quake[kk], sc.rx - 0.4 * PPU, quake[0].height / PPU / 2 - 0.1)
            st['fx'][i] += DT
    def ev(t):
        if t < DT: super_flash(sc)
    run_attack(sc, 'SuperAgachar+SuperCarrera+SuperAzote', 1.45 / 1.8, total=1.6, draw_front=front, ax_func=axf, events=ev, dark_until=1.0)
    idle_pad(sc, 0.6)
    return sc

def sim_pedro(kind):
    a = Char('Pedro')
    if kind == 'especial':
        sc = Scene(a, 'Leo', 4.0, 'Pedro · Especial: Embestida en Moto (100)')
        sc.ax = 150
        sc.rx = sc.ax + 4.0 * PPU
        idle_pad(sc, 0.4)
        st = {'hit': False}
        startup, active = 16/60, 20/60
        def axf(t, x):
            if startup <= t < startup + active:
                x += 7 / active * PPU * DT
                if not st['hit'] and x + 1.5 * PPU > sc.rx:
                    st['hit'] = True
                    sc.rival_face = -1
                    sc.hit_rival(9, 0.7)
            return x
        run_attack(sc, 'EmbestidaMoto', startup + active + 26/60, draw_front=None, ax_func=axf)
        idle = a.anim('Idle')
        for i in range(14):
            c = sc.bg(); sc.draw_char(c, a, idle[(i // 3) % 4], sc.ax); sc.rival_frame(c, 2 + i * DT); sc.finish(c)
        return sc
    sc = Scene(a, 'Leo', 5.5, 'Pedro · Súper: Aliento de Dragón (4 x 75)')
    idle_pad(sc, 0.4)
    flame = load_fx('Pedro/Efectos/AlientoDragon', scale=1)
    st = {'hits': 0}
    def front(c, t):
        if 0.4 <= t < 1.0:
            k = (t - 0.4) / 0.6
            img = flame[min(len(flame) - 1, int(k * len(flame)))]
            grow = 1 + 0.7 * k
            width = 6.5 * PPU / 1.7 * grow
            sc_ = width / img.width
            img = img.resize((max(1, int(img.width * sc_)), max(1, int(img.height * sc_))), Image.NEAREST)
            x0 = sc.ax + (4.65 - 3.25) * PPU
            sc.fx(c, img, x0 + img.width / 2, 1.7 + 1.45)
            if st['hits'] < 4 and t >= 0.4 + st['hits'] * 0.15:
                st['hits'] += 1
                sc.hit_rival(0.6, 0.45)
    def ev(t):
        if t < DT: super_flash(sc)
    run_attack(sc, 'SuperEncendedor+SuperEscupir', 1.5 / 1.6, total=1.5, draw_front=front, events=ev, dark_until=1.0)
    idle_pad(sc, 0.6)
    return sc

def sim_sinodal(kind):
    a = Char('Sinodal')
    if kind == 'especial':
        sc = Scene(a, 'Leo', 7.5, 'El Sinodal · Especial: Lluvia de Exámenes (3 x 40)')
        idle_pad(sc, 0.4)
        leaf = load_fx('Sinodal/Efectos/HojaExamen', 0.6)
        st = {'leaves': None, 'hit': False}
        startup = 12/60
        def front(c, t):
            if t >= startup and st['leaves'] is None:
                x0 = sc.ax + 1.4 * PPU
                st['leaves'] = [[x0, 1.7 + 0.9, ang, True] for ang in (-9, 0, 9)]
            if st['leaves']:
                for lf in st['leaves']:
                    if not lf[3]: continue
                    r = math.radians(lf[2])
                    lf[0] += 8 * PPU * math.cos(r) * DT
                    lf[1] += 8 * math.sin(r) * DT
                    if lf[0] >= sc.rx - 25 and 0.3 < lf[1] < 3.6:
                        lf[3] = False
                        sc.hit_rival(2, 0.3)
                        continue
                    img = leaf[int(t * 10) % len(leaf)].rotate(-360 * t, expand=True)
                    sc.fx(c, img, lf[0], lf[1])
        run_attack(sc, 'LluviaDeExamenes', 12/60 + 0.05 + 16/60, total=1.4, draw_front=front)
        idle_pad(sc, 0.6)
        return sc
    sc = Scene(a, 'Leo', 3.2, 'El Sinodal · Súper: Examen Extraordinario (250 + 100)')
    idle_pad(sc, 0.4)
    rays = [f.resize((int(f.width * a.s * 2.2), int(f.height * a.s * 2.2)), Image.NEAREST) for f in load_fx('Sinodal/Efectos/Rayos', scale=1)]
    wave = load_fx('Sinodal/Efectos/OndaSello', 3.2 * 45 / 85)
    st = {'hits': 0, 'fx': []}
    def back(c, t):
        img = rays[int(t * 12) % len(rays)]
        sc.fx(c, img, sc.ax, img.height / PPU * 0.36)
    def front(c, t):
        if 0.6 <= t < 0.9 and st['hits'] < 2 and t >= 0.6 + st['hits'] * 0.15:
            st['hits'] += 1
            if st['hits'] == 2:
                sc.hit_rival(6, 0.6); st['fx'].append(0.0); sc.shake = 8
            else:
                sc.hit_rival(0.5, 0.6)
        for i in range(len(st['fx'])):
            kk = int(st['fx'][i] * 16)
            if kk < len(wave): sc.fx(c, wave[kk], sc.ax + 2.4 * PPU, wave[0].height / PPU / 2 - 0.1)
            st['fx'][i] += DT
    def ev(t):
        if t < DT: super_flash(sc)
    run_attack(sc, 'SuperCarga+SuperMartillazo', 0.6 + 0.3 + 35/60, draw_back=back, draw_front=front, events=ev, dark_until=1.0)
    idle_pad(sc, 0.6)
    return sc

SIMS = {'Leo': sim_leo, 'Alex': sim_alex, 'Elias': sim_elias, 'Oscar': sim_oscar,
        'Panchito': sim_panchito, 'Pedro': sim_pedro, 'Sinodal': sim_sinodal}
NAMES = {'Sinodal': 'ElSinodal'}

def anim_gifs(name):
    """Un GIF por cada animación del personaje (carpetas con cuadros, sin efectos)."""
    ch = Char(name)
    out = f'{OUT}/{NAMES.get(name, name)}/Animaciones'
    os.makedirs(out, exist_ok=True)
    for folder in sorted(os.listdir(f'{ART}/{name}')):
        path = f'{ART}/{name}/{folder}'
        if not os.path.isdir(path) or folder in ('Animaciones', 'Efectos', 'Biomasa', 'Objetos', 'Proyectil'):
            continue
        if not glob.glob(path + '/*.png'):
            continue
        frames = ch.anim(folder)
        w = int(max(f[0].width for f in frames) + 40); h = int(max(f[2] for f in frames) + 30)
        imgs = []
        maxfx = max(f[1] for f in frames)
        for img, fx, fy in frames:
            c = Image.new('RGBA', (w, h), (26, 30, 46, 255))
            c.alpha_composite(img, (int(20 + maxfx - fx), int(h - 10 - fy)))
            imgs.append(c.convert('RGB'))
        loop = folder in ('Idle', 'Caminar', 'Tornado')
        imgs[0].save(f'{out}/{folder}.gif', save_all=True, append_images=imgs[1:], duration=150 if loop else 130, loop=0)
    # Efectos sueltos del personaje
    fxroot = f'{ART}/{name}/Efectos'
    folders = [(f'{fxroot}/{d}', d) for d in sorted(os.listdir(fxroot))] if os.path.isdir(fxroot) else []
    if name == 'Leo':
        folders.append((f'{ART}/Leo/Proyectil', 'OndaMusical'))   # Las ondas de Leo están en Proyectil.
    if folders:
        for path, folder in folders:
            files = sorted(glob.glob(f'{path}/*.png'))
            if not files: continue
            fr = [Image.open(p).convert('RGBA') for p in files]
            k = max(1, 200 // max(f.height for f in fr))
            W2 = max(f.width for f in fr) * k + 20; H2 = max(f.height for f in fr) * k + 20
            imgs = []
            for f in fr:
                c = Image.new('RGBA', (W2, H2), (26, 30, 46, 255))
                f2 = f.resize((f.width * k, f.height * k), Image.NEAREST)
                c.alpha_composite(f2, ((W2 - f2.width) // 2, (H2 - f2.height) // 2))
                imgs.append(c.convert('RGB'))
            os.makedirs(f'{OUT}/{NAMES.get(name, name)}/Efectos', exist_ok=True)
            imgs[0].save(f'{OUT}/{NAMES.get(name, name)}/Efectos/{folder}.gif', save_all=True, append_images=imgs[1:], duration=80, loop=0)

if __name__ == '__main__':
    only = sys.argv[3:] or list(SIMS)
    for name in only:
        anim_gifs(name)
        for kind in ('especial', 'super'):
            sc = SIMS[name](kind)
            label = 'Especial' if kind == 'especial' else 'Super'
            path = f'{OUT}/{NAMES.get(name, name)}/{NAMES.get(name, name)}_{label}.gif'
            sc.save(path)
            print(path, len(sc.frames))
