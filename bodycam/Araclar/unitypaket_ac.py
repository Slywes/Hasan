#!/usr/bin/env python3
"""Unity paketini (.unitypackage = tar.gz; her öğe <guid>/pathname + asset + asset.meta) projeye açar.
C# betikleri, DLL'ler ve asmdef'ler ATLANIR (başka Unity sürümleri için yazılmış betikler derlemeyi bozmasın).
Kullanım: unitypaket_ac.py <paket.unitypackage> <proje_kökü> [--atla-uzanti .cs,.dll]
"""
import sys, os, tarfile

ATLA = {'.cs', '.dll', '.asmdef', '.asmref', '.js', '.boo', '.rsp', '.pdb', '.so', '.bundle', '.jslib'}

def ac(paket, kok):
    import tempfile, shutil, subprocess
    gecici = tempfile.mkdtemp(prefix='upaket_', dir=os.environ.get('TMPDIR', '/tmp'))
    try:
        subprocess.run(['tar', '-xzf', paket, '-C', gecici], check=True)   # tek geçiş (rastgele erişim gz'de çok yavaş)
        yazilan = atlanan = 0
        for guid in os.listdir(gecici):
            d = os.path.join(gecici, guid); pn = os.path.join(d, 'pathname')
            if not os.path.isfile(pn): continue
            yol = open(pn, encoding='utf-8').read().splitlines()[0].strip()
            if not yol.startswith('Assets/') or '..' in yol: continue
            if os.path.splitext(yol)[1].lower() in ATLA: atlanan += 1; continue
            hedef = os.path.join(kok, yol)
            if os.path.isfile(os.path.join(d, 'asset')):
                os.makedirs(os.path.dirname(hedef), exist_ok=True); shutil.move(os.path.join(d, 'asset'), hedef); yazilan += 1
            else:
                os.makedirs(hedef, exist_ok=True)
            if os.path.isfile(os.path.join(d, 'asset.meta')): shutil.move(os.path.join(d, 'asset.meta'), hedef + '.meta')
        print(f"TAMAM {os.path.basename(paket)}: {yazilan} dosya, {atlanan} betik atlandı")
    finally:
        shutil.rmtree(gecici, ignore_errors=True)

if __name__ == '__main__':
    ac(sys.argv[1], sys.argv[2])
