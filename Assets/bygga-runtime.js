// Ikehack — Bygga Standalone Runtime Shim & Hardware/Tool Vector Renderer
(function () {
  "use strict";

  const modules = {};

  // Module 35818: 3D Euler rotation math & bounding utilities used by Builder (66598) & Stage (80090)
  modules[35818] = (function () {
    function rx(e, s) {
      const t = Math.cos(s), i = Math.sin(s);
      return [e[0], e[1] * t - e[2] * i, e[1] * i + e[2] * t];
    }
    function ry(e, s) {
      const t = Math.cos(s), i = Math.sin(s);
      return [e[0] * t + e[2] * i, e[1], -e[0] * i + e[2] * t];
    }
    function rz(e, s) {
      const t = Math.cos(s), i = Math.sin(s);
      return [e[0] * t - e[1] * i, e[0] * i + e[1] * t, e[2]];
    }
    function rotFwd(e, n) {
      return rx(ry(rz(e, n[2]), n[1]), n[0]);
    }
    function rotInv(e, n) {
      return rz(ry(rx(e, -n[0]), -n[1]), -n[2]);
    }
    return {
      n: {
        "+y": [0, 0, 0],
        "-y": [Math.PI, 0, 0],
        "+z": [-Math.PI / 2, 0, 0],
        "-z": [Math.PI / 2, 0, 0],
        "+x": [0, 0, Math.PI / 2],
        "-x": [0, 0, -Math.PI / 2]
      },
      O: (e, s, t) => Math.min(t, Math.max(s, e)),
      S: rotFwd,
      f: function (e, s, t) {
        return rotInv([e[0] - s[0], e[1] - s[1], e[2] - s[2]], t);
      },
      H: function (e, s, t) {
        const i = rotFwd(e, t);
        return [i[0] + s[0], i[1] + s[1], i[2] + s[2]];
      },
      q: rotInv
    };
  })();

  function registerChunk(chunk) {
    if (!Array.isArray(chunk)) return;
    const fn = chunk[chunk.length - 1];
    const defaultId = chunk[1];
    if (typeof fn === "function") {
      fn({
        i: function (id) {
          return modules[id];
        },
        s: function (arr, modId) {
          const targetId = modId !== undefined ? modId : defaultId;
          const out = modules[targetId] || (modules[targetId] = {});
          for (let k = 0; k < arr.length; k += 3) {
            const key = arr[k];
            const getter = arr[k + 1];
            const val = arr[k + 2];
            if (typeof getter === "function") {
              Object.defineProperty(out, key, { get: getter, enumerable: true, configurable: true });
            } else {
              out[key] = val;
            }
          }
        }
      });
    }
  }

  const existing = globalThis.TURBOPACK;
  globalThis.TURBOPACK = {
    push: registerChunk
  };
  if (Array.isArray(existing)) {
    existing.forEach(registerChunk);
  }

  window.__BYGGA_MODULES__ = modules;
  window.__BYGGA_REQUIRE__ = function (id) {
    return modules[id];
  };

  // Technical SVG generator for IKEA 33 hardware types
  function threadPath(x0, x1, r, pitch) {
    let d = `M${x0} ${-r}`;
    let up = true;
    for (let x = x0 + pitch / 2; x <= x1 + 0.01; x += pitch / 2) {
      d += ` L${Math.min(x, x1)} ${up ? -(0.78 * r) : -r}`;
      up = !up;
    }
    d += ` L${x1} ${r}`;
    up = true;
    for (let x = x1 - pitch / 2; x >= x0 - 0.01; x -= pitch / 2) {
      d += ` L${Math.max(x, x0)} ${up ? 0.78 * r : r}`;
      up = !up;
    }
    return d + " Z";
  }

  window.renderHardwareSvg = function (kind, len, dia, fit = 44) {
    const n = len || 30;
    const h = dia || 8;
    const r = h / 2;
    const metal = "#e3e5e7";
    const wood = "#f1e2c3";
    const plastic = "#f4f4f1";
    const stroke = 'stroke="currentColor" stroke-width="1.4" vector-effect="non-scaling-stroke" stroke-linejoin="round" stroke-linecap="round"';
    const thin = 'stroke="currentColor" stroke-width="0.9" vector-effect="non-scaling-stroke" opacity="0.55" stroke-linecap="round"';

    let w = n, hh = h, body = "";
    switch (kind) {
      case "dowel": {
        w = n; hh = h;
        body = `<rect x="0" y="${-r}" width="${n}" height="${h}" rx="${0.55 * r}" fill="${wood}" ${stroke}/>` +
          [-r / 2, 0, r / 2].map(y => `<path d="M${0.45 * h} ${y} H${n - 0.45 * h}" ${thin}/>`).join("");
        break;
      }
      case "camScrew": {
        w = 35; hh = 8;
        body = `<path d="${threadPath(0, 11, 2.9, 1.4)}" fill="${metal}" ${stroke}/>` +
          `<rect x="11" y="-3.8" width="1.6" height="7.6" rx="0.6" fill="${metal}" ${stroke}/>` +
          `<rect x="12.6" y="-2.2" width="15.6" height="4.4" fill="${metal}" ${stroke}/>` +
          `<circle cx="31.4" cy="0" r="3.6" fill="${metal}" ${stroke}/>`;
        break;
      }
      case "cam": {
        w = 15; hh = 16;
        body = `<g transform="translate(0 -4)">` +
          `<path d="M0 0 V9.5 A7.5 3.2 0 0 0 15 9.5 V0" fill="${metal}" ${stroke}/>` +
          `<ellipse cx="7.5" cy="0" rx="7.5" ry="3.2" fill="#f2f3f4" ${stroke}/>` +
          `<path d="M3.4 -1.1 L11.6 1.1" ${stroke} stroke-width="2"/>` +
          `</g>`;
        break;
      }
      case "screw": {
        const head = Math.max(1.05 * h, 3.4);
        w = n + 2; hh = 2 * head;
        let threads = "";
        for (let x = 3.4; x < n - 3; x += 2.2) {
          threads += `<path d="M${x} ${-0.9 * r} L${x + 0.9} ${0.9 * r}" ${thin}/>`;
        }
        body = `<path d="M2 ${-0.9 * r} H${n - 1.5} L${n + 1.6} 0 L${n - 1.5} ${0.9 * r} H2 Z" fill="${metal}" ${stroke}/>` +
          threads +
          `<path d="M2 ${-head} C0.4 ${-head} 0 ${-0.6 * head} 0 0 C0 ${0.6 * head} 0.4 ${head} 2 ${head} Z" fill="${metal}" ${stroke}/>`;
        break;
      }
      case "nail": {
        w = n; hh = 3.4 * h;
        body = `<path d="M0.8 ${-r} H${n - 1.8} L${n} 0 L${n - 1.8} ${r} H0.8 Z" fill="${metal}" ${stroke}/>` +
          `<rect x="0" y="${-1.7 * h}" width="1.1" height="${3.4 * h}" fill="${metal}" ${stroke}/>`;
        break;
      }
      case "bolt": {
        const head = 0.85 * h;
        const t0 = 5 + 0.45 * n;
        w = n + 5; hh = 2 * head;
        body = `<rect x="5" y="${-r}" width="${t0 - 5}" height="${h}" fill="${metal}" ${stroke}/>` +
          `<path d="${threadPath(t0, n + 5, r, 1.4)}" fill="${metal}" ${stroke}/>` +
          `<rect x="0" y="${-head}" width="5.2" height="${2 * head}" rx="1" fill="${metal}" ${stroke}/>`;
        break;
      }
      default: {
        w = Math.max(18, Math.min(48, n));
        hh = Math.max(8, Math.min(20, h));
        body = `<rect x="0" y="${-hh / 2}" width="${w}" height="${hh}" rx="2" fill="${plastic}" ${stroke}/>`;
        break;
      }
    }
    const pad = 2;
    const vw = w + 2 * pad;
    const vh = hh + 2 * pad;
    const scale = fit / Math.max(vw, 1.15 * vh);
    return `<svg viewBox="${-pad} ${-hh / 2 - pad} ${vw} ${vh}" width="${Math.round(vw * scale)}" height="${Math.round(vh * scale)}" overflow="visible" aria-hidden="true">${body}</svg>`;
  };
})();
