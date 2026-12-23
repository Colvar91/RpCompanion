"""Bereitet eine Veröffentlichung für das eigene Dalamud-Repository vor.

    python tools/release.py                      # aktuelle Version
    python tools/release.py 0.1.1.0              # Versionsnummer erhöhen und bauen
    python tools/release.py --testing            # aktuelle Version nur als Beta
    python tools/release.py --testing 0.1.1.0

Baut das Release-Paket, legt es unter dist/latest.zip ab und schreibt repo.json.
Eine Beta landet stattdessen in dist/testing.zip; die stabile Version bleibt, wie sie
ist, und nur wer in Dalamud Testversionen bezieht, bekommt die Beta. Die nächste stabile
Version beendet die Beta.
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
    arguments = sys.argv[1:]
    testing = "--testing" in arguments
    arguments = [argument for argument in arguments if argument != "--testing"]
    if arguments:
        set_version(arguments[0])

    subprocess.run(["dotnet", "build", str(PROJECT), "-c", "Release", "--nologo"], check=True)

    output = ROOT / "RpCompanion" / "bin" / "Release" / "RpCompanion"
    manifest = json.loads((output / "RpCompanion.json").read_text(encoding="utf-8-sig"))

    # Nach der Installation kennt Dalamud nur noch das Manifest im Paket, nicht mehr repo.json.
    if not manifest.get("IconUrl"):
        sys.exit("In RpCompanion.json fehlt IconUrl, installiert hätte das Plugin kein Logo.")

    (ROOT / "dist").mkdir(exist_ok=True)
    if testing:
        release_testing(output, manifest)
        return

    shutil.copyfile(output / "latest.zip", ROOT / "dist" / "latest.zip")

    # Die stabile Version holt jede Beta ein.
    (ROOT / "dist" / "testing.zip").unlink(missing_ok=True)

    download = f"{RAW}/dist/latest.zip"
    entry = {
        **manifest,
        "RepoUrl": REPOSITORY,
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


def release_testing(output, manifest):
    """Trägt die gebaute Version als Beta neben der stabilen ein."""
    entry = json.loads((ROOT / "repo.json").read_text(encoding="utf-8"))[0]
    version = manifest["AssemblyVersion"]
    if parse(version) <= parse(entry["AssemblyVersion"]):
        sys.exit(f"Die Beta {version} muss neuer sein als die stabile {entry['AssemblyVersion']}.")

    shutil.copyfile(output / "latest.zip", ROOT / "dist" / "testing.zip")
    entry.update({
        "TestingAssemblyVersion": version,
        # Ohne passende Stufe bietet Dalamud die Beta nicht an.
        "TestingDalamudApiLevel": manifest["DalamudApiLevel"],
        "DownloadLinkTesting": f"{RAW}/dist/testing.zip",
        "LastUpdate": int(time.time()),
    })
    (ROOT / "repo.json").write_text(
        json.dumps([entry], indent=2, ensure_ascii=False) + "\n", encoding="utf-8")

    print(f"\nBeta {version} vorbereitet (dist/testing.zip und repo.json), stabil bleibt {entry['AssemblyVersion']}.")
    print("Zum Veröffentlichen: git add -A, git commit, git push")


def parse(version):
    return tuple(int(part) for part in version.split("."))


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
