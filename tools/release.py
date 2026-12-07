"""Bereitet eine Veröffentlichung für das eigene Dalamud-Repository vor.

    python tools/release.py            # aktuelle Version
    python tools/release.py 0.1.1.0    # Versionsnummer erhöhen und bauen

Baut das Release-Paket, legt es unter dist/latest.zip ab und schreibt repo.json.
Veröffentlicht ist es erst nach "git commit" und "git push".
Dalamud bietet Nutzern ein Update nur an, wenn die Versionsnummer gestiegen ist.
"""

import json
import re
import shutil
import subprocess
import sys
import time
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
PROJECT = ROOT / "RpCompanion" / "RpCompanion.csproj"

REPOSITORY = "https://github.com/Colvar91/RpCompanion"
RAW = "https://raw.githubusercontent.com/Colvar91/RpCompanion/master"


def main():
    if len(sys.argv) > 1:
        set_version(sys.argv[1])

    subprocess.run(["dotnet", "build", str(PROJECT), "-c", "Release", "--nologo"], check=True)

    output = ROOT / "RpCompanion" / "bin" / "Release" / "RpCompanion"
    manifest = json.loads((output / "RpCompanion.json").read_text(encoding="utf-8-sig"))

    (ROOT / "dist").mkdir(exist_ok=True)
    shutil.copyfile(output / "latest.zip", ROOT / "dist" / "latest.zip")

    download = f"{RAW}/dist/latest.zip"
    entry = {
        **manifest,
        "RepoUrl": REPOSITORY,
        "IconUrl": f"{RAW}/RpCompanion/images/icon.png",
        "DownloadLinkInstall": download,
        "DownloadLinkUpdate": download,
        "DownloadLinkTesting": download,
        "LastUpdate": int(time.time()),
        "DownloadCount": 0,
        "IsHide": False,
        "IsTestingExclusive": False,
    }
    (ROOT / "repo.json").write_text(
        json.dumps([entry], indent=2, ensure_ascii=False) + "\n", encoding="utf-8")

    print(f"\nVersion {entry['AssemblyVersion']} vorbereitet (dist/latest.zip und repo.json).")
    print("Zum Veröffentlichen: git add -A, git commit, git push")


def set_version(version):
    if not re.fullmatch(r"\d+\.\d+\.\d+\.\d+", version):
        sys.exit("Versionsnummer bitte vierteilig angeben, z. B. 0.1.1.0")

    text = PROJECT.read_text(encoding="utf-8")
    text, count = re.subn(r"<Version>[^<]*</Version>", f"<Version>{version}</Version>", text)
    if count != 1:
        sys.exit("<Version> in der Projektdatei nicht gefunden.")
    PROJECT.write_text(text, encoding="utf-8")


if __name__ == "__main__":
    main()
