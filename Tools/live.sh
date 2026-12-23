#!/bin/bash
# Live view helper. The real project (this folder) can stay open in the Unity editor;
# builds and tests run in a second copy, because Unity won't open one project twice.
#
#   bash Tools/live.sh push "What changed" ["x y z x y z"]   show the current files in the open editor
#                                            (optional: camera position, then the point to look at)
#   bash Tools/live.sh sync                  copy this project's files to the test copy (one way)
#   bash Tools/live.sh build                 sync, rebuild the scene and the Windows game in the test copy
#   bash Tools/live.sh release               copy the finished game back to Builds/Windows here
LIVE="E:/ClaudeCode/orbital-janitors"
TEST="E:/ClaudeCode/orbital-janitors-test"
UNITY="/c/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Unity.exe"
export MSYS_NO_PATHCONV=1

mirror() { # from, to: robocopy exit codes 0-7 are fine
    robocopy "$1" "$2" /MIR /NJH /NJS /NDL /NFL /NP /R:3 /W:1 > /dev/null
    local code=$?
    [ $code -lt 8 ] || { echo "copy failed ($code): $1"; exit 1; }
}

sync() {
    for d in Assets Packages ProjectSettings; do mirror "$LIVE/$d" "$TEST/$d"; done
    mkdir -p "$TEST/Logs"
    echo "synced to $TEST"
}

case "$1" in
push)
    rm -f "$LIVE/Logs/live-status.txt"
    printf '%s\n%s' "${2:-Updated}" "$3" > "$LIVE/Logs/live-request.tmp"
    mv "$LIVE/Logs/live-request.tmp" "$LIVE/Logs/live-request.txt"
    for _ in $(seq 1 90); do
        s=$(cat "$LIVE/Logs/live-status.txt" 2>/dev/null)
        case "$s" in
            done*) echo "$s"; exit 0 ;;
            failed*) echo "$s"; exit 1 ;;
            holding*) echo "$s"; exit 0 ;; # it goes in by itself later
        esac
        sleep 1
    done
    echo "no answer from the editor (closed, busy, or Live Updates switched off). Last status: ${s:-none}"
    exit 2 ;;
sync) sync ;;
build)
    sync
    cd "$TEST" || exit 1
    for m in Build BuildWindows; do
        "$UNITY" -batchmode -quit -projectPath "$TEST" -executeMethod OrbitalJanitors.EditorTools.PrototypeSetup.$m -logFile "Logs/batch-$m.log"
        code=$?
        echo "$m exit $code"
        grep -nE "error CS|[Ss]hader error|\[Setup\]|\[Build\]|Exception:" "Logs/batch-$m.log" | sort -u -t: -k2 | head -30
        [ $code -eq 0 ] || exit $code
    done ;;
release) mirror "$TEST/Builds/Windows" "$LIVE/Builds/Windows"; echo "game updated in $LIVE/Builds/Windows" ;;
*) sed -n '2,10p' "$0"; exit 1 ;;
esac
