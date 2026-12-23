#!/bin/bash
# Play the real game by typing, together with others (see Assets/Scripts/Dev/AgentPlayer.cs).
#   bash Tools/play.sh N "command; command"    do these things as player N, and print what happened
#   bash Tools/play.sh N                       keep waiting for the last thing to finish
D=${AGENTS:-E:/ClaudeCode/orbital-janitors-test/Logs/agents}/$1
[ -f "$D/ready.txt" ] || { echo "player $1 isn't in the game"; exit 1; }
if [ -n "$2" ]; then
    id=$(date +%s%N)
    printf '%s\n%s\n' "$id" "$(printf '%s' "$2" | tr '\n' ';')" > "$D/in.tmp"
    echo "$id" > "$D/last.txt"
    mv "$D/in.tmp" "$D/in.txt"
fi
id=$(cat "$D/last.txt")
for _ in $(seq 1 1080); do
    [ -f "$D/out-$id.txt" ] && { cat "$D/out-$id.txt"; exit 0; }
    sleep 0.5
done
echo "Still going. Run this again without a command to keep waiting."
