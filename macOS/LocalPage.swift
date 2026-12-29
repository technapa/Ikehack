import WebKit

// One origin, one main document, no HTTP server or access to user files.
final class LocalPage: NSObject, WKURLSchemeHandler {
    static let home = URL(string: "ikehack://ikehack.local/index.html")!
    private let root = Bundle.main.resourceURL!.appendingPathComponent("Assets")
    private let mime = ["js": "text/javascript", "css": "text/css",
                        "html": "text/html", "json": "application/json"]

    func webView(_ view: WKWebView, start task: WKURLSchemeTask) {
        guard let url = task.request.url,
              url.scheme == Self.home.scheme, url.host == Self.home.host,
              let type = mime[url.pathExtension] else {
            task.didFailWithError(URLError(.unsupportedURL))
            return
        }
        let file = root.appendingPathComponent(url.path).resolvingSymlinksInPath()
        guard file.path.hasPrefix(root.resolvingSymlinksInPath().path + "/"),
              let data = try? Data(contentsOf: file),
              let response = HTTPURLResponse(url: url, statusCode: 200, httpVersion: nil,
                  headerFields: ["Content-Type": type + "; charset=utf-8"]) else {
            task.didFailWithError(URLError(.fileDoesNotExist))
            return
        }
        task.didReceive(response)
        task.didReceive(data)
        task.didFinish()
    }

    func webView(_ view: WKWebView, stop task: WKURLSchemeTask) {}

    static func configuration(test: Bool) -> WKWebViewConfiguration {
        let config = WKWebViewConfiguration()
        // Separate persistent store for cross-launch testing. Never open the user's draft.
        if test {
            config.websiteDataStore = WKWebsiteDataStore(forIdentifier:
                UUID(uuidString: "B22C25B5-FF1A-4425-B445-00848A2CC431")!)
        }
        config.setURLSchemeHandler(LocalPage(), forURLScheme: home.scheme!)
        let script = """
        (() => {
          const bridge = new EventTarget();
          bridge.postMessage = value => window.webkit.messageHandlers.ikehack.postMessage(JSON.stringify(value));
          window.chrome = { webview: bridge };
          window.receiveIkehack = data => bridge.dispatchEvent(new MessageEvent('message', {data}));
        })();
        """
        config.userContentController.addUserScript(WKUserScript(source: script,
            injectionTime: .atDocumentStart, forMainFrameOnly: true))
        return config
    }
}
