"""Prolog (STOPPED CLOCK) replikleri — ElevenLabs eleven_v3, İngilizce ses + Türkçe altyazı metni.
Sesler: Deniz=Callum, Marcus=Charlie (önceki sahnelerle aynı), Pilot=Brian, Dr. Bianchi=Antoni.
Çıktı: Assets/Vanta/Ses/Prolog/Replik/<id>.ogg + prolog_replik.json (id, kim, sure, en, tr). Anahtar: oturum .el_key (repoya girmez).
python3 prolog_seslendirme.py"""
import json, os, subprocess, urllib.request
KEY = open("/tmp/claude-0/-home-user-Hasan/57397860-458e-5bcc-8acd-174b221836c9/scratchpad/.el_key").read().strip()
OUT = "/home/user/Hasan/bodycam/Assets/Vanta/Ses/Prolog/Replik/"
SES = {"DENIZ": "N2lVS1w4EtoT3dr4eOWO", "MARCUS": "IKne3meq5aSn9XLyUdCD", "PILOT": "nPczCjzI2devNBz1zQrb", "BIANCHI": "ErXwobaYiN019PkySvjV"}
R = [
 # P-1 helikopter (sinematik)
 ("p1_01", "MARCUS", "[amused, warm] Winding a watch. Last time I saw somebody do that, it was my abuelo.", "Saat kurmak. Bunu en son dedemin yaptığını görmüştüm."),
 ("p1_02", "DENIZ", "[quiet, flat] Was my father's. No battery. Needs nobody.", "Babamındı. Pil istemiyor. Kimseye de muhtaç değil."),
 ("p1_03", "MARCUS", "[smiles] Like you. Says so in your file: \"Not a team player.\"", "Senin gibi. Dosyanda öyle yazıyor: \"Takım oyuncusu değil.\""),
 ("p1_04", "DENIZ", "[dry] What else it says?", "Dosyada başka ne yazıyor?"),
 ("p1_05", "MARCUS", "[calm, kind] You pass today, you're VANTA. You don't... the army takes you back. Don't worry, mijo.", "Bugün geçersen VANTA'dasın. Geçemezsen... ordu seni geri alır, merak etme."),
 ("p1_06", "PILOT", "[radio, loud over rotor noise] Two minutes. Village in sight. Sandstorm on us in twenty.", "İki dakika. Köy görüşte. Kum fırtınası yirmi dakikada üstümüzde."),
 ("p1_07", "MARCUS", "[commanding, over rotor noise] Listen up. Four aid workers, basement of the mosque. Militia holds the village till morning. We go in, we grab them, we get out. Nobody's a hero today.", "Dinleyin. Yardım kuruluşundan dört kişi, caminin bodrumunda. Milis köyü sabaha kadar tutuyor. Gireriz, alırız, çıkarız. Kimse kahraman olmuyor bugün."),
 ("p1_08", "MARCUS", "[close, quieter] You're on my left. What I see, you see.", "Sen benim solumdasın. Ben ne görürsem sen de onu görüyorsun."),
 # P-2 köy girişi
 ("p2_01", "MARCUS", "[whispering, tactical] Stay low, kid. Behind the wall. Lean left. Take a look.", "Alçak dur. Duvarın arkası. Sol köşeye eğil, bak."),
 ("p2_02", "MARCUS", "[whispering] Good. Now tell me what you see.", "İyi. Şimdi gördüğünü söyle."),
 ("p2_03", "DENIZ", "[whispering, focused] Market square. Two armed. Behind the car.", "Pazar yerinde iki silahlı. Arabanın arkasında."),
 ("p2_04", "MARCUS", "[whispering, tense] On my mark. Three... two... one. Now!", "Benim işaretimle. Üç... iki... bir. Şimdi!"),
 ("p2_05", "MARCUS", "[annoyed, then grudging] I said on my mark! Dios... nice shot, though.", "İşaret dedim! Neyse... iyi atış."),
 ("p2_06", "MARCUS", "[tactical, moving] Clear. Move up. Alleys, west side. Stay on my left.", "Temiz. İlerle. Batıdaki ara sokaklar. Solumda kal."),
 # P-3 ara sokaklar
 ("p3_01", "DENIZ", "[shouting, commanding] Get down! Hands! Show me your hands!", "Yere yat! Ellerini göster!"),
 ("p3_02", "MARCUS", "[softer, serious] Not everybody's the enemy. Remember that. That's the hardest part of this job.", "Herkes düşman değil. Unutma bunu. Bu işte en zor kısım bu."),
 ("p3_03", "MARCUS", "[shocked, furious] What did you do?! He was a kid! ¿Qué hiciste?!", "Sen ne yaptın?! O bir çocuktu!"),
 ("p3_04", "MARCUS", "[tactical] Mosque is ahead. Courtyard first, then the basement stairs.", "Cami ileride. Önce avlu, sonra bodrum merdiveni."),
 # P-4 cami bodrumu
 ("p4_01", "MARCUS", "[whispering] Basement. Slow. Doors first, then the room.", "Bodrum. Yavaş. Önce kapı, sonra oda."),
 ("p4_02", "BIANCHI", "[frightened, Italian accent, weak] Madonna... who... who sent you?", "Sizi... sizi kim gönderdi?"),
 ("p4_03", "MARCUS", "[calm, reassuring] We're the only phone call you got, doc. Can you walk?", "Size gelen tek telefondan biz çıktık, doktor. Yürüyebiliyor musunuz?"),
 ("p4_04", "BIANCHI", "[weak, grateful, Italian accent] Grazie... grazie. I can walk.", "Grazie... yürüyebilirim."),
 # P-5 kum fırtınası
 ("p5_01", "MARCUS", "[shouting over wind] Convoy's moving! Stay with the doc! Helo's three hundred meters out!", "Konvoy hareket ediyor! Doktorun yanında kal! Helikopter üç yüz metre ileride!"),
 ("p5_02", "PILOT", "[radio, urgent, wind noise] Storm's on top of me, I can't hold more than forty seconds!", "Fırtına üstümde, kırk saniyeden fazla bekleyemem!"),
 # P-6 Marcus geri döner (sinematik)
 ("p6_01", "PILOT", "[radio, shouting] Reyes, I'm lifting! That's an order!", "Reyes, kalkıyorum! Emir bu!"),
 ("p6_02", "MARCUS", "[breathing hard, determined] Give me a minute.", "Bir dakika ver bana."),
 ("p6_03", "PILOT", "[radio, shouting] You don't have a minute!", "Bir dakikan yok!"),
 ("p6_04", "MARCUS", "[determined, shouting] Then half a minute. ¡Ándale!", "O zaman yarım dakika."),
 ("p6_05", "MARCUS", "[breathless, carrying weight, warm] File said \"not a team player.\" Well, now you got a team. Like it or not, hermano.", "Dosyanda takım oyuncusu değil yazıyordu. Şimdi bir takımın var. İster misin istemez misin."),
 # P-7 helikopter — yemin (sinematik)
 ("p7_01", "MARCUS", "[gentle, quiet] Your watch stopped. You didn't.", "Saatin durdu. Sen durmadın."),
 ("p7_02", "DENIZ", "[strained, hurting] Why you came back? There was an order.", "Neden geri döndün? Emir vardı."),
 ("p7_03", "MARCUS", "[quiet, certain] Orders are for people. People aren't for orders. [pause] From now on, I got your back.", "Emirler insanlar için. İnsanlar emirler için değil. Bundan sonra arkanı ben kollarım."),
 ("p7_04", "DENIZ", "[tries to laugh, coughs] Allah kahretsin.", "Allah kahretsin."),
 ("p7_05", "MARCUS", "[laughs warmly] Look at you. Dug you out of that sand myself. That's your name now. Dusty. Anybody complains, they come to me.", "Seni o kumun içinden ben çıkardım. Bundan sonra adın bu: Dusty. İtiraz eden olursa bana gelsin."),
 ("p7_06", "MARCUS", "[quiet, heavy] Don't forget that kid. I never forgot any of 'em.", "O çocuğu unutma. Ben hiçbirini unutmadım."),
]
os.makedirs(OUT, exist_ok=True)
kayit = []
for rid, kim, en, tr in R:
    mp3 = OUT + rid + ".mp3"; ogg = OUT + rid + ".ogg"
    if not os.path.exists(ogg):
        req = urllib.request.Request(f"https://api.elevenlabs.io/v1/text-to-speech/{SES[kim]}?output_format=mp3_44100_128", method="POST",
              data=json.dumps({"text": en, "model_id": "eleven_v3", "language_code": "en"}).encode(), headers={"xi-api-key": KEY, "Content-Type": "application/json"})
        open(mp3, "wb").write(urllib.request.urlopen(req, timeout=180).read())
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", mp3, "-af", "silenceremove=start_periods=1:start_threshold=-45dB,areverse,silenceremove=start_periods=1:start_threshold=-45dB,areverse,loudnorm=I=-18:TP=-2",
                        "-ac", "1", "-ar", "44100", "-q:a", "6", ogg], check=True)
        os.remove(mp3)
    sure = float(subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", ogg], capture_output=True, text=True).stdout.strip() or 0)
    metin = en.split("] ", 1)[-1] if en.startswith("[") else en
    kayit.append({"id": rid, "kim": kim, "sure": round(sure, 2), "en": metin, "tr": tr})
    print(rid, kim, round(sure, 2))
json.dump(kayit, open(OUT + "prolog_replik.json", "w"), ensure_ascii=False, indent=1)
print("TAMAM", len(kayit))
