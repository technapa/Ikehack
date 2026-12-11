"""Prépare le dossier Voice/ (voix française neuronale, hors ligne) à partir des publications officielles
de sherpa-onnx. Les fichiers sont trop lourds pour le dépôt : ce script les télécharge, vérifie leur
empreinte SHA-256, puis ne garde que le nécessaire (moteur TTS, voix siwis, données espeak-ng françaises).

Usage : python tools/fetch_voice.py [--cache DOSSIER_DES_ARCHIVES]
Sans --cache, les archives sont téléchargées depuis GitHub dans downloads/ (ignoré par git).
"""
import hashlib, io, shutil, sys, tarfile, urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
DEST = ROOT / "Voice"

ENGINE = {
    "name": "sherpa-onnx-v1.13.8-win-x64-shared-MT-Release.tar.bz2",
    "url": "https://github.com/k2-fsa/sherpa-onnx/releases/download/v1.13.8/sherpa-onnx-v1.13.8-win-x64-shared-MT-Release.tar.bz2",
    "sha256": "6dffdc715a4465b989446a6105265d2cb345e7101591a17d35534b6758f6e8df",
}
VOICE = {
    "name": "vits-piper-fr_FR-siwis-medium.tar.bz2",
    "url": "https://github.com/k2-fsa/sherpa-onnx/releases/download/tts-models/vits-piper-fr_FR-siwis-medium.tar.bz2",
    "sha256": "375909aa30842b3a4efa10b1beb1d761af792960ae6873b4d53889f96c66195b",
}

ENGINE_FILES = ["sherpa-onnx-offline-tts.exe", "onnxruntime.dll", "onnxruntime_providers_shared.dll"]
VOICE_FILES = ["fr_FR-siwis-medium.onnx", "tokens.txt", "MODEL_CARD"]
# Données espeak-ng utiles au français : tout sauf les dictionnaires des autres langues.
KEEP_DICTS = {"fr_dict"}


def fetch(spec, cache):
    path = (cache or ROOT / "downloads") / spec["name"]
    if not path.exists():
        path.parent.mkdir(parents=True, exist_ok=True)
        print("téléchargement", spec["url"])
        with urllib.request.urlopen(spec["url"], timeout=600) as r, open(path, "wb") as f:
            shutil.copyfileobj(r, f)
    digest = hashlib.sha256(path.read_bytes()).hexdigest()
    if digest != spec["sha256"]:
        sys.exit(f"empreinte inattendue pour {path.name} : {digest}")
    return path


def safe_target(base, name):
    target = (base / name).resolve()
    if not str(target).startswith(str(base.resolve())):
        sys.exit(f"chemin refusé dans l'archive : {name}")
    return target


def main():
    cache = Path(sys.argv[sys.argv.index("--cache") + 1]) if "--cache" in sys.argv else None
    engine, voice = fetch(ENGINE, cache), fetch(VOICE, cache)
    if DEST.exists():
        shutil.rmtree(DEST)
    (DEST / "siwis" / "espeak-ng-data").mkdir(parents=True)

    with tarfile.open(engine, "r:bz2") as t:
        for m in t.getmembers():
            parts = Path(m.name).parts
            if m.isfile() and len(parts) == 3 and parts[1] == "bin" and parts[2] in ENGINE_FILES:
                safe_target(DEST, parts[2]).write_bytes(t.extractfile(m).read())

    with tarfile.open(voice, "r:bz2") as t:
        for m in t.getmembers():
            if not m.isfile():
                continue
            parts = Path(m.name).parts[1:]  # retire vits-piper-fr_FR-siwis-medium/
            if len(parts) == 1 and parts[0] in VOICE_FILES:
                safe_target(DEST / "siwis", parts[0]).write_bytes(t.extractfile(m).read())
            elif parts and parts[0] == "espeak-ng-data":
                if parts[-1].endswith("_dict") and len(parts) == 2 and parts[1] not in KEEP_DICTS:
                    continue
                target = safe_target(DEST / "siwis", Path(*parts))
                target.parent.mkdir(parents=True, exist_ok=True)
                target.write_bytes(t.extractfile(m).read())

    missing = [f for f in ENGINE_FILES if not (DEST / f).exists()] + \
              [f for f in VOICE_FILES if not (DEST / "siwis" / f).exists()]
    if missing:
        sys.exit(f"fichiers manquants : {missing}")
    size = sum(p.stat().st_size for p in DEST.rglob("*") if p.is_file())
    print(f"Voice/ prêt : {size / 1e6:.1f} Mo")


if __name__ == "__main__":
    main()
