#!/bin/bash
# Drives every available level with the autopilot and writes a results table.
cd "C:/Users/ASUS/Documents/Unity/MudRush"
Q=AgentScripts/qa.sh
OUT=Docs/QA/level_validation.md
mkdir -p Docs/QA Screenshots/Levels
ALL="forest_01 forest_02 forest_03 forest_04 forest_05 forest_06 forest_07 forest_08 forest_09 forest_10 desert_01 desert_02 desert_03 desert_04 desert_05 desert_06 desert_07 desert_08 desert_09 desert_10"
START=${1:-1}
if [ "$START" = "1" ]; then
  echo "| # | Level | Result | Time (s) | Target (s) | Coins | Respawns | Notes |" > $OUT
  echo "|---|-------|--------|----------|------------|-------|----------|-------|" >> $OUT
fi
attach() {
  for k in 1 2 3 4 5 6 7 8 9 10; do
    r=$($Q QaLevels.Autopilot true)
    case "$r" in AUTOPILOT*) return 0;; esac
    sleep 1
  done
  return 1
}
n=0
for id in $ALL; do
  n=$((n+1))
  if [ $n -lt $START ]; then continue; fi
  $Q QaLevels.Load $id >/dev/null
  sleep 4
  attach
  respawns=0; result="TIMEOUT"; last=""; stuck=0; prevx=0; shot=0
  for i in $(seq 1 60); do
    sleep 3
    p=$($Q QaLevels.Progress)
    case "$p" in *"level=$id"*) ;; *) attach; continue;; esac
    last="$p"
    x=$(echo "$p" | sed -n 's/.* x=\([-0-9.]*\)\/.*/\1/p')
    fin=$(echo "$p" | sed -n 's/.*finishX=\([-0-9.]*\).*/\1/p')
    if [ $shot -eq 0 ] && [ -n "$x" ] && [ "${x%.*}" -gt 40 ] 2>/dev/null; then
      $Q cap "Levels/$id" >/dev/null; shot=1
    fi
    if echo "$p" | grep -q "finished=True"; then result="PASS"; break; fi
    if echo "$p" | grep -q "ui:CrashScreen"; then
      respawns=$((respawns+1))
      if [ $respawns -gt 12 ]; then result="FAIL(crashes)"; break; fi
      $Q QaLevels.Respawn >/dev/null
      sleep 2
      attach
      continue
    fi
    # stuck detection: same x for 5 polls
    if [ "$x" = "$prevx" ]; then stuck=$((stuck+1)); else stuck=0; fi
    prevx="$x"
    if [ $stuck -ge 6 ]; then
      respawns=$((respawns+1))
      $Q QaLevels.Respawn >/dev/null; stuck=0; sleep 2
      attach
      if [ $respawns -gt 12 ]; then result="FAIL(stuck)"; break; fi
    fi
  done
  t=$(echo "$last" | sed -n 's/.* t=\([-0-9.]*\).*/\1/p')
  coins=$(echo "$last" | sed -n 's/.* coins=\([0-9\/]*\).*/\1/p')
  target=$($Q QaLevels.Target)
  echo "| $n | $id | $result | $t | $target | $coins | $respawns | x=$x |" >> $OUT
  echo "$n $id $result t=$t target=$target coins=$coins respawns=$respawns"
done
echo DONE
