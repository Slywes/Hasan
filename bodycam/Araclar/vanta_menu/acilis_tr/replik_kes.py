import subprocess, json
# (no, kim, dosya, kes_bas, kes_son, videodaki_zaman, tr metin)
L=[(1,"S","wyman",0.10,0.92,21.3,"Adınız."),(2,"D","david",0.12,2.25,23.2,"Deniz Aksoy."),(3,"S","wyman",1.18,2.25,25.45,"Çağrı adınız."),
   (4,"D","david",2.82,3.70,27.0,"Dusty."),(5,"S","wyman",2.52,5.70,30.3,"Ekibinizden kimse hayatta değil, Bay Aksoy."),
   (6,"S","wyman",5.80,9.25,33.6,"Ve hepsinin dosyasında sizin imzanız var."),(7,"D","david",4.38,6.40,37.6,"O imzaları ben atmadım."),
   (8,"S","wyman",9.45,12.75,40.0,"O hâlde anlatın. Her şey nerede başladı?"),(9,"D","david",6.62,8.30,44.2,"Bir kum fırtınasında."),
   (10,"D","david",8.60,12.28,46.6,"Bana bu adı veren adam... beni orada kurtardı.")]
out=[]
for no,kim,f,a,b,t,tr in L:
    ad=f"replik_{no:02d}.wav"
    # kırp, kısa yumuşak giriş/çıkış, ses seviyesi eşitle, küçük beton oda yankısı (sorgucu biraz daha uzak/koyu)
    oda="aecho=0.8:0.55:38|61:0.22|0.12" if kim=="D" else "lowpass=f=7000,aecho=0.8:0.6:42|70:0.3|0.18"
    subprocess.run(["ffmpeg","-v","error","-y","-ss",str(a),"-to",str(b),"-i",f+".mp3","-af",f"afade=t=in:d=0.03,areverse,afade=t=in:d=0.08,areverse,{oda},loudnorm=I=-17:TP=-2","-ac","1","-ar","48000",ad],check=True)
    sure=float(subprocess.run(["ffprobe","-v","error","-show_entries","format=duration","-of","csv=p=0",ad],capture_output=True,text=True).stdout)
    out.append(dict(no=no,kim=kim,dosya=ad,bas=t,sure=round(sure,2),tr=tr)); print(no,kim,t,round(sure,2),tr)
json.dump(out,open("replikler_tr.json","w"),ensure_ascii=False,indent=1)
# çakışma denetimi
for x,y in zip(out,out[1:]):
    if x["bas"]+x["sure"]>y["bas"]: print("CAKISMA",x["no"],y["no"],round(x["bas"]+x["sure"]-y["bas"],2))
