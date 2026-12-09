# MediaPipe Face Landmarker: hazirla.py ön çiziminde yüz noktaları (iris, köşeler, burun kökü, çene, yanaklar) + yanak rengi → <png>.json
# python3 yuz_isaret.py <goruntu.png> <face_landmarker.task>
import sys, json, numpy as np, mediapipe as mp
from PIL import Image
from mediapipe.tasks import python as mpt
from mediapipe.tasks.python import vision
img_yol, model = sys.argv[1], sys.argv[2]
det = vision.FaceLandmarker.create_from_options(vision.FaceLandmarkerOptions(base_options=mpt.BaseOptions(model_asset_path=model), num_faces=1))
r = det.detect(mp.Image.create_from_file(img_yol))
I = json.load(open(img_yol + ".json")); I["bulundu"] = bool(r.face_landmarks)
if r.face_landmarks:
    L = r.face_landmarks[0]; ADLAR = dict(iris_r=468, iris_l=473, kose_r_dis=33, kose_r_ic=133, kose_l_ic=362, kose_l_dis=263, burun_koku=168, burun_ucu=1, cene=152, alin=10, yan_r=234, yan_l=454, yanak_r=50, yanak_l=280, agiz=13)
    I["nokta"] = {k: (L[i].x, L[i].y) for k, i in ADLAR.items()}
    im = np.asarray(Image.open(img_yol).convert("RGB"), np.float32) / 255; H, W = im.shape[:2]
    def ornek(k):
        x, y = I["nokta"][k]; xi, yi = int(x * W), int(y * H); return im[yi - 6:yi + 6, xi - 6:xi + 6].reshape(-1, 3)
    I["yanak_rgb"] = np.median(np.vstack([ornek("yanak_r"), ornek("yanak_l")]), 0).tolist()
json.dump(I, open(img_yol + ".json", "w")); print("bulundu" if I["bulundu"] else "YUZ YOK", img_yol, I.get("yanak_rgb"))
