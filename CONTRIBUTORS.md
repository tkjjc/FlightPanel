# FlightPanel 贡献者

|参与者|贡献|
|---|---|
|[tkjjc](https://github.com/tkjjc)|项目发起、功能取舍、视觉与交互评审、发布决策|
|[OpenAI Codex](https://github.com/codex)（AI 编程助手）|主要使用 GPT-6.3 Astra，协助源码分析、原型绘制、软件实现、自动化测试、文档和发布准备|

## 开发模型与分工

本项目使用 **OpenAI Codex Desktop**。截至本次核对，主开发会话的模型配置如下。

|阶段|模型|本地会话标识|独立轮次|
|---|---|---|---:|
|主要开发阶段|GPT-6.3 Astra|`gpt-6.3-astra`|23|
|早期阶段|GPT-6.2 Sol|`gpt-6.2-sol`|2|

统计依据为本地 Codex 会话的 `turn_context.model` 字段，按 `turn_id` 去重。前两轮记录为 Sol，随后 23 轮记录为 Astra。Codex 客户端选择器和近期响应日志也显示 Astra。统计仅覆盖核对时的主会话，不包含子代理和图像生成工具。轮次不代表代码贡献比例。

|阶段|具体工作|
|---|---|
|需求与决策|tkjjc 确定免费开源、多端独立控制、铁砧航天风格和手机横屏等要求，并评审视觉稿与交互。|
|研究与原型|Codex 对照 StarBox 源码和驾驶舱参考图，用 HTML、CSS、SVG 绘制双屏原型。早期曾用 ImageGen 探索配色，评审后弃用，生成图未随软件发布。|
|代码实现|Codex 协助编写 .NET 遥测桥接、WPF 启动器、React 仪表、Kotlin 和 SwiftUI 移动客户端外壳。|
|验证与发布|Codex 编写并运行本地 gRPC、WebSocket 和浏览器测试，核对动作目录、打包和校验附件。实际游戏、移动真机与 Xcode 仍待验证。|

模型用于开发和文档工作。面板运行时不调用 AI 模型，不向模型发送遥测，也不需要 OpenAI 密钥。

## 灵感与代码来源

特别感谢 [Fuyoo-SC](https://github.com/Fuyoo-SC) 与 [StarBox（星盒）贡献者](https://github.com/Fuyoo-SC/StarBox/graphs/contributors)。电脑桥接与手机横屏仪表协同工作的思路直接启发了 FlightPanel。我们参考了 StarBox v16.4.6 的交互和状态处理，并在以下两处改编了代码与数据。

- [CockpitView.java](https://github.com/Fuyoo-SC/StarBox/blob/a8451a76bdb61b85f06eee9ce2fad603b9e20352/android/java/com/scmfd/app/CockpitView.java) 中的 110 项直接动作和 34 项表情标签整理为 [actions.json](shared/actions.json)。
- [StarBox 的 Service Worker](https://github.com/Fuyoo-SC/StarBox/blob/a8451a76bdb61b85f06eee9ce2fad603b9e20352/app/public/sw.js) 改编为 [FlightPanel 的缓存脚本](apps/web/public/sw.js)，加入独立缓存版本和静态资源白名单。

上述部分保留 [StarBox 版权及 MIT 许可](licenses/StarBox-MIT.txt)。协议取自 [Star Citizen SDK sc-5.0.4](https://github.com/cig-oss/starcitizen-sdk/tree/sc-5.0.4)，适用 [RSI 许可](licenses/RSI-LICENSE.txt)。本项目独立维护，致谢不代表上游作者或厂商参与发布或提供背书。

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
