# Mesen 简体中文版（Mesen 2.1.1 Chinese Edition）

为 [Mesen](https://github.com/SourMesen/Mesen2) 模拟器 2.1.1 提供**版本完全一致**的简体中文界面补丁与单文件打包方案。

![GitHub license](https://img.shields.io/badge/license-GPL--3.0-blue.svg)

## 特性

- ✅ 界面全中文：菜单 / 设置 / 快捷键 / 调试器文档（约 14,000 字，98.7% 覆盖）
- ✅ 版本一致：UI 与核心引擎均为 2.1.1，杜绝混搭版本的菜单失灵 / 崩溃
- ✅ 便携化：配置文件跟随 EXE 存放，拷到 U 盘设置不丢
- ✅ 单文件交付：NativeAOT 启动器内嵌完整程序，双击即用
- ✅ 开箱预设：中文界面、Alt+Enter 全屏、关闭自动更新

## 使用（终端用户）

1. 下载 `Mesen-中文版.exe`（见 Releases）
2. 放到任意文件夹，双击——首次自动解压出 `Mesen\` 目录并启动
3. 开玩。游戏存档在 `Documents\Mesen2`

> 全屏：`Alt+Enter` 或双击画面。设置里所有改动都保存在 `Mesen\settings.json`。

## 使用（开发者）

```bash
# 1. 获取上游源码
curl -L https://codeload.github.com/SourMesen/Mesen2/tar.gz/refs/heads/master -o src.tar.gz
tar -xzf src.tar.gz && cd Mesen2-master && git init && git add -A && git commit -m baseline

# 2. 应用中文补丁
git apply /path/to/patches/0001-*.patch

# 3. 编译界面（.NET 8+）
dotnet publish UI/UI.csproj -c Release -r win-x64 -p:SelfContained=true -p:PublishAot=false

# 4. 核心库
#    从官方 Mesen_2.1.1_Windows.zip 提取 MesenCore.dll 等原生依赖放入输出目录
#    （详见 SPEC.md 第 5 节构建流水线）

# 5. 打包为单 EXE
#    7z 压缩 → Launcher 内嵌 → NativeAOT 编译（详见 SPEC.md 第 6 节）
```

完整规范：**[SPEC.md](SPEC.md)**

## 仓库结构

```
├── SPEC.md                        # 项目规范（架构/修改/构建/合规）
├── patches/
│   └── 0001-*.patch               # 对上游 2.1.1 的全部修改（6 文件）
├── launcher/
│   ├── Program.cs                 # 单文件启动器源码（NativeAOT）
│   └── Launcher.csproj
└── LICENSE                        # GPL-3.0
```

## 背景

官方 MesenCE 明确不做多语言（先后关闭了 5 个中文 PR）。本项目的中文界面来自社区开发者
[sollyu](https://github.com/sollyu/MesenCE) 的开源 fork，将其 2.2.1 语言系统**向后移植**到 2.1.1
稳定基线，并解决版本匹配与便携化问题。

## 许可证

GPL-3.0。Mesen © SourMesen；中文资源 © sollyu；本仓库的修改与启动器遵循同一许可证。
分发二进制时请保留 `使用说明.txt` 并遵守 GPL 源码开放要求。
