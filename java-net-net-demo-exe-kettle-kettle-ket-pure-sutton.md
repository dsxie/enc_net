# 计划：Kettle SM4 解密工具开发

## Context

你是十年 Java 开发者，首次接触 .NET。现有项目是一个 .NET Framework 4.6.1 的控制台 Demo，演示了 SM4 解密功能（`SM4Service.DecryptByJava`）。你需要基于这个 Demo 开发一个自用工具：Kettle 调用该 EXE，批量传入 1~1000 行数据（JSON），工具解密指定字段后输出完整的行数据。需要提供运行文档和使用说明。

**已知信息：**
- SM4 密钥固定：`wanda_A0000000000001000000000000000002`
- 密文需要拼接前缀 `encryv1_` 后再解密（如果传入的密文不含此前缀）
- 支持批量：1~1000 行
- 工具只需 stdin/stdout 方式与 Kettle 交互，Kettle 也是自用，不强求高级集成

## 核心思路：自动识别加密字段，零配置

**关键洞察：** 所有密文都带固定前缀 `encryv1_`，所以程序可以自动扫描每行数据，只要某字段的值以 `encryv1_` 开头就自动解密。这样：

- **不管查多少张表**，不管每张表字段名是什么
- **不需要配置**哪些字段需要解密，程序自己判断
- 非加密字段原样保留，不产生任何干扰

### 总体思路

保持现有 .NET Framework 4.6.1 项目不变，**只修改 Program.cs**，不新增项目、不引入外部 NuGet 包（使用 .NET 自带的 `JavaScriptSerializer` 做 JSON 序列化）。提供运行脚本和文档。

### 交互方式

```
Kettle → 生成 JSON → 管道传给 EXE (stdin) → EXE 检测所有 encryv1_ 开头字段并解密 → stdout 输出完整 JSON
```

### 输入/输出 JSON 格式

**输入（stdin）：** 标准 JSON 数组，每条记录保持原始字段结构。程序不关心字段名，只识别字段值。

```json
[
  {"id":"1","name":"encryv1_4f3c...a0","phone":"encryv1_9b2d...e1","email":"test@test.com","age":"30"},
  {"id":"2","name":"encryv1_7a1e...c3","phone":"encryv1_5f8b...d2","email":"test2@test.com","age":"25"}
]
```

**输出（stdout）：** 与原结构一致，`encryv1_` 开头的字段自动替换为明文，其他字段原样保留。

```json
[
  {"id":"1","name":"张三","phone":"13800138000","email":"test@test.com","age":"30"},
  {"id":"2","name":"李四","phone":"13900139000","email":"test2@test.com","age":"25"}
]
```

### 命令行

```
KettleSM4Decryptor.exe
```

- 没有必选参数，数据全从 stdin 读，结果全从 stdout 出
- 程序自动扫描每行每个字段，值以 `encryv1_` 开头的自动解密
- 考虑到字段值本就是明文的（如非加密列、或已解密数据），不会再重复解密
- 错误信息输出到 stderr，不污染 stdout 数据流

### 边缘情况处理

| 场景 | 处理方式 |
|------|----------|
| 某字段值不带 `encryv1_` 前缀 | 原样保留，不解密 |
| 某字段值前缀存在但解密失败 | 原值保留，错误日志写入 stderr |
| 传入空数据 `[]` | 输出 `[]`，不报错 |
| 一行数据中既有加密字段又有明文字段 | 只解密加密的，明文的原样 |
| `encryv1_` 就是明文内容（极罕见） | 程序会尝试解密，失败则保持原值 |
| JSON 格式错误 | 输出错误到 stderr，退出码 1 |

### Step 1：修改 Program.cs

将现有 Demo 代码改造为工具：

- **无需任何命令行参数**，开箱即用
- 从 stdin 读取完整 JSON 字符串
- 使用 `JavaScriptSerializer`（.NET 内置，无需额外包）反序列化为 `List<Dictionary<string, object>>`
- 遍历每行数据的每个字段，如果值是 `string` 且以 `encryv1_` 开头，则解密并替换
- 解密时传入的值已带 `encryv1_` 前缀时直接传，否则拼接前缀再解密（兼容两种场景）
- 序列化为 JSON 输出到 stdout
- 错误信息输出到 stderr，返回非零退出码

### Step 2：添加运行脚本

创建 `run.bat`（Kettle 实际调用的脚本），或提供 Kettle「执行 Shell 命令」步骤的配置示例。

### Step 3：生成文档

- `运行文档.md`：EXE 运行方式、命令行参数说明、输入输出格式示例
- `使用文档.md`：Kettle 集成说明（Table Input → 生成 JSON → 调用 EXE → 解析结果）

### Step 4：编译验证

用 `msbuild` 编译，确认生成 EXE 可正常工作。

## 涉及文件

| 文件 | 操作 | 说明 |
|------|------|------|
| `ConsoleApp1/Program.cs` | **修改** | 核心改造 |
| `运行文档.md` | **新建** | 命令行参数、输入输出格式 |
| `使用文档.md` | **新建** | Kettle 集成操作步骤 |
| `ConsoleApp1.sln` | 不变 | 使用现有解决方案 |

## 验证方式

1. **命令行测试**：在 Git Bash 中执行：
   ```bash
   echo '[{"name":"encryv1_13c48622c43531414e44035a648b9d49960893a7a65ba5af3255325849d053a0"}]' | \
   ./ConsoleApp1/bin/Debug/ConsoleApp1.exe
   ```

2. **批量测试**：传多条数据验证批量处理
3. **Kettle 集成测试**：用 Kettle 的「JSON Input」→「Execute Process」→「JSON Output」简单走通流程
