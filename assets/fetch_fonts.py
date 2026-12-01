"""Downloads the fonts at build time (they are not stored in the repository).

Lilita One (titles), Nunito (body text) and Jersey 10 (Nigel's speech bubble), all SIL Open Font License 1.1,
from the Google Fonts repository. The files are pinned to one commit and checked with SHA-256.
Nunito comes as a variable font; WPF reads only its default weight, so the build cuts fixed weights
(Regular, SemiBold, Bold) out of it with fontTools. The license texts are built into the program.
"""
import hashlib
import io
import os
import urllib.request

COMMIT = "5026800714d07231937d92eb4cceabf06e05d74e"
BASE = f"https://raw.githubusercontent.com/google/fonts/{COMMIT}/ofl/"
FILES = {
    "LilitaOne-Regular.ttf": "lilitaone/LilitaOne-Regular.ttf",
    "LilitaOne-OFL.txt": "lilitaone/OFL.txt",
    "Jersey10-Regular.ttf": "jersey10/Jersey10-Regular.ttf",
    "Jersey10-OFL.txt": "jersey10/OFL.txt",
    "Nunito-Variable.ttf": "nunito/Nunito%5Bwght%5D.ttf",
    "Nunito-OFL.txt": "nunito/OFL.txt",
}
SHA256 = {}  # filled from fonts.sha256 (one "<hash>  <name>" line per file)
NUNITO_WEIGHTS = {"Regular": 400, "SemiBold": 600, "Bold": 700}
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "fonts")


def _sha256(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def _load_hashes() -> None:
    with open(os.path.join(HERE, "fonts.sha256"), encoding="utf-8") as f:
        for line in f:
            if line.strip():
                digest, name = line.split()
                SHA256[name] = digest


def _download(name: str, remote: str) -> bytes:
    path = os.path.join(OUT, name)
    if os.path.exists(path):
        with open(path, "rb") as f:
            data = f.read()
        if _sha256(data) == SHA256.get(name):
            return data
    with urllib.request.urlopen(BASE + remote, timeout=60) as response:
        data = response.read()
    if _sha256(data) != SHA256.get(name):
        raise SystemExit(f"{name}: checksum does not match. Build stopped.")
    with open(path, "wb") as f:
        f.write(data)
    return data


def _nunito_instances(variable: bytes) -> None:
    from fontTools.ttLib import TTFont
    from fontTools.varLib.instancer import instantiateVariableFont

    for style, weight in NUNITO_WEIGHTS.items():
        path = os.path.join(OUT, f"Nunito-{style}.ttf")
        if os.path.exists(path):
            continue
        font = instantiateVariableFont(TTFont(io.BytesIO(variable)), {"wght": weight}, updateFontNames=True)
        # WPF groups fonts by family name: keep one family "Nunito" with real weights.
        name = font["name"]
        for record in list(name.names):
            if record.nameID in (1, 16):
                name.setName("Nunito", record.nameID, record.platformID, record.platEncID, record.langID)
            elif record.nameID in (2, 17):
                name.setName("Regular" if style == "Regular" else style, record.nameID, record.platformID, record.platEncID, record.langID)
        font["OS/2"].usWeightClass = weight
        font.save(path)


def fetch() -> None:
    os.makedirs(OUT, exist_ok=True)
    _load_hashes()
    data = {name: _download(name, remote) for name, remote in FILES.items()}
    _nunito_instances(data["Nunito-Variable.ttf"])


if __name__ == "__main__":
    fetch()
