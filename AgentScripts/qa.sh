#!/bin/bash
# usage: qa.sh Click PlayButton | qa.sh Status | qa.sh cap name | qa.sh Hold Throttle true
cd "C:/Users/ASUS/Documents/Unity/MudRush"
if [ "$1" = "cap" ]; then
  unity command capture game_view --output-path "Screenshots/$2.png" --width 1920 --height 1080 --caller plugin --skill unity-pipeline --format json 2>&1 | grep -o '"savedPath":"[^"]*"\|warning.*' | head -2
  exit 0
fi
entry="$1"; case "$entry" in *.*) ;; *) entry="QaHelpers.$entry";; esac; shift
if [ $# -gt 0 ]; then
  args="["; sep=""
  for a in "$@"; do
    if [ "$a" = "true" ] || [ "$a" = "false" ]; then args="$args$sep$a"; elif [[ "$a" =~ ^-?[0-9]+$ ]]; then args="$args$sep$a"; else args="$args$sep\"$a\""; fi
    sep=","
  done
  args="$args]"
  unity command script run --file AgentScripts/QaHelpers.cs --entry "$entry" --args "$args" --timeout 120 --caller plugin --skill unity-pipeline --format json 2>&1 | python -I -c "import sys,json; d=json.load(sys.stdin); print(d.get('result') if d.get('result') is not None else d.get('diagnostics'))"
else
  unity command script run --file AgentScripts/QaHelpers.cs --entry "$entry" --timeout 120 --caller plugin --skill unity-pipeline --format json 2>&1 | python -I -c "import sys,json; d=json.load(sys.stdin); print(d.get('result') if d.get('result') is not None else d.get('diagnostics'))"
fi
