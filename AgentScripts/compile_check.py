"""Fast offline C# compile check for the MudRider Unity project.

Reuses the references and defines from the csproj files Unity generated, compiles
Assets/**/*.cs (runtime, excluding Editor folders) and then the Editor assembly
against the runtime output, using Unity's bundled Roslyn. No editor needed.

Usage: python -I AgentScripts/compile_check.py [--editor-only] [--runtime-only]
"""
import glob
import os
import re
import subprocess
import sys

PROJECT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
UNITY = r"C:\Program Files\Unity\Hub\Editor\6000.3.11f1\Editor"
DOTNET = os.path.join(UNITY, "Data", "NetCoreRuntime", "dotnet.exe")
CSC = os.path.join(UNITY, "Data", "DotNetSdkRoslyn", "csc.dll")
TEMP = os.path.join(PROJECT, "Temp", "CompileCheck")


def parse_csproj(path):
    text = open(path, encoding="utf-8").read()
    refs = re.findall(r"<HintPath>([^<]+)</HintPath>", text)
    defines = re.search(r"<DefineConstants>([^<]*)</DefineConstants>", text)
    defines = defines.group(1) if defines else ""
    lang = re.search(r"<LangVersion>([^<]*)</LangVersion>", text)
    lang = lang.group(1) if lang else "9.0"
    nowarn = re.search(r"<NoWarn>([^<]*)</NoWarn>", text)
    nowarn = nowarn.group(1) if nowarn else ""
    unsafe_ = "<AllowUnsafeBlocks>True" in text
    return refs, defines, lang, nowarn, unsafe_


def collect_sources(editor):
    files = []
    for f in glob.glob(os.path.join(PROJECT, "Assets", "**", "*.cs"), recursive=True):
        rel = os.path.relpath(f, PROJECT)
        parts = rel.replace("\\", "/").split("/")
        is_editor = "Editor" in parts[:-1]
        is_test = "Tests" in parts[:-1]
        if is_test:
            continue
        if editor == is_editor:
            files.append(f)
    return files


def run(name, csproj, editor, extra_refs):
    refs, defines, lang, nowarn, unsafe_ = parse_csproj(csproj)
    refs = [r for r in refs if os.path.exists(r)]
    sources = collect_sources(editor)
    if not sources:
        print(f"[{name}] no sources")
        return True, None
    os.makedirs(TEMP, exist_ok=True)
    out = os.path.join(TEMP, name + ".dll")
    rsp = os.path.join(TEMP, name + ".rsp")
    lines = [
        "/nostdlib+", "/noconfig", "/target:library", f"/out:{out}", f"/langversion:{lang}",
        "/nologo", "/warn:3", "/deterministic", "/debug-",
    ]
    if nowarn:
        lines.append("/nowarn:" + nowarn.replace(";", ","))
    if unsafe_:
        lines.append("/unsafe+")
    if defines:
        lines.append("/define:" + defines.strip(";"))
    for r in refs + extra_refs:
        lines.append(f'/reference:"{r}"')
    for s in sources:
        lines.append(f'"{s}"')
    with open(rsp, "w", encoding="utf-8") as fh:
        fh.write("\n".join(lines))
    proc = subprocess.run([DOTNET, "exec", CSC, "@" + rsp], capture_output=True, text=True)
    output = (proc.stdout or "") + (proc.stderr or "")
    errors = [l for l in output.splitlines() if ": error " in l]
    warnings = [l for l in output.splitlines() if ": warning " in l]
    print(f"[{name}] {len(sources)} files, exit {proc.returncode}, {len(errors)} errors, {len(warnings)} warnings")
    seen = set()
    for e in errors:
        key = e.strip()
        if key in seen:
            continue
        seen.add(key)
        print("  " + key.replace(PROJECT + os.sep, ""))
    if "--warnings" in sys.argv:
        for w in warnings[:60]:
            print("  " + w.strip().replace(PROJECT + os.sep, ""))
    return proc.returncode == 0, out


def main():
    ok_rt, rt_dll = True, None
    if "--editor-only" not in sys.argv:
        ok_rt, rt_dll = run("Assembly-CSharp", os.path.join(PROJECT, "Assembly-CSharp.csproj"), False, [])
    if "--runtime-only" not in sys.argv and ok_rt:
        extra = [rt_dll] if rt_dll else []
        ok_ed, _ = run("Assembly-CSharp-Editor", os.path.join(PROJECT, "Assembly-CSharp-Editor.csproj"), True, extra)
        ok_rt = ok_rt and ok_ed
    sys.exit(0 if ok_rt else 1)


if __name__ == "__main__":
    main()
