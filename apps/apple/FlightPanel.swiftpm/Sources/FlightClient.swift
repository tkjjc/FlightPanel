import SwiftUI
import WebKit

@main
struct FlightClient: App {
    var body: some Scene {
        WindowGroup { Home().preferredColorScheme(.dark) }
    }
}

struct Home: View {
    @AppStorage("bridgeAddress") private var address = ""
    @State private var endpoint: URL?
    @State private var error = ""
    @State private var instance = UUID()
    @FocusState private var editing: Bool
    var body: some View {
        VStack(spacing: 10) {
            if endpoint == nil || !error.isEmpty {
            HStack {
                TextField("https://192.168.x.x:4876", text: $address)
                    .keyboardType(.URL).autocorrectionDisabled().textInputAutocapitalization(.never)
                    .focused($editing).textFieldStyle(.roundedBorder)
                Button("连接") {
                    editing = false
                    guard let u = URL(string: address.trimmingCharacters(in: .whitespacesAndNewlines)),
                        u.scheme == "https", u.host != nil, u.user == nil, u.password == nil,
                        u.fragment == nil, u.query == nil, u.path.isEmpty || u.path == "/" else {
                        error = "请填写电脑端显示的 HTTPS 地址"
                        return
                    }
                    error = ""
                    endpoint = u
                    instance = UUID()
                }
            }.padding(.horizontal)
            }
            if !error.isEmpty { Text(error).foregroundStyle(.orange) }
            if let url = endpoint {
                Panel(address: url, error: $error).id(instance)
                    .overlay(alignment: .bottomTrailing) { Button("更换连接") { endpoint = nil }.font(.caption2).padding(3).background(.black.opacity(0.8)) }
            } else {
                Spacer()
                Text("FLIGHTPANEL").font(.title.monospaced().bold())
                Text("请先核对并信任电脑端的局域网证书。连接后输入一次性配对码。不要在手机上填写游戏口令。").padding()
                Text("独立非官方免费工具").font(.footnote)
                Spacer()
            }
        }.background(Color(red: 0.03, green: 0.08, blue: 0.09)).tint(.mint)
    }
}
struct Panel: UIViewRepresentable {
    let address: URL
    @Binding var error: String
    func makeCoordinator() -> Delegate { Delegate(address, $error) }
    func makeUIView(context: Context) -> WKWebView {
        let v = WKWebView()
        v.navigationDelegate = context.coordinator
        v.load(URLRequest(url: address))
        return v
    }
    func updateUIView(_ view: WKWebView, context: Context) {}
    final class Delegate: NSObject, WKNavigationDelegate {
        let endpoint: URL
        let error: Binding<String>
        init(_ url: URL, _ error: Binding<String>) {
            self.endpoint = url
            self.error = error
        }
        func webView(_ webView: WKWebView, decidePolicyFor action: WKNavigationAction, decisionHandler: @escaping (WKNavigationActionPolicy) -> Void) {
            let u = action.request.url
            decisionHandler(u?.scheme == "https" && u?.host == endpoint.host && u?.port == endpoint.port ? .allow : .cancel)
        }
        func webView(_ webView: WKWebView, didFailProvisionalNavigation navigation: WKNavigation!, withError e: Error) {
            error.wrappedValue = e.localizedDescription
        }
    }
}
