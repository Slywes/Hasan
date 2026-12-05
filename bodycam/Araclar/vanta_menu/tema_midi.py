"""VANTA ana teması (özgün beste) → çok kanallı MIDI. GarageBand / Logic / FL Studio'da açılıp enstrümanlar atanır.
Kadro: keman (ana melodi), viyola, çello, kontrbas, flüt, fagot, trompet, bas gitar, synth altyapı, davul makinesi.
72 BPM, 4/4, La minör (armonik minör renk: Mi majör akoru, Sol#). ~2:43.
python3 tema_midi.py <cikti.mid>"""
import sys, struct
OUT = sys.argv[1]; TPB = 480; BPM = 72
q, e, s, h, w = TPB, TPB // 2, TPB // 4, TPB * 2, TPB * 4
BAR = w
def nota(ad):
    """'A4', 'G#4', 'C5' → MIDI numarası"""
    isim = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}
    n = isim[ad[0]]; i = 1
    if ad[i] == "#": n += 1; i += 1
    elif ad[i] == "b": n -= 1; i += 1
    return 12 * (int(ad[i:]) + 1) + n

class Kanal:
    def __init__(self, ad, ch, prog):
        self.ad, self.ch, self.prog, self.olay = ad, ch, prog, []
    def ekle(self, t, n, sure, vel=90):
        self.olay.append((t, 0x90, n, vel)); self.olay.append((t + max(1, sure - 10), 0x80, n, 0))
    def dizi(self, t, notalar, vel=90, oktav=0):
        for (ad, sure) in notalar:
            if ad != "-": self.ekle(t, nota(ad) + 12 * oktav, sure, vel)
            t += sure
        return t
    def bayt(self):
        d = b""; son = 0
        def vlq(x):
            b = [x & 0x7F]; x >>= 7
            while x: b.insert(0, (x & 0x7F) | 0x80); x >>= 7
            return bytes(b)
        isim = self.ad.encode("utf-8")
        d += vlq(0) + b"\xff\x03" + vlq(len(isim)) + isim
        if self.ch != 9: d += vlq(0) + bytes([0xC0 | self.ch, self.prog])
        for (t, tip, n, v) in sorted(self.olay, key=lambda o: (o[0], o[1] == 0x90)):
            d += vlq(t - son) + bytes([tip | self.ch, n, v]); son = t
        d += vlq(0) + b"\xff\x2f\x00"
        return b"MTrk" + struct.pack(">I", len(d)) + d

K = {"keman": Kanal("Keman (ana melodi)", 0, 40), "viyola": Kanal("Viyola", 1, 41), "cello": Kanal("Cello", 2, 42), "kontrbas": Kanal("Kontrbas", 3, 43),
     "flut": Kanal("Flut", 4, 73), "fagot": Kanal("Fagot", 5, 70), "trompet": Kanal("Trompet", 6, 56), "bas": Kanal("Bas gitar", 7, 33),
     "synth": Kanal("Synth altyapi", 8, 89), "davul": Kanal("Davul makinesi", 9, 0)}

# 8 ölçülük döngü: Am | Am | F | E | Dm | Am | E | Am
AKOR = [("A", ["A3", "C4", "E4"]), ("A", ["A3", "C4", "E4"]), ("F", ["F3", "A3", "C4"]), ("E", ["E3", "G#3", "B3"]),
        ("D", ["D3", "F3", "A3"]), ("A", ["A3", "C4", "E4"]), ("E", ["E3", "G#3", "B3"]), ("A", ["A3", "C4", "E4"])]
# ana tema (özgün), 8 ölçü
TEMA = [[("A4", q), ("C5", e), ("B4", e), ("E5", q + e), ("D5", e)],
        [("C5", e), ("B4", e), ("A4", q), ("E4", h)],
        [("F4", e), ("A4", e), ("C5", q), ("D5", e), ("C5", e), ("A4", q)],
        [("G#4", q + e), ("A4", e), ("B4", h)],
        [("D5", q), ("F5", e), ("E5", e), ("D5", q), ("A4", q)],
        [("C5", q + e), ("B4", e), ("A4", h)],
        [("B4", e), ("C5", e), ("B4", e), ("G#4", e), ("E4", q), ("B4", q)],
        [("A4", w)]]
