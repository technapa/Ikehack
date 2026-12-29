(function () {
  "use strict";

  const req = window.__BYGGA_REQUIRE__;
  if (!req) {
    console.error("Runtime Bygga introuvable.");
    return;
  }

  const catalogMod = req(18687);
  const customMod = req(65721);
  const builderMod = req(66598);
  const stageMod = req(80090);

  const ALL_PRODUCTS = catalogMod.z || [];
  const ARCHETYPES = customMod.g || [];

  const ARCHETYPE_LABELS_FR = {
    cube: "Étagère à cases (type KALLAX / EKET)",
    bookcase: "Bibliothèque (type BILLY / GERSBY)",
    open: "Étagère ouverte (type IVAR / HEJNE)",
    chest: "Commode à tiroirs (type MALM / KULLEN)",
    nightstand: "Table de chevet (type HEMNES / SONGESAND)",
    desk: "Bureau / Poste de travail (type MICKE / LAGKAPTEN)",
    wardrobe: "Armoire penderie (type PAX / KLEPPSTAD)",
    cabinet: "Buffet & Vitrine (type HAVSTA / HAUGA)",
    shoe: "Meuble à chaussures (type TRONES / STÄLL)",
    tv: "Banc TV & Multimédia (type BESTÅ / LACK TV)",
    dining: "Table à manger (type LISABO / INGATORP)",
    coffee: "Table basse (type LACK / LISTERBY)",
    bed: "Cadre de lit (type MALM / NEIDEN)",
    sofa: "Canapé & Structure assise (type KIVIK / LANDSKRONA)",
    corner: "Canapé d'angle",
    chair: "Chaise (type STEFAN / INGOLF)",
    office: "Fauteuil de bureau (type MARKUS)",
    stool: "Tabouret / Marchepied (type MARIUS / KYRRE)",
    bench: "Banc (type ÄPPLARÖ / NORRÅKER)"
  };

  const MATERIAL_LABELS_FR = {
    board: "Panneau mélaminé / alvéolaire",
    back: "Panneau de fond HDF 3 mm",
    metal: "Acier thermolaqué",
    wood: "Bois massif (Pin / Bouleau)",
    glass: "Verre trempé",
    fabric: "Textile / Garnissage"
  };

  const state = {
    categoryFilter: "all",
    searchQuery: "",
    originalSpec: null,
    currentSpec: null,
    currentKind: "cube",
    currentPlan: null,
    viewMode: "intro", // "intro" | "layout" | "step" | "part" | "done"
    stepIndex: 0,
    isolatedPartId: null,
    isPaused: false,
    speed: 1.0,
    lastExportFilePath: null
  };

  let stage = null;

  function getSpecDims(spec) {
    if (!spec) return [77, 77, 39];
    if (spec.size && typeof spec.size.w === "number") {
      return [spec.size.w, spec.size.h, spec.size.d];
    }
    if (Array.isArray(spec.dims) && spec.dims.length >= 3) {
      return spec.dims;
    }
    return [77, 77, 39];
  }

  function inferKindFromSpec(spec, catalogEntry) {
    if (catalogEntry && catalogEntry.kind) return catalogEntry.kind;
    if (spec && spec.kind) return spec.kind;
    if (!spec) return "cube";
    if (spec.shelf) return spec.shelf.style === "grid" ? "cube" : "bookcase";
    if (spec.drawers) return spec.size && spec.size.w <= 52 ? "nightstand" : "chest";
    if (spec.cabinet) {
      if (spec.cabinet.fronts === "tilt") return "shoe";
      if (spec.size && spec.size.h >= 170) return "wardrobe";
      if (spec.size && spec.size.h <= 65 && spec.size.w >= 100) return "tv";
      return "cabinet";
    }
    if (spec.table) {
      if (spec.size && spec.size.h <= 55) return "coffee";
      return "desk";
    }
    if (spec.bed) return "bed";
    if (spec.sofa) return spec.sofa.corner ? "corner" : "sofa";
    if (spec.seat) return spec.seat.kind || "chair";
    return "cube";
  }

  // ==================== INITIALISATION ====================
  function init() {
    initStage();
    initArchetypeSelect();
    bindTopbarAndRibbon();
    bindCatalogControls();
    bindStepControls();
    bindRightDockTabs();
    bindParametricControls();
    bindExportControls();
    bindWebViewMessages();
    bindKeyboardShortcuts();

    renderCatalogList();

    // Charger KALLAX 2x2 par défaut
    selectProductBySlug("kallax-2x2");
    window.initWorkshop(() => state.currentSpec);

    // Traduction française des étapes (chargée à part : la notice reste en anglais si le fichier manque).
    loadStepTranslations().then(() => updateStepDock());
  }

  // ==================== TRADUCTION DES ÉTAPES ====================
  // Le moteur Bygga écrit ses étapes en anglais. i18n/steps-fr.json associe chaque modèle de phrase
  // (nombres remplacés par {0}, {1}…) à sa traduction ; un texte absent reste en anglais (et est lu en anglais).
  const stepTranslations = { fr: null };
  const STEP_NUMBER = /\d+(?:\.\d+)?/g;

  async function loadStepTranslations() {
    try {
      const res = await fetch("i18n/steps-fr.json");
      if (res.ok) {
        const map = await res.json();
        if (map && typeof map === "object" && !Array.isArray(map)) stepTranslations.fr = map;
      }
    } catch (e) {
      stepTranslations.fr = null;
    }
  }

  function translateStepText(text) {
    const src = String(text || "");
    const map = stepTranslations.fr;
    if (!src || !map) return { text: src, lang: "en" };
    const numbers = [];
    const key = src.replace(STEP_NUMBER, m => { numbers.push(m); return `{${numbers.length - 1}}`; });
    const fr = Object.prototype.hasOwnProperty.call(map, key) ? map[key] : null;
    if (typeof fr !== "string" || !fr) return { text: src, lang: "en" };
    const out = fr.replace(/\{(\d+)\}/g, (m, i) => numbers[+i] !== undefined ? numbers[+i].replace(".", ",") : m);
    return { text: out, lang: "fr" };
  }

  function setStepText(el, text) {
    const t = translateStepText(text);
    el.textContent = t.text;
    el.dataset.lang = t.lang;
  }

  function initStage() {
    const host = document.getElementById("stage-host");
    host.classList.add("stage");
    stage = new stageMod.Stage(host, {
      interactive: true,
      callout: true,
      labels: true,
      loop: true,
      onHover: function (ref) {
        // Survol 3D
      }
    });
  }

  function initArchetypeSelect() {
    const sel = document.getElementById("param-archetype");
    sel.innerHTML = "";
    ARCHETYPES.forEach(arch => {
      const opt = document.createElement("option");
      opt.value = arch.kind;
      opt.textContent = ARCHETYPE_LABELS_FR[arch.kind] || `${arch.label} (${arch.kind})`;
      sel.appendChild(opt);
    });
  }

  // ==================== SÉLECTION & RECONSTRUCTION 3D ====================
  function selectProductBySlug(slug) {
    const rawEntry = catalogMod.P ? catalogMod.P(slug) : null;
    const enriched = catalogMod.i ? catalogMod.i(slug) : rawEntry;
    if (!enriched) return;

    state.currentKind = inferKindFromSpec(enriched, rawEntry);
    state.originalSpec = JSON.parse(JSON.stringify(enriched));
    state.currentSpec = JSON.parse(JSON.stringify(enriched));
    state.isolatedPartId = null;
    state.stepIndex = 0;
    if (state.viewMode === "part") {
      state.viewMode = "intro";
    }

    rebuildPlanAndRefreshUI(true);
    highlightActiveCatalogItem();
  }

  function rebuildPlanAndRefreshUI() {
    if (!state.currentSpec) return;

    try {
      const plan = builderMod.f(state.currentSpec);
      state.currentPlan = plan;
      stage.setPlan(plan);

      applyViewMode(state.viewMode);

      updateViewportHeader();
      updateParametricControlsFromSpec();
      updateDynamicArchetypeParams();
      updateCadSummary();
      updateBomTab();
      updateStepDock();
      updateStatusbar();
    } catch (err) {
      console.error("Erreur de génération du plan 3D :", err);
    }
  }

  function applyViewMode(mode) {
    state.viewMode = mode;

    ["intro", "layout", "step", "done"].forEach(m => {
      const btn = document.getElementById("mode-" + m);
      if (btn) btn.classList.toggle("active", m === mode);
    });

    const popup = document.getElementById("isolated-part-popup");

    if (mode === "part" && state.isolatedPartId && state.currentPlan) {
      stage.setMode({ kind: "part", ref: state.isolatedPartId });
      const partObj = (state.currentPlan.parts || []).find(p => p.id === state.isolatedPartId);
      if (partObj) {
        const sz = partObj.size || [0, 0, 0];
        document.getElementById("isolated-part-title").textContent =
          `Repère ${partObj.label || partObj.id} — ${partObj.name} (×${partObj.qty})`;
        document.getElementById("isolated-part-sub").textContent =
          `${Math.round(sz[0])} × ${Math.round(sz[1])} × ${Math.round(sz[2])} mm · ${MATERIAL_LABELS_FR[partObj.material] || partObj.material}`;
        popup.classList.add("visible");
      }
    } else {
      state.isolatedPartId = null;
      popup.classList.remove("visible");

      if (mode === "intro") {
        stage.setMode({ kind: "assembled", dims: true });
      } else if (mode === "layout") {
        stage.setMode({ kind: "layout" });
      } else if (mode === "step") {
        const maxStep = Math.max(0, (state.currentPlan?.steps?.length || 1) - 1);
        if (state.stepIndex > maxStep) state.stepIndex = maxStep;
        stage.setMode({ kind: "step", index: state.stepIndex });
      } else if (mode === "done") {
        stage.setMode({ kind: "assembled", turntable: true });
      }
    }

    updateStepDock();
    highlightIsolatedBomItem();
  }

  function isolatePart(partId) {
    state.isolatedPartId = partId;
    applyViewMode("part");
  }

  // ==================== CATALOGUE & FILTRES ====================
  function matchesCategory(item, cat) {
    if (cat === "all") return true;
    const k = item.kind || inferKindFromSpec(item, item);
    if (cat === "cube") return k === "cube";
    if (cat === "bookcase") return ["bookcase", "open", "wallshelf", "bookrow", "shoerack", "divider"].includes(k);
    if (cat === "chest") return ["chest", "nightstand", "shoe", "changing"].includes(k);
    if (cat === "wardrobe") return ["wardrobe", "cabinet", "sideboard", "wallcab", "kitchen", "sliding", "slidecab", "cornerrobe", "cabrow", "mixed"].includes(k);
    if (cat === "tv") return k === "tv";
    if (cat === "desk") return ["desk", "dining", "coffee", "side", "bar", "console", "trolley", "workbench", "cornerdesk", "conftable", "dropleaf", "gateleg", "deskdraw", "boxdesk"].includes(k);
    if (cat === "bed") return ["bed", "cot", "bunk", "loft", "daybed", "sofa", "armchair", "chaise", "corner", "usofa", "section", "chairbed", "pouffe"].includes(k);
    if (cat === "seat") return ["chair", "office", "stool", "bench", "kidschair", "highchair", "lounger", "swivel", "conference", "lounge", "junior", "backbench", "shelfbench"].includes(k);
    return true;
  }

  // ==================== LIEN PRODUIT IKEA ====================
  // Une adresse de page produit contient le nom du meuble, par exemple
  // https://www.ikea.com/fr/fr/p/kallax-etagere-blanc-80275887/ . On en tire une recherche
  // (nom, type de meuble, nombres) du plus précis au plus large. Aucune requête réseau.
  const IKEA_TYPE_WORDS = {
    etagere: "shelving", etageres: "shelving", bibliotheque: "bookcase", commode: "chest",
    chevet: "nightstand", lit: "bed", superpose: "bunk", mezzanine: "loft", berceau: "cot",
    bureau: "desk", armoire: "wardrobe", penderie: "wardrobe", chaise: "chair", fauteuil: "armchair",
    canape: "sofa", tabouret: "stool", buffet: "sideboard", tv: "tv", banc: "bench", pouf: "pouffe",
    desserte: "trolley", coiffeuse: "dressing", lavabo: "wash", cuisine: "kitchen", mural: "wall",
    murale: "wall", angle: "corner", tiroirs: "drawers", tiroir: "drawer", table: "table",
    chaussures: "shoe", vitrine: "cabinet", rangement: "storage",
  };

  function parseIkeaProductLink(text) {
    const m = /(?:^|\/\/|\.)ikea\.[a-z.]+\/(?:[a-z]{2}\/[a-z]{2}\/)?p\/([a-z0-9-]+?)-s?\d{8}\/?(?:[?#].*)?$/i.exec(String(text).trim());
    if (!m) return null;
    const words = normalizeSearch(m[1]).split("-").filter(Boolean);
    const name = words[0];
    if (!name || !/^[a-z]+$/.test(name)) return null;
    const rest = words.slice(1);
    const types = [...new Set(rest.map(w => IKEA_TYPE_WORDS[w] || (/^[a-z]+$/.test(w) && w.length > 3 ? w : null)).filter(Boolean))];
    const known = [...new Set(rest.map(w => IKEA_TYPE_WORDS[w]).filter(Boolean))];
    const numbers = rest.filter(w => /^\d+(x\d+)*$/.test(w));
    const queries = [
      [name, ...known, ...numbers], [name, ...known], [name, ...types], [name],
    ].map(q => q.join(" "));
    return { name, queries: [...new Set(queries)] };
  }

  // Recherche par nom / dimensions : chaque mot doit apparaître (ordre libre),
  // sans tenir compte des majuscules ni des accents (BESTA trouve BESTÅ, 80×202 = 80x202).
  function normalizeSearch(text) {
    return String(text || "").normalize("NFD").replace(/[\u0300-\u036f]/g, "")
      .toLowerCase().replace(/×/g, "x").replace(/(\d)\s*x\s*(?=\d)/g, "$1x");
  }

  function matchesQuery(item, query) {
    const tokens = normalizeSearch(query).split(/\s+/).filter(Boolean);
    if (!tokens.length) return true;
    const [w, h, d] = getSpecDims(item);
    const hay = normalizeSearch(`${item.name} ${item.variant} ${item.category || ""} ${item.kind || ""} ${(item.keywords || []).join(" ")} ${w}x${h} ${w}x${h}x${d}`);
    return tokens.every(t => hay.includes(t));
  }

  function renderCatalogList() {
    const listEl = document.getElementById("catalog-list");
    const filtered = ALL_PRODUCTS.filter(item =>
      matchesCategory(item, state.categoryFilter) && matchesQuery(item, state.searchQuery));

    document.getElementById("catalog-count-badge").textContent = filtered.length.toLocaleString("fr-FR");

    listEl.innerHTML = "";
    const maxRender = Math.min(filtered.length, 250);
    const frag = document.createDocumentFragment();

    for (let i = 0; i < maxRender; i++) {
      const item = filtered[i];
      const [w, h, d] = getSpecDims(item);
      const div = document.createElement("div");
      div.className = "catalog-item" + (state.currentSpec && state.currentSpec.slug === item.slug ? " active" : "");
      div.dataset.slug = item.slug;

      const kindTag = item.kind || item.archetype || "ikea";

      div.innerHTML = `
        <div class="cat-item-top">
          <span class="cat-item-name">${escapeHtml(item.name)}</span>
          <span class="cat-item-dims">${w}×${h}×${d} cm</span>
        </div>
        <div class="cat-item-sub">
          <span style="overflow:hidden;text-overflow:ellipsis;white-space:nowrap;max-width:195px;">${escapeHtml(item.variant)}</span>
          <span class="cat-item-kind">${escapeHtml(kindTag)}</span>
        </div>
      `;

      div.addEventListener("click", () => {
        selectProductBySlug(item.slug);
      });

      frag.appendChild(div);
    }

    if (filtered.length > maxRender) {
      const more = document.createElement("div");
      more.style.padding = "8px";
      more.style.textAlign = "center";
      more.style.color = "var(--muted)";
      more.style.fontSize = "11px";
      more.textContent = `+ ${filtered.length - maxRender} autres modèles (affinez la recherche ci-dessus)`;
      frag.appendChild(more);
    }

    listEl.appendChild(frag);
  }

  function highlightActiveCatalogItem() {
    const items = document.querySelectorAll(".catalog-item");
    items.forEach(el => {
      el.classList.toggle("active", state.currentSpec && el.dataset.slug === state.currentSpec.slug);
    });
  }

  // ==================== EN-TÊTE VIEWPORT & VARIANTES ====================
  function updateViewportHeader() {
    const spec = state.currentSpec;
    const plan = state.currentPlan;
    if (!spec || !plan) return;

    const [w, h, d] = getSpecDims(spec);
    document.getElementById("vp-name").textContent = spec.name || "SUR-MESURE";
    document.getElementById("vp-variant").textContent = spec.variant || "";
    document.getElementById("vp-dims").textContent = `${w} × ${h} × ${d} cm`;

    const totalPanels = (plan.parts || []).reduce((acc, p) => acc + (p.qty || 0), 0);
    const totalHw = (plan.hardware || []).reduce((acc, hw) => acc + (hw.qty || 0), 0);
    document.getElementById("vp-parts-summary").textContent = `${totalPanels} panneaux · ${totalHw} fixations`;

    const strip = document.getElementById("variant-strip");
    strip.innerHTML = "";
    const variants = spec.variants || [];
    if (variants.length > 1) {
      variants.slice(0, 10).forEach(v => {
        const btn = document.createElement("button");
        btn.className = "variant-pill" + (v.slug === spec.slug ? " active" : "");
        btn.textContent = v.label || v.slug;
        btn.title = v.label || v.slug;
        btn.addEventListener("click", () => selectProductBySlug(v.slug));
        strip.appendChild(btn);
      });
    }
  }

  // ==================== CONTRÔLES PAS-À-PAS ====================
  function updateStepDock() {
    const plan = state.currentPlan;
    if (!plan) return;

    const steps = plan.steps || [];
    const totalSteps = steps.length;
    const counterEl = document.getElementById("step-counter-pill");
    const headlineEl = document.getElementById("step-headline");
    const detailEl = document.getElementById("step-detail-text");
    const badgesEl = document.getElementById("step-parts-badges");
    const scrubberEl = document.getElementById("step-scrubber");

    badgesEl.innerHTML = "";
    scrubberEl.innerHTML = "";
    // Textes de l'interface en français par défaut ; setStepText() marque les étapes restées en anglais.
    headlineEl.dataset.lang = "fr";
    detailEl.dataset.lang = "fr";

    steps.forEach((st, idx) => {
      const seg = document.createElement("div");
      seg.className = "step-segment";
      if (state.viewMode === "step") {
        if (idx < state.stepIndex) seg.classList.add("done");
        else if (idx === state.stepIndex) seg.classList.add("current");
      }
      seg.title = `Étape ${idx + 1} : ${translateStepText(st.title).text}`;
      seg.addEventListener("click", () => {
        state.stepIndex = idx;
        applyViewMode("step");
      });
      scrubberEl.appendChild(seg);
    });

    if (state.viewMode === "step" && totalSteps > 0) {
      const st = steps[state.stepIndex] || steps[0];
      counterEl.textContent = `Étape ${state.stepIndex + 1} / ${totalSteps}`;
      if (st.title) setStepText(headlineEl, st.title);
      else { headlineEl.textContent = `Étape ${state.stepIndex + 1}`; headlineEl.dataset.lang = "fr"; }
      setStepText(detailEl, st.body || st.detail || "");

      (st.parts || []).forEach(pRef => {
        const refId = pRef.ref || pRef.id;
        const partDef = (plan.parts || []).find(p => p.id === refId);
        const label = partDef ? `${partDef.label} (${partDef.name})` : refId;
        const chip = document.createElement("span");
        chip.className = "step-part-chip";
        chip.textContent = `Pièce ${label} ×${pRef.qty}`;
        chip.title = "Cliquer pour isoler ce panneau en 3D";
        chip.addEventListener("click", () => isolatePart(refId));
        badgesEl.appendChild(chip);
      });

      (st.hardware || []).forEach(hRef => {
        const refId = hRef.ref || hRef.id;
        const hwInfo = (plan.hardware || []).find(h => h.id === refId);
        const chip = document.createElement("span");
        chip.className = "step-part-chip";
        chip.textContent = `${hwInfo ? hwInfo.name : refId} ×${hRef.qty}`;
        chip.addEventListener("click", () => stage.setHighlight([refId]));
        badgesEl.appendChild(chip);
      });
    } else if (state.viewMode === "layout") {
      counterEl.textContent = "Vue Éclatée";
      headlineEl.textContent = "Inventaire à plat des panneaux et de la quincaillerie";
      detailEl.textContent = "Cliquez sur n'importe quelle étiquette de pièce dans la vue 3D pour l'inspecter ou l'exporter individuellement.";
    } else if (state.viewMode === "part" && state.isolatedPartId) {
      const partDef = (plan.parts || []).find(p => p.id === state.isolatedPartId);
      counterEl.textContent = `Pièce ${partDef ? partDef.label : state.isolatedPartId}`;
      headlineEl.textContent = partDef ? `${partDef.name} — Inspection 3D` : "Inspection géométrique de pièce individuelle";
      detailEl.textContent = "Utilisez les boutons en haut à gauche de la vue 3D pour exporter cette pièce à plat en .STL ou .STEP.";
    } else if (state.viewMode === "done") {
      counterEl.textContent = "Assemblé";
      headlineEl.textContent = `${state.currentSpec.name} — Montage terminé`;
      detailEl.textContent = "Modèle 3D prêt pour l'exportation en .STL (impression 3D) ou .STEP / .PY (Autodesk Fusion 360).";
    } else {
      counterEl.textContent = `Vue & Cotes (${totalSteps} étapes)`;
      headlineEl.textContent = `${state.currentSpec.name} — ${state.currentSpec.variant}`;
      detailEl.textContent = "Cliquez sur « Suivant » pour démarrer le montage animé étape par étape, ou modifiez les dimensions à droite.";
    }
  }

  // ==================== ÉDITEUR PARAMÉTRIQUE ====================
  function updateParametricControlsFromSpec() {
    const spec = state.currentSpec;
    if (!spec) return;

    const kind = state.currentKind || inferKindFromSpec(spec);
    document.getElementById("param-kind-badge").textContent = kind;
    const archSel = document.getElementById("param-archetype");
    if (Array.from(archSel.options).some(o => o.value === kind)) {
      archSel.value = kind;
    }

    const [w, h, d] = getSpecDims(spec);
    document.getElementById("slider-w").value = w;
    document.getElementById("input-w").value = w;
    document.getElementById("lbl-w-mm").textContent = `${Math.round(w * 10)} mm (${w} cm)`;

    document.getElementById("slider-h").value = h;
    document.getElementById("input-h").value = h;
    document.getElementById("lbl-h-mm").textContent = `${Math.round(h * 10)} mm (${h} cm)`;

    document.getElementById("slider-d").value = d;
    document.getElementById("input-d").value = d;
    document.getElementById("lbl-d-mm").textContent = `${Math.round(d * 10)} mm (${d} cm)`;
  }

  function updateDynamicArchetypeParams() {
    const spec = state.currentSpec;
    const container = document.getElementById("dynamic-params-container");
    if (!spec || !container) return;

    container.innerHTML = "";
    const grid = document.createElement("div");
    grid.className = "param-grid";

    const checksDiv = document.createElement("div");
    checksDiv.style.display = "flex";
    checksDiv.style.flexDirection = "column";
    checksDiv.style.gap = "5px";
    checksDiv.style.marginTop = "4px";

    function addObjNumber(targetObj, label, prop, defaultVal, min, max, step) {
      const wrap = document.createElement("div");
      wrap.className = "field-row";
      const val = targetObj[prop] !== undefined ? targetObj[prop] : defaultVal;
      wrap.innerHTML = `
        <div class="field-label"><span>${label}</span></div>
        <input type="number" class="num-input" style="width:100%;" min="${min}" max="${max}" step="${step}" value="${val}" />
      `;
      const input = wrap.querySelector("input");
      input.addEventListener("input", () => {
        const v = parseFloat(input.value);
        if (!isNaN(v) && v >= min && v <= max) {
          targetObj[prop] = v;
          rebuildPlanAndRefreshUI();
        }
      });
      grid.appendChild(wrap);
    }

    function addObjCheck(targetObj, label, prop, defaultBool) {
      const lbl = document.createElement("label");
      lbl.className = "check-row";
      const checked = targetObj[prop] !== undefined ? Boolean(targetObj[prop]) : defaultBool;
      lbl.innerHTML = `<input type="checkbox" ${checked ? "checked" : ""} /><span>${label}</span>`;
      lbl.querySelector("input").addEventListener("change", e => {
        targetObj[prop] = e.target.checked;
        rebuildPlanAndRefreshUI();
      });
      checksDiv.appendChild(lbl);
    }

    if (spec.shelf) {
      if (spec.shelf.style === "grid") {
        addObjNumber(spec.shelf, "Colonnes (cases)", "cols", spec.shelf.cols || 2, 1, 8, 1);
        addObjNumber(spec.shelf, "Rangées (niveaux)", "rows", spec.shelf.rows || 2, 1, 8, 1);
        addObjNumber(spec.shelf, "Épaisseur cadre (mm)", "outer", spec.shelf.outer || 40, 12, 60, 1);
        addObjNumber(spec.shelf, "Épaisseur cloisons (mm)", "inner", spec.shelf.inner || 16, 10, 40, 1);
        addObjCheck(spec.shelf, "Panneau de fond HDF", "back", Boolean(spec.shelf.back));
      } else {
        addObjNumber(spec.shelf, "Tablettes horizontales", "shelves", spec.shelf.shelves ?? 3, 0, 12, 1);
        addObjNumber(spec.shelf, "Épaisseur structure (mm)", "outer", spec.shelf.outer || 18, 12, 50, 1);
        addObjCheck(spec.shelf, "Panneau de fond HDF", "back", Boolean(spec.shelf.back));
        addObjCheck(spec.shelf, "Plinthe basse avant", "plinth", Boolean(spec.shelf.plinth));
        addObjCheck(spec.shelf, "Tablette centrale fixe", "fixedShelf", Boolean(spec.shelf.fixedShelf));
      }
    } else if (spec.drawers) {
      addObjNumber(spec.drawers, "Colonnes de tiroirs", "cols", spec.drawers.cols || 1, 1, 4, 1);
      addObjNumber(spec.drawers, "Tiroirs par colonne", "rows", spec.drawers.rows || 3, 1, 8, 1);
      addObjNumber(spec.drawers, "Épaisseur panneaux (mm)", "thickness", spec.drawers.thickness || 16, 12, 40, 1);
      addObjCheck(spec.drawers, "Plinthe inférieure", "plinth", Boolean(spec.drawers.plinth));
    } else if (spec.cabinet) {
      addObjNumber(spec.cabinet, "Nombre de portes", "doors", spec.cabinet.doors ?? 2, 0, 4, 1);
      addObjNumber(spec.cabinet, "Tablettes internes", "shelves", spec.cabinet.shelves ?? 2, 0, 10, 1);
      addObjNumber(spec.cabinet, "Épaisseur panneaux (mm)", "thickness", spec.cabinet.thickness || 18, 12, 40, 1);
      if (spec.cabinet.drawers !== undefined) {
        addObjNumber(spec.cabinet, "Tiroirs intégrés", "drawers", spec.cabinet.drawers || 0, 0, 6, 1);
      }
      addObjCheck(spec.cabinet, "Tringle penderie", "rail", Boolean(spec.cabinet.rail));
      addObjCheck(spec.cabinet, "Plinthe inférieure", "plinth", Boolean(spec.cabinet.plinth));
    } else if (spec.table) {
      addObjNumber(spec.table, "Épaisseur plateau (mm)", "topThickness", spec.table.topThickness || 28, 12, 60, 1);
      addObjNumber(spec.table, "Section pieds (mm)", "legSize", spec.table.legSize || 40, 18, 90, 1);
      if (spec.table.drawers !== undefined) {
        addObjNumber(spec.table, "Tiroirs sous plateau", "drawers", spec.table.drawers || 0, 0, 5, 1);
      }
      addObjCheck(spec.table, "Tablette inférieure", "shelf", Boolean(spec.table.shelf));
    } else if (spec.bed) {
      addObjNumber(spec.bed, "Largeur couchage (cm)", "mattressW", spec.bed.mattressW || 140, 60, 200, 10);
      addObjNumber(spec.bed, "Longueur couchage (cm)", "mattressL", spec.bed.mattressL || 200, 120, 220, 10);
      addObjNumber(spec.bed, "Nombre de lattes", "slats", spec.bed.slats || 17, 8, 28, 1);
      addObjCheck(spec.bed, "Poutre centrale acier SKORVA", "centerBeam", Boolean(spec.bed.centerBeam));
    } else if (spec.sofa) {
      addObjNumber(spec.sofa, "Places assises", "seats", spec.sofa.seats || 3, 1, 6, 1);
    } else if (spec.seat) {
      addObjNumber(spec.seat, "Hauteur d'assise (cm)", "seatH", spec.seat.seatH || 45, 25, 75, 1);
      addObjCheck(spec.seat, "Accoudoirs", "arms", Boolean(spec.seat.arms));
    }

    container.appendChild(grid);
    if (checksDiv.children.length > 0) {
      container.appendChild(checksDiv);
    }
  }

  function updateCadSummary() {
    const plan = state.currentPlan;
    const box = document.getElementById("cad-summary-box");
    if (!plan || !box) return;

    const partItems = (plan.items || []).filter(i => i.kind === "part");
    const hwItems = (plan.items || []).filter(i => i.kind === "hw" || i.kind === "hardware");
    let totalHoles = 0;
    partItems.forEach(it => {
      if (Array.isArray(it.holes)) totalHoles += it.holes.length;
    });

    const [w, h, d] = getSpecDims(plan.spec);
    box.innerHTML = `
      <div>• <strong>Volume enveloppe :</strong> ${Math.round(w * 10)} × ${Math.round(h * 10)} × ${Math.round(d * 10)} mm</div>
      <div>• <strong>Corps solides B-Rep (STEP) :</strong> ${partItems.length} panneaux indépendants</div>
      <div>• <strong>Quincaillerie 3D :</strong> ${hwItems.length} fixations positionnées</div>
      <div>• <strong>Perçages du plan source :</strong> ${totalHoles} alésages calculés</div>
      <div>• <strong>Séquence de montage :</strong> ${(plan.steps || []).length} étapes animées</div>
    `;
  }

  // ==================== ONGLET NOMENCLATURE & DÉBIT (BOM) ====================
  function updateBomTab() {
    const plan = state.currentPlan;
    if (!plan) return;

    const partsList = document.getElementById("bom-parts-list");
    const hwList = document.getElementById("bom-hw-list");
    document.getElementById("bom-parts-count").textContent = (plan.parts || []).length;
    document.getElementById("bom-hw-count").textContent = (plan.hardware || []).length;

    partsList.innerHTML = "";
    (plan.parts || []).forEach(p => {
      const row = document.createElement("div");
      row.className = "bom-item" + (state.isolatedPartId === p.id ? " isolated" : "");
      row.dataset.partId = p.id;

      const sz = p.size || [0, 0, 0];
      const dimsStr = `${Math.round(sz[0])} × ${Math.round(sz[1])} × ${Math.round(sz[2])} mm`;
      row.innerHTML = `
        <div class="bom-id-badge">${escapeHtml(p.label || p.id)}</div>
        <div class="bom-info">
          <div class="bom-name">${escapeHtml(p.name)} <span style="color:var(--accent);font-weight:700;">×${p.qty}</span></div>
          <div class="bom-meta">${dimsStr} · ${MATERIAL_LABELS_FR[p.material] || p.material}</div>
        </div>
        <div class="bom-actions">
          <button class="btn-mini" data-act="isolate" title="Isoler et inspecter cette pièce en 3D">Vue 3D</button>
          <button class="btn-mini" data-act="stl" title="Exporter cette pièce en .STL">.STL</button>
          <button class="btn-mini" data-act="step" title="Exporter cette pièce en solide .STEP Fusion 360">.STEP</button>
        </div>
      `;

      row.querySelector('[data-act="isolate"]').addEventListener("click", () => {
        if (state.isolatedPartId === p.id && state.viewMode === "part") {
          applyViewMode("intro");
        } else {
          isolatePart(p.id);
        }
      });

      row.querySelector('[data-act="stl"]').addEventListener("click", () => {
        sendExportRequest("export_stl", { onlyPartId: p.id, quick: false });
      });

      row.querySelector('[data-act="step"]').addEventListener("click", () => {
        sendExportRequest("export_step", { onlyPartId: p.id, quick: false });
      });

      partsList.appendChild(row);
    });

    hwList.innerHTML = "";
    (plan.hardware || []).forEach(h => {
      const row = document.createElement("div");
      row.className = "bom-item";
      const svgMarkup = window.renderHardwareSvg ? window.renderHardwareSvg(h.kind || h.id) : "";
      row.innerHTML = `
        <div class="hw-svg-box">${svgMarkup}</div>
        <div class="bom-info">
          <div class="bom-name">${escapeHtml(h.name)} <span style="color:var(--accent);font-weight:700;">×${h.qty}</span></div>
          <div class="bom-meta">${escapeHtml(h.spec || `L=${h.len} mm · Ø=${h.dia} mm`)}</div>
        </div>
        <div class="bom-actions">
          <button class="btn-mini" title="Mettre en surbrillance dans la vue 3D">Repérer</button>
        </div>
      `;
      row.querySelector("button").addEventListener("click", () => {
        stage.setHighlight([h.id]);
      });
      hwList.appendChild(row);
    });
  }

  function highlightIsolatedBomItem() {
    document.querySelectorAll("#bom-parts-list .bom-item").forEach(el => {
      el.classList.toggle("isolated", el.dataset.partId === state.isolatedPartId && state.viewMode === "part");
    });
  }

  // ==================== COMMUNICATION WEBVIEW2 (EXPORT C#) ====================
  function getExportOptionsFromUI(extra) {
    const scaleVal = parseFloat(document.getElementById("export-scale").value) || 1.0;
    const includeHoles = document.getElementById("chk-include-holes").checked;
    const includeHardware = document.getElementById("chk-include-hardware").checked;
    const zUp = document.getElementById("chk-z-up").checked;

    return Object.assign({
      scaleFactor: scaleVal,
      includeHoles: includeHoles,
      includeHardware: includeHardware,
      zUp: zUp,
      onlyPartId: null,
      quick: false
    }, extra || {});
  }

  function sendExportRequest(actionName, extraOpts) {
    if (!state.currentPlan) return;
    const opts = getExportOptionsFromUI(extraOpts);
    const payload = {
      action: actionName,
      plan: state.currentPlan,
      scaleFactor: opts.scaleFactor,
      includeHoles: opts.includeHoles,
      includeHardware: opts.includeHardware,
      zUp: opts.zUp,
      onlyPartId: opts.onlyPartId,
      quick: opts.quick
    };

    if (window.chrome && window.chrome.webview) {
      window.chrome.webview.postMessage(payload);
    }
  }

  // Message dans la barre d'état (texte seul : jamais d'HTML venant de la saisie).
  function showStatusMessage(text, kind) {
    document.getElementById("status-toast").className = "status-toast visible " + (kind === "success" ? "success" : "error");
    document.getElementById("status-toast-msg").textContent = text;
    document.getElementById("status-toast-open").style.display = "none";
  }

  function bindWebViewMessages() {
    if (!window.chrome || !window.chrome.webview) return;

    window.chrome.webview.addEventListener("message", event => {
      const data = typeof event.data === "string" ? JSON.parse(event.data) : event.data;
      if (!data) return;

      if (data.type === "speak_result") {
        onSpeakResult(data);
        return;
      }

      if (data.type === "export_result") {
        const openBtn = document.getElementById("status-toast-open");

        state.lastExportFilePath = data.filePath || null;
        showStatusMessage(data.message || "", data.status === "success" ? "success" : "error");
        openBtn.style.display = state.lastExportFilePath ? "inline-block" : "none";
      }
    });

    document.getElementById("status-toast-open").addEventListener("click", () => {
      if (state.lastExportFilePath && window.chrome && window.chrome.webview) {
        window.chrome.webview.postMessage({
          action: "open_file_location",
          path: state.lastExportFilePath
        });
      }
    });
  }

  // ==================== BINDINGS UI ====================
  function bindTopbarAndRibbon() {
    const codeInput = document.getElementById("article-code-input");
    // Applique une recherche au catalogue et ouvre le premier meuble trouvé (true si trouvé).
    const openFirstMatch = query => {
      state.searchQuery = query;
      document.getElementById("catalog-search").value = query;
      document.getElementById("btn-clear-search").style.display = "flex";
      renderCatalogList();
      const first = document.querySelector(".catalog-item");
      if (!first || !first.dataset.slug) return false;
      document.getElementById("status-toast").classList.remove("visible");
      selectProductBySlug(first.dataset.slug);
      return true;
    };

    const runCodeLookup = () => {
      const val = codeInput.value.trim();
      if (!val) return;

      // Lien de produit IKEA collé : on lit le nom dans l'adresse, sans rien télécharger.
      const link = parseIkeaProductLink(val);
      if (link) {
        if (link.queries.some(openFirstMatch)) return;
        showStatusMessage(`Lien IKEA reconnu (${link.name.toUpperCase()}), mais ce meuble n'est pas dans le catalogue d'Ikehack.`, "error");
        return;
      }

      if (openFirstMatch(val)) return;
      // Aucun résultat : on le dit clairement au lieu de ne rien faire.
      const looksLikeArticleCode = /^\d{3}[.\s-]?\d{3}[.\s-]?\d{2}$/.test(val);
      showStatusMessage(looksLikeArticleCode
        ? "Les codes article seuls ne sont pas reconnus : collez plutôt le lien de la page produit IKEA, ou tapez le nom du meuble (ex : KALLAX)."
        : `Aucun meuble ne correspond à « ${val} ». Essayez un nom (KALLAX, BILLY…), des dimensions (80x202) ou un lien IKEA.`, "error");
    };

    document.getElementById("btn-lookup-code").addEventListener("click", runCodeLookup);
    codeInput.addEventListener("keydown", e => {
      if (e.key === "Enter") runCodeLookup();
    });

    document.getElementById("btn-open-exports-dir").addEventListener("click", () => {
      if (window.chrome && window.chrome.webview) {
        window.chrome.webview.postMessage({ action: "open_exports_folder" });
      }
    });

    document.getElementById("btn-theme-toggle").addEventListener("click", () => {
      const html = document.documentElement;
      const isDark = html.getAttribute("data-theme") === "dark";
      html.setAttribute("data-theme", isDark ? "light" : "dark");
      document.getElementById("theme-label").textContent = isDark ? "Thème Sombre" : "Thème Clair";
      // La fenêtre Windows (barre de titre, fond) suit le thème de la page.
      if (window.chrome && window.chrome.webview) {
        window.chrome.webview.postMessage({ action: "set_theme", dark: !isDark });
      }
    });

    document.getElementById("rbtn-new-custom").addEventListener("click", () => {
      const kind = state.currentKind || "cube";
      const defDims = customMod.O[kind] || [80, 80, 40];
      const newSpec = customMod.N(kind, "SUR-MESURE", ARCHETYPE_LABELS_FR[kind] || "Meuble paramétrique", defDims[0], defDims[1], defDims[2], {});
      state.currentKind = kind;
      state.currentSpec = catalogMod.U ? catalogMod.U(newSpec) : newSpec;
      state.originalSpec = JSON.parse(JSON.stringify(state.currentSpec));
      state.viewMode = "intro";
      rebuildPlanAndRefreshUI();
      switchRightTab("tab-parametric");
    });

    document.getElementById("rbtn-reset-spec").addEventListener("click", () => {
      if (!state.originalSpec) return;
      state.currentSpec = JSON.parse(JSON.stringify(state.originalSpec));
      rebuildPlanAndRefreshUI();
    });

    ["intro", "layout", "step", "done"].forEach(m => {
      document.getElementById("mode-" + m).addEventListener("click", () => {
        applyViewMode(m);
      });
    });

    document.getElementById("rbtn-reset-cam").addEventListener("click", () => {
      if (stage) stage.resetView();
    });

    document.getElementById("rbtn-replay").addEventListener("click", () => {
      if (stage) stage.replay();
    });

    document.getElementById("rbtn-speak").addEventListener("click", () => {
      speakCurrentStep();
    });

    document.getElementById("rbtn-export-stl").addEventListener("click", () => {
      sendExportRequest("export_stl", { quick: false });
    });
    document.getElementById("rbtn-export-zip").addEventListener("click", () => {
      sendExportRequest("export_pack_zip", { quick: false });
    });
    document.getElementById("rbtn-export-step").addEventListener("click", () => {
      sendExportRequest("export_step", { quick: false });
    });
    document.getElementById("rbtn-export-fusion-py").addEventListener("click", () => {
      sendExportRequest("export_fusion_py", { quick: false });
    });
    document.getElementById("rbtn-export-obj").addEventListener("click", () => {
      sendExportRequest("export_obj", { quick: false });
    });

    document.getElementById("btn-export-isolated-stl").addEventListener("click", () => {
      if (state.isolatedPartId) {
        sendExportRequest("export_stl", { onlyPartId: state.isolatedPartId, quick: false });
      }
    });
    document.getElementById("btn-export-isolated-step").addEventListener("click", () => {
      if (state.isolatedPartId) {
        sendExportRequest("export_step", { onlyPartId: state.isolatedPartId, quick: false });
      }
    });
    document.getElementById("btn-exit-isolation").addEventListener("click", () => {
      applyViewMode("intro");
    });
  }

  function bindCatalogControls() {
    const searchInput = document.getElementById("catalog-search");
    const clearBtn = document.getElementById("btn-clear-search");

    searchInput.addEventListener("input", () => {
      state.searchQuery = searchInput.value;
      clearBtn.style.display = state.searchQuery ? "flex" : "none";
      renderCatalogList();
    });

    clearBtn.addEventListener("click", () => {
      searchInput.value = "";
      state.searchQuery = "";
      clearBtn.style.display = "none";
      renderCatalogList();
    });

    document.querySelectorAll("#category-pills .cat-pill").forEach(pill => {
      pill.addEventListener("click", () => {
        document.querySelectorAll("#category-pills .cat-pill").forEach(p => p.classList.remove("active"));
        pill.classList.add("active");
        state.categoryFilter = pill.dataset.cat;
        renderCatalogList();
      });
    });
  }

  function bindStepControls() {
    document.getElementById("btn-prev-step").addEventListener("click", () => {
      if (!state.currentPlan) return;
      if (state.viewMode !== "step") {
        state.stepIndex = 0;
        applyViewMode("step");
        return;
      }
      if (state.stepIndex > 0) {
        state.stepIndex--;
        applyViewMode("step");
      } else {
        applyViewMode("intro");
      }
    });

    document.getElementById("btn-next-step").addEventListener("click", () => {
      if (!state.currentPlan) return;
      const total = (state.currentPlan.steps || []).length;
      if (state.viewMode !== "step") {
        state.stepIndex = 0;
        applyViewMode("step");
        return;
      }
      if (state.stepIndex < total - 1) {
        state.stepIndex++;
        applyViewMode("step");
      } else {
        applyViewMode("done");
      }
    });

    const pauseBtn = document.getElementById("btn-pause-resume");
    pauseBtn.addEventListener("click", () => {
      state.isPaused = !state.isPaused;
      if (stage) stage.setPaused(state.isPaused);
      pauseBtn.textContent = state.isPaused ? "Reprendre" : "Pause";
    });

    const speedSel = document.getElementById("select-speed");
    speedSel.addEventListener("change", () => {
      state.speed = parseFloat(speedSel.value) || 1.0;
      if (stage) stage.setSpeed(state.speed);
    });
  }

  function bindRightDockTabs() {
    document.querySelectorAll(".dock-tab").forEach(tab => {
      tab.addEventListener("click", () => {
        switchRightTab(tab.dataset.tab);
      });
    });
  }

  function switchRightTab(tabId) {
    document.querySelectorAll(".dock-tab").forEach(t => {
      t.classList.toggle("active", t.dataset.tab === tabId);
    });
    document.querySelectorAll(".dock-pane").forEach(p => {
      p.classList.toggle("active", p.id === tabId);
    });
  }

  function bindParametricControls() {
    const archSel = document.getElementById("param-archetype");
    archSel.addEventListener("change", () => {
      if (!state.currentSpec) return;
      const newKind = archSel.value;
      const defDims = customMod.O[newKind] || getSpecDims(state.currentSpec);
      const newSpec = customMod.N(
        newKind,
        state.currentSpec.name || "SUR-MESURE",
        ARCHETYPE_LABELS_FR[newKind] || newKind,
        defDims[0],
        defDims[1],
        defDims[2],
        {}
      );
      state.currentKind = newKind;
      state.currentSpec = catalogMod.U ? catalogMod.U(newSpec) : newSpec;
      rebuildPlanAndRefreshUI();
    });

    function bindDimPair(sliderId, inputId, propName, lblId) {
      const slider = document.getElementById(sliderId);
      const input = document.getElementById(inputId);
      const lbl = document.getElementById(lblId);

      const applyVal = raw => {
        if (!state.currentSpec) return;
        const v = Math.max(15, Math.min(400, Math.round(parseFloat(raw) || 20)));
        slider.value = v;
        input.value = v;
        lbl.textContent = `${v * 10} mm (${v} cm)`;
        if (!state.currentSpec.size) {
          state.currentSpec.size = { w: 77, h: 77, d: 39 };
        }
        state.currentSpec.size[propName] = v;
        rebuildPlanAndRefreshUI();
      };

      slider.addEventListener("input", () => applyVal(slider.value));
      input.addEventListener("change", () => applyVal(input.value));
    }

    bindDimPair("slider-w", "input-w", "w", "lbl-w-mm");
    bindDimPair("slider-h", "input-h", "h", "lbl-h-mm");
    bindDimPair("slider-d", "input-d", "d", "lbl-d-mm");
  }

  function bindExportControls() {
    document.getElementById("btn-card-step").addEventListener("click", () => {
      sendExportRequest("export_step", { quick: false });
    });
    document.getElementById("btn-quick-step").addEventListener("click", () => {
      sendExportRequest("export_step", { quick: true });
    });

    document.getElementById("btn-card-fusion-py").addEventListener("click", () => {
      sendExportRequest("export_fusion_py", { quick: false });
    });
    document.getElementById("btn-quick-fusion-py").addEventListener("click", () => {
      sendExportRequest("export_fusion_py", { quick: true });
    });

    document.getElementById("btn-card-stl").addEventListener("click", () => {
      sendExportRequest("export_stl", { quick: false });
    });
    document.getElementById("btn-quick-stl").addEventListener("click", () => {
      sendExportRequest("export_stl", { quick: true });
    });

    document.getElementById("btn-card-zip").addEventListener("click", () => {
      sendExportRequest("export_pack_zip", { quick: false });
    });
    document.getElementById("btn-card-obj").addEventListener("click", () => {
      sendExportRequest("export_obj", { quick: false });
    });

    document.getElementById("btn-export-bom-csv").addEventListener("click", () => {
      if (!state.currentPlan) return;
      if (window.chrome && window.chrome.webview) {
        window.chrome.webview.postMessage({
          action: "export_bom_csv",
          plan: state.currentPlan
        });
      }
    });
  }

  function bindKeyboardShortcuts() {
    window.addEventListener("keydown", e => {
      if (e.target && ["INPUT", "SELECT", "TEXTAREA"].includes(e.target.tagName)) return;

      if (e.key === "ArrowRight") {
        e.preventDefault();
        document.getElementById("btn-next-step").click();
      } else if (e.key === "ArrowLeft") {
        e.preventDefault();
        document.getElementById("btn-prev-step").click();
      } else if (e.key === "r" || e.key === "R") {
        e.preventDefault();
        if (stage) stage.resetView();
      } else if (e.key === "Escape" && state.viewMode === "part") {
        applyViewMode("intro");
      }
    });
  }

  // Voix : en français, la voix neuronale de l'appli (Voice\, hors ligne) si elle répond, sinon la voix de Windows.
  // Une étape restée en anglais est lue par une voix anglaise locale.
  const voiceState = { requestId: 0, pending: null };

  async function speakWithBrowser(chunks) {
    if (!("speechSynthesis" in window)) return;
    window.speechSynthesis.cancel();
    const id = voiceState.requestId;
    const synth = window.speechSynthesis;
    if (!synth.getVoices().length) {
      await new Promise(resolve => {
        const ready = () => {
          clearTimeout(timer);
          synth.removeEventListener("voiceschanged", ready);
          resolve();
        };
        const timer = setTimeout(ready, 1500);
        synth.addEventListener("voiceschanged", ready);
      });
      if (id !== voiceState.requestId) return;
    }
    const voices = synth.getVoices().filter(v => v.localService === true);
    for (const c of chunks) {
      const utter = new SpeechSynthesisUtterance(c.text);
      utter.lang = c.lang;
      const voice = voices.find(v => v.lang === c.lang) || voices.find(v => v.lang.startsWith(c.lang.slice(0, 2)));
      if (!voice) {
        showStatusMessage("Aucune voix locale disponible pour " + c.lang + ". Installez une voix système pour cette langue.", "error");
        continue;
      }
      utter.voice = voice;
      utter.rate = 1.0;
      window.speechSynthesis.speak(utter);
    }
  }

  function onSpeakResult(data) {
    const pending = voiceState.pending;
    if (!pending || data.requestId !== pending.id) return;
    voiceState.pending = null;
    if (!data.ok) speakWithBrowser(pending.chunks);
  }

  function speakCurrentStep() {
    if (!state.currentPlan) return;
    const id = ++voiceState.requestId;
    voiceState.pending = null;
    if ("speechSynthesis" in window) window.speechSynthesis.cancel();

    // Chaque texte est lu avec une voix de sa langue (français traduit, sinon anglais d'origine).
    const parts = ["step-headline", "step-detail-text"]
      .map(id => document.getElementById(id))
      .filter(el => el && el.textContent.trim())
      .map(el => ({ text: el.textContent.trim(), lang: el.dataset.lang === "en" ? "en-US" : "fr-FR" }));
    const chunks = [];
    for (const p of parts) {
      const last = chunks[chunks.length - 1];
      if (last && last.lang === p.lang) last.text += ". " + p.text;
      else chunks.push({ ...p });
    }
    if (!chunks.length) return;

    const host = window.chrome && window.chrome.webview;
    if (host && chunks.every(c => c.lang === "fr-FR")) {
      voiceState.pending = { id, chunks };
      host.postMessage({ action: "speak", text: chunks.map(c => c.text).join(" "), requestId: id });
      return;
    }
    if (host) host.postMessage({ action: "stop_speaking" });
    speakWithBrowser(chunks);
  }

  function updateStatusbar() {
    if (!state.currentSpec || !state.currentPlan) return;
    const [w, h, d] = getSpecDims(state.currentSpec);
    document.getElementById("status-model-slug").textContent =
      `Modèle : ${state.currentSpec.slug || "sur-mesure"} (${w}×${h}×${d} cm)`;

    const pCount = (state.currentPlan.items || []).filter(i => i.kind === "part").length;
    const hCount = (state.currentPlan.items || []).filter(i => i.kind === "hw" || i.kind === "hardware").length;
    document.getElementById("status-geometry-stats").textContent =
      `Corps 3D : ${pCount} panneaux | Quincaillerie : ${hCount} pcs | Étapes : ${(state.currentPlan.steps || []).length}`;
  }

  function escapeHtml(str) {
    return String(str || "")
      .replace(/&/g, "&amp;")
      .replace(/</g, "&lt;")
      .replace(/>/g, "&gt;")
      .replace(/"/g, "&quot;");
  }

  if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", init);
  } else {
    init();
  }
})();
