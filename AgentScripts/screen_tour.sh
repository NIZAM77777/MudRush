#!/usr/bin/env bash
# Drives every UI screen in Play Mode and captures screenshots into Screenshots/Tour/.
# Usage: AgentScripts/screen_tour.sh menus|gameplay
cd "C:/Users/ASUS/Documents/Unity/MudRush" || exit 1
Q=AgentScripts/qa.sh
mkdir -p Screenshots/Tour
shot() { sleep ${2:-1.2}; $Q cap "Tour/$1" >/dev/null; echo "shot $1"; }
click() { r=$($Q Click "$1"); echo "click $1 -> $r"; sleep ${2:-1.0}; }
part=${1:-menus}
if [ "$part" = "menus" ]; then
  $Q Status | tail -1
  click MainMenuButton 2.5
  $Q Status | tail -1
  shot 10_mainmenu
  click DailyRewardButton; shot 11_dailyreward
  click ClaimButton; click CloseButton 0.5
  click SettingsButton; shot 12_settings
  click QualityHigh 0.3; click MusicToggle 0.3; click MusicToggle 0.3; click CloseButton
  $Q GiveCoins 20000 | tail -1
  click GarageButton 2.5; shot 13_garage
  click NextBike 1.5; shot 14_garage_bike2
  click BuyButton 1.5; shot 15_garage_buy
  click NextBike 1.5; click BuyButton 1.5; shot 16_garage_bike3
  click PrevBike 1.0; click PrevBike 1.0
  r=$($Q ClickNth ActionButton 0); echo "upgrade -> $r"; sleep 1; shot 17_garage_upgrade
  click BackButton 2.5; shot 18_mainmenu_after
  click PlayButton 2.5; shot 19_worldselect
  r=$($Q ClickNth "WorldCard(Clone)" 0); echo "card -> $r"; sleep 2.5; shot 20_levelselect
  r=$($Q ClickNth "LevelTile(Clone)" 0); echo "tile -> $r"; sleep 5; shot 20b_gameplay_from_menu
  $Q Buttons | tail -3
elif [ "$part" = "gameplay" ]; then
  $Q QaLevels.Load forest_01 >/dev/null; sleep 5; shot 21_gameplay_countdown 0.2
  $Q Hold Throttle true >/dev/null; sleep 3; $Q QaLevels.Progress | tail -1
  $Q Hold LeanBack true >/dev/null; sleep 0.8; shot 22_wheelie 0.1; $Q Hold LeanBack false >/dev/null
  $Q Hold Throttle false >/dev/null; $Q Hold Brake true >/dev/null; sleep 1.5; $Q QaLevels.Progress | tail -1; $Q Hold Brake false >/dev/null
  click PauseButton 1.0; shot 23_pause
  click SettingsButton 1.0; shot 24_pause_settings; click CloseButton 0.5
  click ResumeButton 1.0; $Q Status | tail -1
  click PauseButton 0.8; click RestartButton 4.0; $Q QaLevels.Progress | tail -1
  # Crash: ride straight into the spiky rock of Boulder Field.
  $Q QaLevels.Load forest_09 >/dev/null; sleep 5; $Q Hold Throttle true >/dev/null
  for i in 1 2 3 4 5 6 7 8; do sleep 2; p=$($Q QaLevels.Progress | tail -1); case "$p" in *CrashScreen*) break;; esac; done
  echo "$p"; $Q Hold Throttle false >/dev/null; shot 25_crash 0.5
  click RespawnButton 2.0; $Q QaLevels.Progress | tail -1
  click PauseButton 0.8; click MainMenuButton 3.0; $Q Status | tail -1
  # Level complete with the autopilot, then the rewarded double-coins mock ad.
  $Q QaLevels.Load forest_01 >/dev/null; sleep 4; $Q QaLevels.Autopilot true >/dev/null
  for i in $(seq 1 20); do sleep 3; p=$($Q QaLevels.Progress | tail -1); case "$p" in *finished=True*) break;; esac; done
  echo "$p"; shot 26_levelcomplete 1.5
  click DoubleCoinsButton 1.0; shot 27_mock_ad
  sleep 4; shot 28_after_ad 0.5
  click NextButton 4.0; $Q QaLevels.Progress | tail -1; shot 29_next_level
fi
echo TOUR_DONE
