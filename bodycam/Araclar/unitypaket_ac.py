#!/usr/bin/env python3
"""Unity paketini (.unitypackage = tar.gz; her öğe <guid>/pathname + asset + asset.meta) projeye açar.
C# betikleri, DLL'ler ve asmdef'ler ATLANIR (başka Unity sürümleri için yazılmış betikler derlemeyi bozmasın).
Kullanım: unitypaket_ac.py <paket.unitypackage> <proje_kökü> [--atla-uzanti .cs,.dll]
"""
import sys, os, tarfile

ATLA = {'.cs', '.dll', '.asmdef', '.asmref', '.js', '.boo', '.rsp', '.pdb', '.so', '.bundle', '.jslib'}

def ac(paket, kok):
    ogeler = {}
    with tarfile.open(paket, 'r:gz') as t:
        for u in t.getmembers():
            if not u.isfile(): continue
            parca = u.name.lstrip('./').split('/')
            if len(parca) != 2: continue
            guid, ad = parca
            ogeler.setdefault(guid, {})[ad] = u
        yazilan = atlanan = 0
        for guid, d in ogeler.items():
            if 'pathname' not in d: continue
            yol = t.extractfile(d['pathname']).read().decode('utf-8').splitlines()[0].strip()
            if not yol.startswith('Assets/') or '..' in yol: continue
            uz = os.path.splitext(yol)[1].lower()
            if uz in ATLA: atlanan += 1; continue
            hedef = os.path.join(kok, yol)
            if 'asset' in d:
                os.makedirs(os.path.dirname(hedef), exist_ok=True)
                with open(hedef, 'wb') as f: f.write(t.extractfile(d['asset']).read())
                yazilan += 1
            else:
                os.makedirs(hedef, exist_ok=True)
            if 'asset.meta' in d:
                with open(hedef + '.meta', 'wb') as f: f.write(t.extractfile(d['asset.meta']).read())
    print(f"TAMAM {os.path.basename(paket)}: {yazilan} dosya, {atlanan} betik atlandı")

if __name__ == '__main__':
    ac(sys.argv[1], sys.argv[2])
