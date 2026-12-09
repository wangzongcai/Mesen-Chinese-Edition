# Mesen 简体中文版 — 项目规范（SPEC）

> 版本：1.0 ｜ 日期：2026-12-09 ｜ 状态：已交付
> 上游：SourMesen/Mesen2 @ 2.1.1 ｜ 中文资源：sollyu/MesenCE ｜ 许可证：GPL-3.0

---

## 1. 项目目标

为 Mesen 模拟器（多机种：FC/NES、SFC/SNES、GB/GBC/GBA、PCE、SMS/GG、WS 等）提供**简体中文界面**版本，并以**单个 EXE** 形态交付，满足：

1. 界面全中文（含菜单、设置、快捷键、调试器文档）
2. 界面与核心引擎**版本完全一致**（避免混搭导致的交互异常）
3. 配置**持久化**在 EXE 同级目录（便携模式），设置永不丢失
4. 双击即用，无外部运行时依赖，可整体拷贝到其他电脑

## 2. 为什么选择 2.1.1 作为基线

| 候选方案 | 结论 | 原因 |
|---|---|---|
| 官方 MesenCE 2.2.x | ❌ 不可行 | Release 是 NativeAOT 单文件（70MB Mesen.exe），C++ 核心 `MesenCore.dll` 被静态链接，**无法单独提取** |
| 混搭：2.2.1 UI + 2.1.1 Core | ❌ 交互异常 | 实测菜单无响应、加载 ROM 报 `invalid stoi argument`（界面/核心 P/Invoke 参数错位） |
| **2.1.1 UI + 2.1.1 Core** | ✅ 采用 | 版本一致；2.1.1 归档源码可获取；核心 DLL 可从官方 2.1.1 Release 提取 |

中文资源覆盖率：sollyu 中文包对 2.1.1 界面 ID 覆盖 **98.7%**（2366/2398），32 个缺失 ID 显示英文占位符，不影响使用。

## 3. 系统架构

```
┌─────────────────────────────────────────────────┐
│  Mesen-中文版.exe（启动器，.NET 10 NativeAOT）      │
│  - 内嵌 39MB 7z 归档（整个程序 + 预设配置）           │
│  - 首次运行：解压到 EXE 旁 Mesen\ 目录               │
│  - 后续运行：检测 Mesen\Mesen.exe 存在则直接启动      │
│  - 启动前把 4 个原生依赖复制到 Documents\Mesen2      │
└──────────────────┬──────────────────────────────┘
                   ▼
┌─────────────────────────────────────────────────┐
│  Mesen\（程序本体，247 文件）                        │
│  ├─ Mesen.exe（175K，.NET apphost）                │
│  ├─ Mesen.dll（11M，C# UI，含中文资源）              │
│  ├─ MesenCore.dll（6.9M，C++ 核心，取自官方 2.1.1） │
│  ├─ libSkiaSharp.dll / libHarfBuzzSharp.dll        │
│  └─ settings.json（内置预设配置 → 触发便携模式）      │
└──────────────────┬──────────────────────────────┘
                   ▼
┌─────────────────────────────────────────────────┐
│  Documents\Mesen2\（用户数据，含核心依赖副本）         │
│  存档 / 即时存档 / 截图 / 金手指 等                   │
└─────────────────────────────────────────────────┘
```

**关键技术事实**

- `MesenCore.dll`（P/Invoke 目标）从 **exe 同目录**加载；`libSkiaSharp.dll` 等部分依赖从 **Documents\Mesen2** 加载。两处都要放。
- 2.1.1 便携判定：`ConfigManager.HomeFolder` 检查 **exe 目录是否存在 settings.json** → 存在即便携模式，配置写入 exe 目录；不存在则用 `Documents\Mesen2`。
- 配置只在**正常退出**时写盘；打包时把预设 settings.json 内置进归档，从根本上绕开"关闭时保存失败"的风险。

## 4. 修改清单（对上游 2.1.1 的全部改动）

全部改动见 `patches/0001-*.patch`，共 6 文件 +3855 行：

| # | 文件 | 改动 |
|---|---|---|
| 1 | `UI/Localization/ResourceHelper.cs` | 整体替换为 sollyu 版：按 `Preferences.Language` 加载 zh-CN 或 en 资源流 |
| 2 | `UI/Localization/resources.zh-CN.xml` | 新增：sollyu 中文包（约 14,000 字），并**删除 10 个 2.1.1 不存在的枚举** |
| 3 | `UI/Config/PreferencesConfig.cs` | 新增 `MesenLanguage` 枚举（English/Chinese）；`Preferences` 增加 `Language` 属性 |
| 4 | `UI/Views/PreferencesConfigView.axaml` | General 页新增「语言」下拉框（EnumComboBox 绑定 Config.Language）+ 重启提示 |
| 5 | `UI/UI.csproj` | 中文 XML 声明为 EmbeddedResource（资源名 `Mesen.Localization.resources.zh-CN.xml`） |
| 6 | `UI/Localization/resources.en.xml` | 补 `lblLanguage` 控件标签 + `MesenLanguage` 枚举条目（缺失会导致下拉框为空/置灰） |

