# Third-party components / Composants tiers

Ikehack ships the following third-party code. Each component keeps its own license.
Ikehack embarque le code tiers suivant ; chaque composant garde sa propre licence.

WebView2, sherpa-onnx, espeak-ng, ONNX Runtime and siwis are Windows-only. The Mac app uses WebKit and the system voices.
WebView2, sherpa-onnx, espeak-ng, ONNX Runtime et siwis concernent uniquement Windows. La version Mac utilise WebKit et les voix du système.

| Component | Version | Where | License | Source |
|---|---|---|---|---|
| Bygga (builder, catalog, stage, runtime) | built bundle from usebygga.com, upstream commit of 2026-10-29 or earlier | `Assets/bygga-*.js` | MIT | https://github.com/Nutlope/bygga |
| French translation of the Bygga assembly-step texts | 2026-12-10 | `Assets/i18n/steps-fr.json` | MIT (derived from Bygga's step texts; machine-translated with DeepSeek, then checked automatically) | this repository |
| three.js (bundled inside `bygga-stage.js` / `bygga-builder.js`) | r186 (`three` ^0.186.1) | `Assets/bygga-stage.js`, `Assets/bygga-builder.js` | MIT | https://github.com/mrdoob/three.js |
| Microsoft.Web.WebView2 (NuGet) | 1.0.2903.40 | `WebView2Loader.dll`, `Microsoft.Web.WebView2.*.dll` | Microsoft WebView2 SDK license (BSD-style, redistributable) | https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.2903.40/License |
| sherpa-onnx offline TTS engine (`sherpa-onnx-offline-tts.exe`, run as a separate program) | v1.13.8 | `Voice/` | Apache-2.0 (`licenses/sherpa-onnx-LICENSE.txt`) | https://github.com/k2-fsa/sherpa-onnx |
| espeak-ng (phonemizer built into the sherpa-onnx TTS program) and its data | csukuangfj/espeak-ng @ ed530aa | `Voice/sherpa-onnx-offline-tts.exe`, `Voice/siwis/espeak-ng-data/` | GPL-3.0 (`licenses/espeak-ng-COPYING.txt`) | Source: https://github.com/csukuangfj/espeak-ng/tree/ed530aa113046142eb5115cf2fc9157854d0ffe1 |
| ONNX Runtime | bundled with sherpa-onnx v1.13.8 | `Voice/onnxruntime*.dll` | MIT (`licenses/onnxruntime-LICENSE.txt`) | https://github.com/microsoft/onnxruntime |
| Piper voice “siwis” (fr_FR, medium) | sherpa-onnx `tts-models` release | `Voice/siwis/fr_FR-siwis-medium.onnx` | Voice model: MIT (rhasspy/piper-voices). Training data: SIWIS French Speech Synthesis Database, University of Edinburgh, CC BY 4.0 — https://datashare.is.ed.ac.uk/handle/10283/2353 | https://huggingface.co/rhasspy/piper-voices |
| Microsoft .NET 10 runtime | 10.x | Windows lib / macOS Engine | MIT | https://github.com/dotnet/runtime |

The Bygga bundles are minified build output, not the upstream sources. To review or update
them, start from the upstream repository above.

## Trademarks / Marques

Ikehack is an independent, unofficial project. It is not affiliated with, sponsored or
endorsed by Inter IKEA Systems B.V. or any IKEA company. IKEA and IKEA product names
(KALLAX, BILLY, MALM…) are trademarks of Inter IKEA Systems B.V., used here only to say
which product a model corresponds to. None of the licenses above grants any right in them.

Ikehack est un projet indépendant et non officiel, sans lien avec Inter IKEA Systems B.V.
ni aucune société IKEA. IKEA et les noms de produits IKEA sont des marques d'Inter IKEA
Systems B.V., citées uniquement pour indiquer à quel produit correspond un modèle.

Bygga's own notice: "The MIT license in LICENSE covers Bygga's own code, drawings and
voice clips. It grants no rights in anyone else's trademarks." Catalog rows (names,
product types and sizes) are derived from IKEA's public listings.

---

## Bygga — MIT License

```
MIT License

Copyright (c) 2026 Bygga contributors

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## three.js — MIT License

```
The MIT License

Copyright © 2010-2026 three.js authors

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in
all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
THE SOFTWARE.
```
