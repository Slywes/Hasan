"""Brifing 1-1 sahnesi: Selin'in boynu düzeltilir (selin_boyun.py), Mac (M4, GPU) render'ı için paketlenir (1080p MP4, altyazısız).
Gelen MP4 kareye açılıp sinematik_birlestir.py ile altyazı/kararma eklenir.
blender -b --factory-startup -P brifing_paket.py -- <cikti.blend> [ornek=64]"""
import bpy, sys, os
A = sys.argv[sys.argv.index("--") + 1:]; OUT = A[0]; ORNEK = int(A[1]) if len(A) > 1 else 64
KOK = "/home/user/Hasan/bodycam/"
bpy.ops.wm.open_mainfile(filepath=KOK + "Assets/Fab/Vanta/sinematik/brifing_sahne.blend"); sc = bpy.context.scene
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import selin_boyun
selin_boyun.duzelt(sc, bpy.data.objects["ARM_selin"], "KAFA_Object_4", "KAFA_Object_5", 0, 300)
import konusma; konusma.brifing_agizlar(KOK + "Araclar/vanta_kit/sinematik_brifing_altyazi.json", KOK + "Assets/Vanta/Ses/Brifing/brifing_en.json")   # konuşanların çenesi
sc.frame_set(sc.frame_start)
sc.render.engine = "CYCLES"; sc.cycles.samples = ORNEK; sc.cycles.use_denoising = True; sc.cycles.device = "GPU"
sc.render.resolution_x = 1920; sc.render.resolution_y = 1080; sc.render.resolution_percentage = 100
sc.render.image_settings.media_type = "VIDEO"; sc.render.image_settings.file_format = "FFMPEG"; f_ = sc.render.ffmpeg
f_.format = "MPEG4"; f_.codec = "H264"; f_.constant_rate_factor = "NONE"; f_.video_bitrate = 40000; f_.maxrate = 60000; f_.buffersize = 16000; f_.audio_codec = "NONE"
sc.render.filepath = "//VANTA_brifing_1_1_"
for im in list(bpy.data.images):
    if im.source == "FILE" and not im.packed_file and not os.path.exists(bpy.path.abspath(im.filepath)): bpy.data.images.remove(im)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.file.pack_all(); bpy.ops.wm.save_as_mainfile(filepath=OUT, compress=True); print("@@KAYIT", OUT, sc.frame_start, sc.frame_end)
