# MediaPipe Face Landmarker ile ön görüntüde iris merkezleri ve göz köşeleri → json (goz_bul.py uygula için)
# python3 goz_isaret.py <goruntu.png> <model.task>
import sys, json, mediapipe as mp
from mediapipe.tasks import python as mpt
from mediapipe.tasks.python import vision
img_yol, model = sys.argv[1], sys.argv[2]
det = vision.FaceLandmarker.create_from_options(vision.FaceLandmarkerOptions(base_options=mpt.BaseOptions(model_asset_path=model), num_faces=1))
r = det.detect(mp.Image.create_from_file(img_yol))
I = json.load(open(img_yol + ".json"))
if not r.face_landmarks: I["bulundu"] = False
else:
    L = r.face_landmarks[0]; p = lambda i: (L[i].x, L[i].y)
    I["bulundu"] = True
    I["gozler"] = [dict(iris=p(468), koseler=[p(33), p(133)]), dict(iris=p(473), koseler=[p(362), p(263)])]
json.dump(I, open(img_yol + ".json", "w")); print("bulundu" if I["bulundu"] else "YUZ YOK", img_yol)
