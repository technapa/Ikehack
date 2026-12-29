import AppKit
import WebKit
import AVFoundation

@MainActor final class Studio: NSObject, NSApplicationDelegate, NSWindowDelegate, WKNavigationDelegate, WKScriptMessageHandler {
    var window: NSWindow!
    var view: WKWebView!
    var test: URL?
    var busy = false
    var lastExport: URL?
    private let speech = AVSpeechSynthesizer()

    func applicationDidFinishLaunching(_ notification: Notification) {
        let args = CommandLine.arguments
        if args.count >= 3 && args[1] == "--self-test" {
            let folder = URL(fileURLWithPath: args[2], isDirectory: true)
            do { try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: false) }
            catch { finish(error) }
            test = folder
        }
        let menu = NSMenu()
        func add(_ title: String, _ items: [(String, Selector, String)]) {
            let sub = NSMenu(title: title)
            menu.addItem(withTitle: title, action: nil, keyEquivalent: "").submenu = sub
            for (name, action, key) in items {
                sub.addItem(withTitle: name, action: action, keyEquivalent: key)
            }
        }
        add("Ikehack", [("À propos d’Ikehack", #selector(NSApplication.orderFrontStandardAboutPanel(_:)), ""),
                        ("Masquer Ikehack", #selector(NSApplication.hide(_:)), "h"),
                        ("Quitter Ikehack", #selector(NSApplication.terminate(_:)), "q")])
        add("Édition", [("Couper", #selector(NSText.cut(_:)), "x"),
                        ("Copier", #selector(NSText.copy(_:)), "c"),
                        ("Coller", #selector(NSText.paste(_:)), "v"),
                        ("Tout sélectionner", #selector(NSText.selectAll(_:)), "a")])
        add("Fenêtre", [("Réduire", #selector(NSWindow.performMiniaturize(_:)), "m"),
                        ("Fermer", #selector(NSWindow.performClose(_:)), "w")])
        NSApp.mainMenu = menu
        let config = LocalPage.configuration(test: test != nil)
        config.userContentController.add(self, name: "ikehack")
        view = WKWebView(frame: .zero, configuration: config)
        view.navigationDelegate = self
        #if DEBUG
        view.isInspectable = true
        #endif
        let screen = NSScreen.main?.visibleFrame.size ?? NSSize(width: 1440, height: 900)
        let rect = NSRect(x: 0, y: 0, width: min(1512, screen.width - 36), height: min(960, screen.height - 70))
        window = NSWindow(contentRect: rect, styleMask: [.titled,.closable,.miniaturizable,.resizable],
                          backing: .buffered, defer: false)
        window.delegate = self
        window.title = "Ikehack"
        window.contentMinSize = NSSize(width: 1000, height: 620)
        window.contentView = view
        window.center()
        if test == nil { window.setFrameAutosaveName("Ikehack") }
        window.makeKeyAndOrderFront(nil)
        NSApp.activate(ignoringOtherApps: true)
        view.load(URLRequest(url: LocalPage.home))
        if test != nil {
            Task {
                try? await Task.sleep(nanoseconds: 60_000_000_000)
                finish(Failure("Délai de contrôle dépassé."))
            }
        }
    }

    func windowShouldClose(_ sender: NSWindow) -> Bool {
        if busy { NSSound.beep() }
        return !busy
    }

    func applicationShouldTerminate(_ sender: NSApplication) -> NSApplication.TerminateReply {
        if busy { NSSound.beep(); return .terminateCancel }
        return .terminateNow
    }

    func applicationShouldTerminateAfterLastWindowClosed(_ sender: NSApplication) -> Bool { true }

    func webView(_ view: WKWebView, decidePolicyFor action: WKNavigationAction,
                 decisionHandler: @escaping @MainActor (WKNavigationActionPolicy) -> Void) {
        let allow = action.targetFrame?.isMainFrame == true && action.request.url == LocalPage.home
        decisionHandler(allow ? .allow : .cancel)
    }

    func webView(_ view: WKWebView, didFinish navigation: WKNavigation!) {
        if let test { Task { await check(test) } }
    }

    func webView(_ view: WKWebView, didFailProvisionalNavigation navigation: WKNavigation!, withError error: Error) {
        if test != nil { finish(error) }
        NSAlert(error: error).runModal()
    }

    func reply(_ data: [String: Any]) {
        view.callAsyncJavaScript("window.receiveIkehack(data)", arguments: ["data": data],
                                 in: nil, in: .page, completionHandler: nil)
    }

    func userContentController(_ controller: WKUserContentController, didReceive message: WKScriptMessage) {
        guard message.webView === view, message.frameInfo.isMainFrame,
              message.frameInfo.request.url == LocalPage.home, view.url == LocalPage.home,
              let text = message.body as? String, text.utf8.count <= 64 * 1024 * 1024 else { return }
        let data = Data(text.utf8)
        guard let body = try? JSONSerialization.jsonObject(with: data) as? [String: Any],
              let action = body["action"] as? String else { return }
        switch action {
        case "set_theme":
            window.appearance = NSAppearance(named: body["dark"] as? Bool == true ? .darkAqua : .aqua)
        case "open_file_location":
            if let lastExport, body["path"] as? String == lastExport.path {
                NSWorkspace.shared.activateFileViewerSelecting([lastExport])
            }
        case "open_exports_folder":
            do {
                try FileManager.default.createDirectory(at: Files.folder, withIntermediateDirectories: true)
                NSWorkspace.shared.open(Files.folder)
            } catch { failure(error) }
        case "stop_speaking": speech.stopSpeaking(at: .immediate)
        case "speak":
            guard let id = body["requestId"] as? Int, let phrase = body["text"] as? String else { return }
            speech.stopSpeaking(at: .immediate)
            let voice = AVSpeechSynthesisVoice(language: "fr-FR")
            let ok = voice != nil && phrase.count <= 8000
            if ok {
                let item = AVSpeechUtterance(string: phrase)
                item.voice = voice
                speech.speak(item)
            }
            reply(["type":"speak_result", "requestId":id, "ok":ok])
        default:
            guard Files.formats[action] != nil || action == "work_open" else { return }
            guard !busy else { failure(Failure("Une opération est déjà en cours.")); return }
            busy = true
            Task {
                defer { busy = false }
                do {
                    guard let url = try Files.select(action, body, test: test) else { return }
                    if action == "work_pdf" {
                        try await Files.printReport(view, to: url)
                    } else if let result = try await Task.detached(operation: {
                        try Files.run(action: action, request: data, url: url)
                    }).value {
                        guard let id = body["requestId"] as? Int else { throw Failure("Demande d’ouverture invalide.") }
                        reply(["type":"work_open", "requestId":id, "project":try JSONSerialization.jsonObject(with: result)])
                        return
                    }
                    lastExport = url
                    reply(["type":"export_result", "status":"success", "message":"Enregistré dans " + url.path,
                           "filePath":url.path])
                } catch { failure(error) }
            }
        }
    }

    func failure(_ error: Error) {
        lastExport = nil
        reply(["type":"export_result", "status":"error", "message":error.localizedDescription])
        if test != nil { finish(error) }
    }
}

let app = NSApplication.shared
let studio = Studio()
app.delegate = studio
app.setActivationPolicy(.regular)
app.run()
