# Tests

Automated QA for MUD RIDER is driven from outside the Editor through the `com.unity.pipeline` CLI so it can run
headless in batch mode (see `AgentScripts/`):

| Script | Purpose |
|--------|---------|
| `AgentScripts/compile_check.py` | Offline Roslyn compile of the runtime and editor assemblies (fails fast before the Editor is launched) |
| `AgentScripts/QaHelpers.cs` | Play Mode helpers: click any button by name, hold touch controls, read bike/level state, load a level, attach the autopilot |
| `AgentScripts/qa.sh` | Shell wrapper around the helpers (`qa.sh Click PlayButton`, `qa.sh QaLevels.Progress`, `qa.sh cap name`) |
| `AgentScripts/validate_levels.sh` | Drives all 20 playable levels with `AutoPilotInput` and writes `Docs/QA/level_validation.md` |

`Assets/Scripts/Utilities/AutoPilotInput.cs` is the scripted rider used by the validator (it implements
`IBikeInput`, so it exercises the real physics and crash/respawn/finish flow).

The `EditMode` and `PlayMode` folders are reserved for Unity Test Framework tests (package already in the
manifest). They are empty in v1.0 because the game code lives in the predefined `Assembly-CSharp`; moving it to an
assembly definition is the prerequisite for NUnit tests and is listed as a follow-up in the final report.
