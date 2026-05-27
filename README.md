# DualNet

DualNet 是一个面向现场实施工程师的 Windows 本机网络配置小工具，用于辅助配置双网/单网现场方案。

## 定位

- 双网模式：外网作为默认出口，内网目标通过显式路由规则命中内网网卡。
- 单网模式：作为网卡 IP/DNS 配置切换器，不写入路由规则。
- 诊断工具：提供连接检测、方案推荐、DNS 提示、调试日志和网络诊断快照。

DualNet 不是 VPN、代理、隧道或内网穿透工具，也不用于绕过任何安全策略。

## 技术栈

- C# / WPF
- .NET 8
- Windows-only

## 构建

```powershell
dotnet build src\DualNet\DualNet.csproj
```

发布 Windows x64 自包含单文件包：

```powershell
dotnet publish src\DualNet\DualNet.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -p:DebugSymbols=false -o publish\DualNet-win-x64
```
