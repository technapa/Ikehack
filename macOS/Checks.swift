import WebKit
import PDFKit

extension Studio {
    func finish(_ error: Error? = nil) -> Never {
        if let error {
            fputs("Échec : \(error)\n", stderr)
            exit(1)
        }
        print("Contrôle Ikehack réussi.")
        exit(0)
    }

    func capture(_ url: URL) async throws {
        let image = try await view.takeSnapshot(configuration: nil)
        guard let tiff = image.tiffRepresentation,
              let png = NSBitmapImageRep(data: tiff)?.representation(using: .png, properties: [:]) else {
            throw Failure("Capture indisponible.")
        }
        try png.write(to: url)
    }

    func check(_ folder: URL) async {
        do {
            try await Task.sleep(nanoseconds: 1_500_000_000)
            if CommandLine.arguments.contains("--check-previous") {
                let name = try await view.evaluateJavaScript("""
                    document.getElementById("open-workshop").click();
                    document.getElementById("wk-name").value
                    """)
                guard name as? String == "Bibliothèque à trois colonnes" else {
                    throw Failure("Brouillon perdu à la relance.")
                }
                print("Brouillon restauré à la relance.")
                finish()
            }
            _ = try await view.evaluateJavaScript("localStorage.removeItem('ikehack.atelier.v1')")
            try await capture(folder.appendingPathComponent("Studio.png"))
            let result = try await view.callAsyncJavaScript("""
                const el = id => document.getElementById(id);
                const assert = (ok, text) => { if (!ok) throw Error(text); };
                const click = id => el(id).click();
                const bridge = window.chrome.webview;
                const request = send => new Promise(resolve => {
                    bridge.addEventListener("message", e => resolve(e.data), {once:true});
                    send();
                });
                const post = (action, data={}) => request(() => bridge.postMessage({action, ...data}));
                assert(window.__BYGGA_REQUIRE__(18687).z.length >= 2225, "Catalogue");
                assert(el("status-model-slug").textContent.includes("kallax"), "Modèle initial");
                assert(el("stage-host").querySelector("canvas")?.width > 0, "Vue 3D");
                assert(!document.body.innerText.includes("C:"), "Chemin Windows");
                click("btn-next-step");
                assert(el("step-headline").dataset.lang === "fr", "Traduction " + el("step-headline").textContent);
                for (const id of ["btn-quick-stl","rbtn-export-step","rbtn-export-obj","rbtn-export-zip",
                                  "rbtn-export-fusion-py","btn-export-bom-csv"]) {
                    assert((await request(() => click(id))).status === "success", id);
                }
                click("open-workshop");
                const sample = window.workshopExample();
                assert(sample.plan.items.length === 34 && sample.bores.length === 215, "Atelier");
                await post("work_save",{project:sample.project});
                const loaded = await post("work_open");
                assert(loaded.project.name === sample.project.name, "Réouverture");
                await post("work_dxf",{bores:sample.bores,sheets:sample.sheets});
                await post("work_fusion",{plan:sample.plan});
                await post("export_3mf",{plan:sample.plan});
                const command = name => document.querySelector('[data-do="' + name + '"]').click();
                assert(el("wk-name").value === sample.project.name, "Nom du projet");
                assert(JSON.parse(localStorage.getItem("ikehack.atelier.v1")).name === sample.project.name, "Brouillon");
                const units = () => JSON.parse(localStorage.getItem("ikehack.atelier.v1")).units.length;
                const shortcut = shiftKey => el("workshop").dispatchEvent(new KeyboardEvent(
                    "keydown", {key:"z",metaKey:true,shiftKey,cancelable:true}));
                command("copy");
                shortcut(false);
                assert(units() === 1, "Annuler");
                shortcut(true);
                assert(units() === 2, "Rétablir");
                shortcut(false);
                command("tab:3");
                await request(() => command("pdf"));
                command("tab:0");
                return el("step-headline").textContent;
                """, arguments: [:], in: nil, contentWorld: .page)
            print("Notice", result ?? "")
            try await Task.sleep(nanoseconds: 500_000_000)
            try await capture(folder.appendingPathComponent("Atelier.png"))
            guard let pdf = PDFDocument(url: folder.appendingPathComponent("work_pdf.pdf")),
                  pdf.pageCount > 6, let text = pdf.string,
                  text.contains("C1-34"), text.contains("Basculement"), text.contains("HDF") else {
                throw Failure("Dossier PDF incomplet.")
            }
            print("PDF", pdf.pageCount)
            finish()
        } catch { finish(error) }
    }
}
