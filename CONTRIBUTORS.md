# FlightPanel 贡献者

|参与者|贡献|
|---|---|
|[tkjjc](https://github.com/tkjjc)|项目发起、功能取舍、视觉与交互评审、发布决策|
|[OpenAI Codex](https://github.com/codex)（AI 编程助手，GPT-6）|协助源码分析、原型绘制、软件实现、自动化测试、文档和发布准备|

Codex 在开发时参与工作。应用运行时无需调用模型或提供 OpenAI 密钥。

## 上游项目

[Fuyoo-SC/StarBox](https://github.com/Fuyoo-SC/StarBox/tree/a8451a76bdb61b85f06eee9ce2fad603b9e20352) 的动作标签和静态缓存策略由本项目改编，保留 [MIT 声明](licenses/StarBox-MIT.txt)。协议取自 [Star Citizen SDK sc-5.0.4](https://github.com/cig-oss/starcitizen-sdk/tree/sc-5.0.4)，适用 [RSI 许可](licenses/RSI-LICENSE.txt)。上游作者和厂商未参与本次发布。

## 0.1.0 预发行版的开发与验证环境

|环节|实际环境|
|---|---|
|桌面|Windows 11 x64，构建 26300，.NET SDK 8.0.428，WPF，WebView2 SDK 1.0.3351.48|
|桥接|ASP.NET Core 8，Grpc.Net.Client 2.71.0，Google.Protobuf 3.31.1|
|前端|Node.js 24.16.0，npm 11.13.0，React 19.2.4，TypeScript 5.9.3，esbuild 0.25.12|
|Android|Temurin JDK 21.0.11，Gradle 9.6.1，Android Gradle Plugin 9.3.1，compileSdk 36、targetSdk 35、minSdk 26，调试签名|
|自动化|Python 3.13.14，Playwright 1.64.1，Chrome，websockets 16.0|
|Apple|提供面向 iOS 16 及以上的 SwiftUI 与 WKWebView 工程源码，未在 Xcode 编译或签名|

上述环境用于复现本次构建。验证范围见 [测试记录](docs/验证记录.md)。
