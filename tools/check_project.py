#!/usr/bin/env python3
"""Conferencia estrutural sem o editor Unity: arquivos, metas, GUIDs e chaves C#."""
import base64, json, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
errors = []

required = [
    "Packages/manifest.json",
    "ProjectSettings/ProjectVersion.txt",
    "ProjectSettings/ProjectSettings.asset",
    "ProjectSettings/EditorBuildSettings.asset",
    "Assets/Scenes/Main.unity",
    "Assets/Icons/AppIcon.png.b64.txt",
    "Assets/Editor/BuildScripts.cs",
    "README.md",
]
for rel in required:
    if not os.path.isfile(os.path.join(ROOT, rel)):
        errors.append(f"faltando: {rel}")

try:
    json.load(open(os.path.join(ROOT, "Packages/manifest.json")))
except Exception as e:
    errors.append(f"manifest.json invalido: {e}")

try:
    raw = base64.b64decode(
        open(os.path.join(ROOT, "Assets/Icons/AppIcon.png.b64.txt")).read())
    if not raw.startswith(b"\x89PNG"):
        errors.append("AppIcon.png.b64.txt nao decodifica para PNG")
except Exception as e:
    errors.append(f"AppIcon.png.b64.txt invalido: {e}")

guids = {}
for dirpath, dirs, files in os.walk(os.path.join(ROOT, "Assets")):
    for name in files:
        path = os.path.join(dirpath, name)
        rel = os.path.relpath(path, ROOT)
        if name.endswith(".meta"):
            m = re.search(r"guid: ([0-9a-f]{32})", open(path).read())
            if not m:
                errors.append(f"meta sem guid: {rel}")
            elif m.group(1) in guids:
                errors.append(f"guid duplicado: {rel} e {guids[m.group(1)]}")
            else:
                guids[m.group(1)] = rel
        elif not os.path.isfile(path + ".meta"):
            errors.append(f"sem .meta: {rel}")
        if name.endswith(".cs"):
            src = open(path, encoding="utf-8").read()
            stripped = re.sub(r'"(?:\\.|[^"\\])*"', '""', src)
            stripped = re.sub(r"//.*", "", stripped)
            for a, b in [("{", "}"), ("(", ")"), ("[", "]")]:
                if stripped.count(a) != stripped.count(b):
                    errors.append(f"chaves desbalanceadas {a}{b}: {rel}")

scene = open(os.path.join(ROOT, "Assets/Scenes/Main.unity")).read()
for guid in re.findall(r"guid: ([0-9a-f]{32})", scene):
    if guid not in guids:
        errors.append(f"cena referencia guid inexistente: {guid}")

if errors:
    print("PROBLEMAS:")
    for e in errors:
        print(" -", e)
    sys.exit(1)
print(f"OK: estrutura, {len(guids)} GUIDs unicos, cena e sintaxe basica conferidos.")
