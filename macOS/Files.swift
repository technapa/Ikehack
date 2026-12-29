import AppKit
import UniformTypeIdentifiers
import WebKit
import PDFKit

struct Failure: LocalizedError {
    let errorDescription: String?
    init(_ text: String) { errorDescription = text }
}

enum Files {
    static let formats = [
        "work_save": "ikehack", "work_pdf": "pdf", "work_fusion": "py",
        "work_dxf": "zip", "export_3mf": "3mf", "export_bom_csv": "csv",
        "export_obj": "obj", "export_stl": "stl", "export_step": "step",
        "export_fusion_py": "py", "export_pack_zip": "zip"
    ]
    static let folder = FileManager.default.homeDirectoryForCurrentUser
        .appendingPathComponent("Ikehack/Exports", isDirectory: true)

    @MainActor static func select(_ action: String, _ message: [String: Any], test: URL?) throws -> URL? {
        let directory = test ?? folder
        if action == "work_open" {
            if let test { return test.appendingPathComponent("work_save.ikehack") }
            let panel = NSOpenPanel()
            panel.allowedContentTypes = [UTType(filenameExtension: "ikehack") ?? .data]
            panel.canChooseDirectories = false
            panel.allowsMultipleSelection = false
            return panel.runModal() == .OK ? panel.url : nil
        }
        guard let ext = formats[action] else { throw Failure("Format inconnu.") }
        if let test { return test.appendingPathComponent(action + "." + ext) }
        try FileManager.default.createDirectory(at: directory, withIntermediateDirectories: true)
        let plan = message["plan"] as? [String: Any]
        var name = plan?["slug"] as? String ?? "Atelier"
        if let part = message["onlyPartId"] as? String { name += "_Piece_" + part }
        if let scale = message["scaleFactor"] as? Double, scale >= 0.01, scale < 1 {
            name += "_1-" + String(Int((1 / scale).rounded()))
        }
        name = String(name.prefix(100).map { $0.isLetter || $0.isNumber || "-_".contains($0) ? $0 : "_" })
        if name.isEmpty { name = "Ikehack" }
        let filename = name + "." + ext
        if message["quick"] as? Bool == true && ["export_stl","export_step","export_fusion_py"].contains(action) {
            var url = directory.appendingPathComponent(filename)
            var counter = 2
            while FileManager.default.fileExists(atPath: url.path) {
                url = directory.appendingPathComponent("\(name)-\(counter).\(ext)")
                counter += 1
            }
            return url
        }
        let panel = NSSavePanel()
        panel.directoryURL = directory
        panel.nameFieldStringValue = filename
        if let type = UTType(filenameExtension: ext) { panel.allowedContentTypes = [type] }
        guard panel.runModal() == .OK, let url = panel.url else { return nil }
        guard url.pathExtension.lowercased() == ext else { throw Failure("Extension attendue .\(ext)") }
        return url
    }

    static func run(action: String, request: Data, url: URL) throws -> Data? {
        let fm = FileManager.default
        let temp = fm.temporaryDirectory.appendingPathComponent(UUID().uuidString)
        try fm.createDirectory(at: temp, withIntermediateDirectories: false, attributes: [.posixPermissions: 0o700])
        defer { try? fm.removeItem(at: temp) }
        let input = temp.appendingPathComponent("request.json")
        let output = temp.appendingPathComponent(url.lastPathComponent)
        let proc = Process()
        proc.executableURL = Bundle.main.bundleURL.appendingPathComponent("Contents/Resources/Engine/IkehackEngine")
        if action == "work_open" {
            proc.arguments = ["--open", input.path, url.path]
        } else {
            try request.write(to: input)
            proc.arguments = [input.path, output.path]
        }
        let errors = Pipe()
        proc.standardError = errors
        try proc.run()
        let log = errors.fileHandleForReading.readDataToEndOfFile()
        proc.waitUntilExit()
        guard proc.terminationStatus == 0 else {
            throw Failure(String(decoding: log.prefix(500), as: UTF8.self))
        }
        if action == "work_open" { return try Data(contentsOf: input) }
        let data = try Data(contentsOf: output, options: .mappedIfSafe)
        guard !data.isEmpty else { throw Failure("Fichier vide.") }
        var created: URL?
        if action == "export_obj" {
            let from = output.deletingPathExtension().appendingPathExtension("mtl")
            let to = url.deletingPathExtension().appendingPathExtension("mtl")
            if fm.fileExists(atPath: to.path) {
                guard fm.contentsEqual(atPath: from.path, andPath: to.path) else {
                    throw Failure("Un fichier MTL différent existe déjà. Choisissez un autre nom.")
                }
            } else {
                try fm.copyItem(at: from, to: to)
                created = to
            }
        }
        do { try data.write(to: url, options: .atomic) }
        catch {
            if let created { try? fm.removeItem(at: created) }
            throw error
        }
        return nil
    }

    @MainActor static func printReport(_ view: WKWebView, to url: URL) async throws {
        let temp = FileManager.default.temporaryDirectory.appendingPathComponent(UUID().uuidString + ".pdf")
        defer { try? FileManager.default.removeItem(at: temp) }
        let info = NSPrintInfo.shared.copy() as! NSPrintInfo
        info.paperSize = NSSize(width: 595.28, height: 841.89)
        info.leftMargin = 36
        info.rightMargin = 36
        info.topMargin = 36
        info.bottomMargin = 36
        info.jobDisposition = .save
        info.dictionary()[NSPrintInfo.AttributeKey.jobSavingURL] = temp
        let job = view.printOperation(with: info)
        job.view?.frame = NSRect(origin: .zero, size: info.paperSize)
        job.showsPrintPanel = false
        job.showsProgressPanel = false
        job.printInfo.dictionary()[NSPrintInfo.AttributeKey.allPages] = false
        job.printInfo.dictionary()[NSPrintInfo.AttributeKey.firstPage] = 1
        job.printInfo.dictionary()[NSPrintInfo.AttributeKey.lastPage] = 1001
        // AppKit does not retain the delegate and may call it on a print worker.
        let callback = PrintCallback()
        defer { withExtendedLifetime(callback) {} }
        let success: Bool = await withCheckedContinuation { continuation in
            callback.done = continuation
            job.runModal(for: view.window!, delegate: callback,
                         didRun: #selector(PrintCallback.finished(_:success:context:)), contextInfo: nil)
        }
        guard success, let pdf = PDFDocument(url: temp), pdf.pageCount > 0, pdf.pageCount <= 1000,
              pdf.string?.contains("Ikehack") == true else {
            throw Failure("Impression du dossier de fabrication impossible.")
        }
        try Data(contentsOf: temp).write(to: url, options: .atomic)
    }
}

private final class PrintCallback: NSObject {
    var done: CheckedContinuation<Bool, Never>?
    @objc func finished(_ operation: NSPrintOperation, success: Bool, context: UnsafeMutableRawPointer?) {
        done?.resume(returning: success)
    }
}