def b(n): return (n - 1) * BAR          # 1'den sayılan ölçü → tick
def akor(n): return AKOR[(n - 1) % 8]

def tema(kanal, bas_olcu, olcu_say=8, vel=92, oktav=0, kaydir=0):
    for i in range(olcu_say): kanal.dizi(b(bas_olcu + i), TEMA[(i + kaydir) % 8], vel, oktav)
def davul(n, tur="tam"):
    t0 = b(n); KICK, SNARE, HAT, OHAT, CRASH, CLAP = 36, 38, 42, 46, 49, 39
    sw = lambda i: s * i + (s // 3 if i % 2 else 0)          # 16'lık swing
    if tur in ("tam", "dolgu"):
        for p in (0, 6, 10, 14 if n % 2 == 0 else 11): K["davul"].ekle(t0 + sw(p), KICK, s, 110)
        for p in (4, 12): K["davul"].ekle(t0 + sw(p), SNARE, s, 105); K["davul"].ekle(t0 + sw(p), CLAP, s, 70)
    if tur == "hafif":
        for p in (0, 10): K["davul"].ekle(t0 + sw(p), KICK, s, 95)
    for p in range(0, 16, 2): K["davul"].ekle(t0 + sw(p), HAT, s, 80 if p % 4 == 0 else 60)
    if tur != "hafif": K["davul"].ekle(t0 + sw(15), OHAT, s, 60)
    if tur == "dolgu":
        for p in range(12, 16): K["davul"].ekle(t0 + sw(p), SNARE, s, 80 + p * 3)
def bas_gitar(n, vel=100):
    kok = nota(akor(n)[0] + "1") + (12 if akor(n)[0] in ("A",) else 12); t0 = b(n)
    desen = [(0, 0, q + e), (q + e, 0, e), (2 * q + e, 12, e), (3 * q, 0, e), (3 * q + e, 7, e)]
    for (t, ar, su) in desen: K["bas"].ekle(t0 + t, kok + ar, su, vel)
def synth(n, vel=55):
    for ad in akor(n)[1]: K["synth"].ekle(b(n), nota(ad), w, vel)
def kontrbas(n, vel=80): K["kontrbas"].ekle(b(n), nota(akor(n)[0] + "2"), w, vel)
def cello_kontra(n, vel=75):
    kok = nota(akor(n)[0] + "2"); K["cello"].ekle(b(n), kok + 12, h, vel); K["cello"].ekle(b(n) + h, kok + 19, h, vel)
def viyola_armoni(n, vel=70):
    ak = akor(n)[1]; K["viyola"].ekle(b(n), nota(ak[1]) + 12, h, vel); K["viyola"].ekle(b(n) + h, nota(ak[2]) + 12, h, vel)
def ostinato(n, kanal, oktav, vel=72):
    kok = nota(akor(n)[0] + "2") + 12 * oktav
    for i in range(8): K[kanal].ekle(b(n) + i * e, kok + (7 if i % 2 else 0), e, vel if i % 2 == 0 else vel - 12)
def trompet_vurus(n, vel=85):
    ak = akor(n)[1]
    for ad in ak[:2]: K["trompet"].ekle(b(n), nota(ad) + 12, e + s, vel)

# ------------------------------------------------------------ yapı
# 1–4 giriş: synth, kontrbas pedalı, flüt temanın başını fısıldar, fagot alçak cevap; davul yok
for n in range(1, 5): synth(n, 45); kontrbas(n, 70)
K["flut"].dizi(b(1), TEMA[0] + TEMA[1], 60); K["fagot"].dizi(b(3), [("F2", h), ("E2", h), ("G#2", h), ("B2", h)], 65)
K["davul"].ekle(b(4) + 3 * q, 49, q, 70); davul(4, "dolgu") if False else None
for p in range(8, 16): K["davul"].ekle(b(4) + p * s, 38, s, 60 + p * 4)       # girişe dolgu
# 5–12 A1: davul makinesi + bas gitar + synth; keman ana tema
for n in range(5, 13): davul(n); bas_gitar(n); synth(n)
K["davul"].ekle(b(5), 49, q, 110); tema(K["keman"], 5)
# 13–20 A2: tema tekrar; viyola armoni, çello kontra, trompet vuruşları
for n in range(13, 21): davul(n, "dolgu" if n == 20 else "tam"); bas_gitar(n); synth(n); viyola_armoni(n); cello_kontra(n)
for n in (13, 15, 16, 17, 19): trompet_vurus(n)
tema(K["keman"], 13, vel=96)
# 21–28 B: tema bir oktav yukarıda, flüt eşlik eder; viyola+çello ostinato; trompet uzun notalar
for n in range(21, 29): davul(n); bas_gitar(n); synth(n); ostinato(n, "viyola", 1); ostinato(n, "cello", 0); kontrbas(n)
K["davul"].ekle(b(21), 49, q, 115); tema(K["keman"], 21, vel=100, oktav=1); tema(K["flut"], 21, vel=70, oktav=1)
for n in range(21, 29, 2): K["trompet"].ekle(b(n), nota(akor(n)[1][2]) + 12, w, 80)
# 29–36 ara bölüm: davul hafif, çello temayı yavaş ve alçak söyler, fagot, son iki ölçüde yükselen yaylılar
for n in range(29, 37): davul(n, "hafif"); synth(n, 60); kontrbas(n, 75)
tema(K["cello"], 29, vel=88, oktav=-1); K["fagot"].dizi(b(31), [("D3", w), ("E3", w), ("A2", w), ("E3", w)], 60)
for n in (35, 36):
    for i in range(16):
        v = 50 + (n - 35) * 30 + i * 2; K["keman"].ekle(b(n) + i * s, nota("E5") + (n - 35) * 2, s, v); K["viyola"].ekle(b(n) + i * s, nota("B4"), s, v - 10)
for p in range(8, 16): K["davul"].ekle(b(36) + p * s, 38, s, 70 + p * 4)
# 37–44 final: tema en güçlü hali — keman + trompet oktav, tüm grup
for n in range(37, 45): davul(n); bas_gitar(n, 110); synth(n, 65); ostinato(n, "cello", 0, 80); viyola_armoni(n, 78); kontrbas(n, 85)
K["davul"].ekle(b(37), 49, q, 120); tema(K["keman"], 37, vel=110, oktav=1); tema(K["trompet"], 37, vel=95); tema(K["flut"], 41, 4, vel=75, oktav=1, kaydir=4)
# 45–48 çıkış: davul yok, keman temayı yalnız çalar, kontrbas eşlik eder; 49: son vuruş
for n in range(45, 49): kontrbas(n, 65); synth(n, 35)
tema(K["keman"], 45, 4, vel=75)
for ad in ("A2", "E3", "A3", "C4", "E4"):
    for k in ("cello", "viyola", "synth", "trompet"): K[k].ekle(b(49), nota(ad) + (12 if k in ("viyola", "trompet") else 0), w, 100)
K["kontrbas"].ekle(b(49), nota("A1"), w, 110); K["bas"].ekle(b(49), nota("A1"), w, 110); K["davul"].ekle(b(49), 49, w, 127); K["davul"].ekle(b(49), 36, q, 127)

# ------------------------------------------------------------ dosya
tempo = 60_000_000 // BPM
t0 = b"\x00\xff\x51\x03" + tempo.to_bytes(3, "big") + b"\x00\xff\x58\x04\x04\x02\x18\x08" + b"\x00\xff\x03\x0aVANTA Tema" + b"\x00\xff\x2f\x00"
izler = [b"MTrk" + struct.pack(">I", len(t0)) + t0] + [k.bayt() for k in K.values()]
with open(OUT, "wb") as f: f.write(b"MThd" + struct.pack(">IHHH", 6, 1, len(izler), TPB) + b"".join(izler))
print("tamam", OUT, "süre ~", round(49 * 4 * 60 / BPM), "sn,", len(izler) - 1, "kanal")
