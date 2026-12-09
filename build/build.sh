#!/usr/bin/env bash
# Mesen 简体中文版 —— 一键构建脚本（Windows + Git Bash）
# 依赖：.NET SDK 10+、VS2022 BuildTools(MSVC)、7-Zip(7z.exe)、git、curl
# 详细说明见 ../SPEC.md 第 5 节
set -euo pipefail

UPSTREAM="https://github.com/SourMesen/Mesen2"       # 2.1.1 基线
PATCH="$(cd "$(dirname "$0")/.." && pwd)/patches/0001-feat-add-Simplified-Chinese-localization-with-langua.patch"
OFFICIAL_211_ZIP="${OFFICIAL_211_ZIP:-D:/下载/Mesen_2.1.1_Windows}"  # MesenCore.dll 来源
OUT="$(pwd)/dist"

echo "[1/6] 获取上游源码"
curl -L "https://gh-proxy.com/https://codeload.github.com/SourMesen/Mesen2/tar.gz/refs/heads/master" -o src.tar.gz
tar -xzf src.tar.gz && mv Mesen2-master src && cd src
git init -b main -q && git add -A && git commit -qm baseline

echo "[2/6] 应用中文补丁"
git apply "$PATCH"

echo "[3/6] 编译 C# 界面（self-contained, 非 AOT）"
export PATH="$HOME/.dotnet:$PATH"
dotnet publish UI/UI.csproj -c Release -r win-x64 \
  -p:SelfContained=true -p:PublishAot=false \
  -o "$OUT/Mesen"

echo "[4/6] 复制官方 2.1.1 核心库"
cp "$OFFICIAL_211_ZIP/MesenCore.dll"      "$OUT/Mesen/"
cp "$OFFICIAL_211_ZIP/MesenNesDB.txt"     "$OUT/Mesen/"
cp "$OFFICIAL_211_ZIP/libSkiaSharp.dll"   "$OUT/Mesen/"
cp "$OFFICIAL_211_ZIP/libHarfBuzzSharp.dll" "$OUT/Mesen/"

echo "[5/6] 写入预设配置（中文 / 关更新 / Alt+Enter 全屏）"
python3 - "$OUT/Mesen/settings.json" << 'PY'
import json, sys, os
p = sys.argv[1]
cfg = json.load(open(p, encoding='utf-8-sig')) if os.path.exists(p) else {}
cfg.setdefault('Version', '2.1.1')
cfg.setdefault('Preferences', {})
cfg['Preferences']['Language'] = 'Chinese'
cfg['Preferences']['AutomaticallyCheckForUpdates'] = False
for sc in cfg.get('ShortcutKeys', []):
    if sc.get('Shortcut') == 'ToggleFullscreen':
        sc['KeyCombination'] = {'Key1': 120, 'Key2': 6, 'Key3': 0}
        sc['KeyCombination2'] = {'Key1': 0, 'Key2': 0, 'Key3': 0}
json.dump(cfg, open(p, 'w', encoding='utf-8'), indent=2, ensure_ascii=False)
print('settings.json 已写入', p)
PY

echo "[6/6] 打包单文件启动器"
cd "$OUT" && 7z a -t7z -mx=7 mesen-archive.7z "./Mesen/*" "-xr!*.pdb"
cp mesen-archive.7z "$(dirname "$0")/../launcher/"
curl -L "https://www.7-zip.org/a/7zr.exe" -o "$(dirname "$0")/../launcher/7zr.exe"
cd "$(dirname "$0")/../launcher"
dotnet publish Launcher.csproj -c Release -r win-x64 -o "$OUT"
mv "$OUT/MesenLauncher.exe" "$OUT/Mesen-中文版.exe"

echo "完成 → $OUT/Mesen-中文版.exe"