**关键陷阱（必须遵守）**

- `ResourceHelper.LoadResources` 对资源中的每个 `<Enum>` 做反射校验，遇到 C# 里不存在的枚举会 throw，且异常被外层 catch 吞掉 → **整个语言包加载失败**（症状：切中文无效）。中文包必须与目标源码版本逐枚举对齐。
- 英文包缺 `lblLanguage` 时下拉框显示 `[PreferencesConfigView:lblLanguage]` 且无选项可点，形成死锁（切不到中文）。补条目是修复的前提。

## 5. 构建流水线

```
① 基线    SourMesen/Mesen2 master (2.1.1) ──git init──► 基线提交
② 打补丁  git apply patches/0001-*.patch
③ 编译    dotnet publish UI/UI.csproj -c Release -r win-x64 \
             -p:SelfContained=true -p:PublishAot=false
④ 核心库  从官方 Mesen_2.1.1_Windows.zip 提取 MesenCore.dll/
          MesenNesDB.txt/libSkiaSharp.dll/libHarfBuzzSharp.dll → 输出目录
⑤ 预设    settings.json：Language=Chinese；AutomaticallyCheckForUpdates=false；
          ToggleFullscreen = Alt(120)+Enter(6)；DefaultKeyMappings 按需
⑥ 打包    7z a -t7z -mx=7 程序目录（排除 *.pdb）
⑦ 内嵌    Launcher 内嵌归档 + 7zr.exe，dotnet publish（NativeAOT）→ 单 EXE
```

**编译环境要求**

- .NET SDK（编译 UI 用 8.0 targeting pack，启动器 AOT 用 10.x）
- VS 2022 Build Tools（MSVC 14.44）+ Windows SDK——AOT 链接需显式设置 `LIB`/`INCLUDE` 环境变量指向 MSVC lib/x64、SDK um/x64、ucrt/x64
- 键码表：`Core/Shared/KeyDefinitions.h`（F11=100，Enter=6，Left Alt=120；组合键配置中 Key1=修饰键，Key2=主键）

**已知编译环境限制**：本构建机安全策略拦截 MSBuild/reg.exe，无法编译 C++ 核心（Core.vcxproj），故核心库取自官方 Release；reg.exe 拦截发生在 AOT 编译收尾，不影响产物完整性。

## 6. 启动器（launcher/）

单文件 EXE 的实现。约 90 行 C#，NativeAOT 编译产物 ≈ 2MB + 内嵌资源。

行为规格：

1. `Mesen\Mesen.exe` 不存在 → 释放内嵌 `7zr.exe` 与归档到临时名 → `7zr x -y -o<Mesen目录>` → 删除临时文件
2. 复制 `MesenCore.dll / MesenNesDB.txt / libSkiaSharp.dll / libHarfBuzzSharp.dll` 到 `Documents\Mesen2`（覆盖）
3. 以 `WorkingDirectory=Mesen目录` 启动 `Mesen.exe`
4. 任何异常写 `Documents\MesenLauncher_error.txt`

源码见 `launcher/Program.cs`（可按 SPEC 重新编译；归档文件名 `mesen-archive.7z`、`7zr.exe` 为 csproj 嵌入资源）。

## 7. 配置与快捷键（内置预设）

| 设置项 | 值 | 说明 |
|---|---|---|
| `Preferences.Language` | `"Chinese"` | 开箱即中文 |
| `Preferences.AutomaticallyCheckForUpdates` | `false` | 不弹升级提示 |
| `ToggleFullscreen` | `Left Alt + Enter` | Key1=120, Key2=6；避开 Enter 与游戏 Start 键的冲突 |
| 数据目录 | `Documents\Mesen2` | 存档/存档状态/截图 |

切换语言回英文：设置 → Preferences → General → 语言 → English → 重启。

## 8. 交付物

| 交付物 | 位置 | 大小 |
|---|---|---|
| 单文件启动器 | `Mesen中文版/Mesen-中文版.exe` | 41 MB |
| 解压后的程序 | `Mesen中文版/Mesen/`（247 文件） | 119 MB |
| 修改补丁 | `patches/0001-*.patch` | 206 KB |
| 本规范 | `SPEC.md` | — |

## 9. 许可证与合规

- 上游 Mesen 2：GPL-3.0（Copyright SourMesen）
- 中文资源：sollyu/MesenCE（GPL-3.0）
- 本项目的修改与启动器同样以 **GPL-3.0** 发布；分发二进制时须附源码或提供获取途径
- `使用说明.txt` 中"为什么网上下载不到现成中文版"的背景说明应随二进制分发保留

## 10. 已知限制与后续方向

1. 32 个 2.1.1 独有 ID 无中文（显示 `[[ID]]` 占位或英文），可在中文包中补译
2. 官方 2.2.x 的新功能（界面增强、新 mapper）不可用——受限于版本匹配原则；若上游放出非 AOT 的 2.2.x 核心 DLL，可按同一流水线升级
3. 启动器在安全策略禁用 reg.exe 的机器上编译时会出现"收尾报错"，产物不受影响
4. `NesFcnsButtons` 等被删枚举影响的是翻译标签，非运行功能
