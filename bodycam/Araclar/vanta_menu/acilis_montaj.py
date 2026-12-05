"""VANTA açılış sinematiği "SORGU" — son montaj (ffmpeg).
Görüntü: sorgu tek plan → geçmiş flaşları (Marcus, Selin) → sorgu → flaşlar (Tomasz, Leo) → sorgu → kapanış (kanlı logo, 6 YEARS EARLIER, kum).
Ses: tema müziği (Manhattan Shadows) baştan sona kesintisiz; replikler sorgu parçalarıyla birlikte kaydırılır; flaşlarda müzik öne çıkar.
python3 acilis_montaj.py <girdi_klasoru> <cikti.mp4>
girdi_klasoru: sorgu.mp4 (Mac render, 51 sn), flas_marcus.mp4, flas_selin.mp4, flas_tomasz.mp4, flas_leo.mp4 (5 sn), son.mp4 (14 sn)"""
import sys, os, json, subprocess
G, OUT = sys.argv[1], sys.argv[2]
KOK = "/home/user/Hasan/bodycam/"; SES = KOK + "Assets/Vanta/Ses/Acilis/"; MUZIK = KOK + "Assets/Vanta/Muzik/manhattan_shadows.mp3"
FL = 2.6          # her flaşın süresi (sn); flaş videosunun 1.2. saniyesinden alınır (isim kadrajda)
# kurgu: (kaynak, başlangıç, bitiş, tür)
PARCA = [("sorgu.mp4", 0.0, 29.4, "sorgu"), ("flas_marcus.mp4", 1.2, 1.2 + FL, "flas"), ("flas_selin.mp4", 1.2, 1.2 + FL, "flas"),
         ("sorgu.mp4", 29.4, 37.4, "sorgu"), ("flas_tomasz.mp4", 1.2, 1.2 + FL, "flas"), ("flas_leo.mp4", 1.2, 1.2 + FL, "flas"),
         ("sorgu.mp4", 37.4, 51.0, "sorgu"), ("son.mp4", 0.0, 14.0, "son")]
gir, fc, n = [], [], 0
for i, (dosya, a, b, tur) in enumerate(PARCA):
    gir += ["-ss", f"{a:.3f}", "-t", f"{b - a:.3f}", "-i", os.path.join(G, dosya)]
    v = f"[{i}:v]scale=1920:1080:force_original_aspect_ratio=decrease,pad=1920:1080:(ow-iw)/2:(oh-ih)/2,fps=24,setsar=1,format=yuv420p"
    if tur == "flas":   # geçmiş: soluk renk, soğuk ton, gren, girişte 2 karelik beyaz patlama
        v += ",eq=saturation=0.35:contrast=1.1:brightness=-0.02,colorbalance=bs=0.06:bm=0.03,noise=alls=10:allf=t,fade=t=in:st=0:d=0.12:color=white"
    if tur == "sorgu" and a > 0: v += ",fade=t=in:st=0:d=0.08:color=white"   # flaştan dönüşte kısa beyaz
    fc.append(v + f"[v{i}]")
fc.append("".join(f"[v{i}]" for i in range(len(PARCA))) + f"concat=n={len(PARCA)}:v=1:a=0[vout]")
# replikler: sorgu zamanından montaj zamanına
def montaj_zamani(t):
    ofs = 0.0; bas = 0.0
    for dosya, a, b, tur in PARCA:
        if tur == "sorgu" and a <= t < b: return bas + (t - a)
        bas += b - a
    return None
RJ = json.load(open(SES + "replikler.json")); k = len(PARCA); ses_g = []; karis = []
toplam = sum(b - a for _, a, b, _ in PARCA)
ses_g += ["-i", MUZIK]; karis.append(f"[{k}:a]atrim=0:{toplam:.2f},afade=t=out:st={toplam - 4:.2f}:d=4,volume=0.85[m]")
for j, r in enumerate(RJ):
    tm = montaj_zamani(r["bas"])
    if tm is None: continue
    ses_g += ["-i", SES + r["dosya"]]; ms = int(tm * 1000)
    karis.append(f"[{k + 1 + j}:a]aformat=sample_rates=48000:channel_layouts=stereo,adelay={ms}|{ms},volume=1.6[r{j}]")
# müzik konuşmalarda geri çekilir (sidechain)
rl = "".join(f"[r{j}]" for j in range(len(RJ)))
karis.append(f"{rl}amix=inputs={len(RJ)}:normalize=0[ses]")
karis.append("[ses]asplit=2[ses1][ses2]")
karis.append("[m]aformat=sample_rates=48000:channel_layouts=stereo[m2]")
karis.append("[m2][ses1]sidechaincompress=threshold=0.03:ratio=6:attack=20:release=400[mduk]")
karis.append("[mduk][ses2]amix=inputs=2:normalize=0,alimiter=limit=0.95[aout]")
cmd = ["ffmpeg", "-y", "-loglevel", "error"] + gir + ses_g + ["-filter_complex", ";".join(fc + karis), "-map", "[vout]", "-map", "[aout]",
       "-c:v", "libx264", "-crf", "14", "-preset", "slow", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "256k", "-t", f"{toplam:.2f}", OUT]
r = subprocess.run(cmd, capture_output=True, text=True); print(r.stderr[-1500:]); r.check_returncode(); print("@@MONTAJ", OUT, round(toplam, 1), "sn")
