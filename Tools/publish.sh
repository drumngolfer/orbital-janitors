#!/bin/bash
# Zips Builds/Windows and puts it on GitHub as a release for friends to download.
#   bash Tools/publish.sh "What's new"      (or a file with the text: bash Tools/publish.sh notes.md)
#   DRY=1 bash Tools/publish.sh x           only make the zip
cd "$(dirname "$0")/.." || exit 1
V=$(sed -n 's/.*const string Version = "\(.*\)".*/\1/p' Assets/Editor/PrototypeSetup.cs)
Z=Builds/OrbitalJanitors-demo-windows.zip
python - "$Z" <<'P' || exit 1
import sys, os, zipfile
src, out = "Builds/Windows", sys.argv[1]
with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as z:
    for d, dirs, files in os.walk(src):
        dirs[:] = [x for x in dirs if "DontShip" not in x and "DoNotShip" not in x]
        for f in files:
            if f.endswith((".log", ".pdb")): continue
            p = os.path.join(d, f); z.write(p, os.path.join("Orbital Janitors", os.path.relpath(p, src)))
print(out, round(os.path.getsize(out) / 1e6), "MB")
P
[ -n "$DRY" ] && exit 0
[ -f "$1" ] && N=(--notes-file "$1") || N=(--notes "$1")
T=$(ls Recordings/*/"To post"/OrbitalJanitors_Trailer.mp4 | sort -V | tail -1); A=("$Z") # the newest trailer, also when this version has none
[ -f "$T" ] && cp "$T" Builds/OrbitalJanitors_Trailer.mp4 && A+=(Builds/OrbitalJanitors_Trailer.mp4)
gh release create "v$V" "${A[@]}" --title "Orbital Janitors demo $V" "${N[@]}"
