# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

Kettle SM4 解密工具。从 stdin 读取 JSON 数组，自动识别以 `encryv1_` 开头的加密字段并解密（SM4），将完整结果输出到 stdout。供 Kettle ETL 工具通过命令行管道调用。

.NET Framework 4.6.1 控制台应用程序，演示如何通过 `MyModularity.Encryption4` 库调用 Java 兼容的 SM4 解密。

## Build

```bash
# 编译项目
cd D:\project\ConsoleApp2
C:\Windows\Microsoft.NET\Framework\v4.0.30319\MSBuild.exe ConsoleApp1.sln /p:Configuration=Debug
```

> **注意**：该项目是 .NET Framework 4.6.1 项目，需 Windows 平台 + MSBuild 编译。不支持 `dotnet build`（非 .NET Core / .NET 5+ 项目）。

## Test

```bash
# 单条测试
echo '[{"name":"encryv1_13c48622c43531414e44035a648b9d49960893a7a65ba5af3255325849d053a0"}]' | ConsoleApp1\bin\Debug\ConsoleApp1.exe

# 批量测试
echo '[{"name":"encryv1_...a0","phone":"encryv1_...e1"},{"name":"encryv1_...c3"}]' | ConsoleApp1\bin\Debug\ConsoleApp1.exe
```

## 项目结构

```
ConsoleApp2/
├── ConsoleApp1.sln                # 解决方案文件（VS2019）
├── CLAUDE.md
├── 运行文档.md                     # EXE 命令行使用说明
├── 使用文档.md                     # Kettle 集成操作手册
├── ConsoleApp1/
│   ├── ConsoleApp1.csproj          # .NET Framework 4.6.1 控制台应用
│   ├── Program.cs                  # 唯一源文件 - SM4 解密工具入口
│   ├── app.config                  # .NET Framework 运行时配置
│   ├── dll/
│   │   ├── BouncyCastle.Crypto.dll      # BouncyCastle 加密库
│   │   └── MyModularity.Printer.dll     # 票据打印库
│   └── bin/Debug/                  # 已编译的输出
```

## Program.cs 逻辑

- 从 `stdin` 读取完整 JSON 数组（C# 内置 `JavaScriptSerializer` 解析）
- 遍历每行每个字段，值以 `encryv1_` 开头的自动调用 `SM4Service.DecryptByJava()` 解密
- 解密密钥固定：`wanda_A0000000000001000000000000000002`
- 解密失败的原值保留，警告输出到 `stderr`
- 输出解密后的完整 JSON 数组到 `stdout`

## 关键依赖

| 依赖 | 类型 | 说明 |
|------|------|------|
| `MyModularity.Encryption4` | 引用程序集 | SM4 加密服务，提供 `SM4Service.DecryptByJava()` |
| `BouncyCastle.Crypto.dll` | 本地 DLL (v1.8.2) | BouncyCastle 加密库 |
| `System.Web.Extensions` | 框架引用 | 提供 `JavaScriptSerializer` 进行 JSON 序列化 |
| `MyModularity.Printer.dll` | 本地 DLL | 票据打印（备用的功能模块） |

## 密钥配置

SM4 解密密钥已在 `Program.cs` 中硬编码为常量 `SM4_KEY`。如需更换密钥，修改该常量后重新编译。
