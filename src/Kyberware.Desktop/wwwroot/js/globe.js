// Rotujuca zemegula na uvodnej obrazovke — texturovana gula s tienovanim.
//
// Ako to funguje (a preco takto):
//   1. Z pobrezi (js/world-coastlines.js) sa raz vykresli **equirectangular textura** do
//      offscreen platna — modry ocean, zelena pevnina.
//   2. Pre kazdy pixel disku sa **inverznou ortografickou projekciou** zisti, ktore miesto
//      gule tam lezi. Zemepisna sirka aj tienovanie su na pixel konstantne, meni sa len
//      zemepisna dlzka o uhol otocenia — takze sa predpocitaju do poli a v kazdom snimku
//      uz ide len vyhladanie v texture. Preto to bezi plynulo bez WebGL.
//   3. Lambertovo tienovanie (svetlo zlava zhora) dava guli objem a terminator.
//
// Rotovat hotovy 2D render gule nejde — obsahuje len privratenu polovicu. Preto sa gula
// sklada tu a textura je odvodena z realnych pobrezi.
//
// Subor je nacitany raz v index.html a cez MutationObserver obsluhuje aj pred-boot splash,
// aj Blazor komponent (LoadingGlobe.razor), takze markup je v oboch rovnaky.
(() => {
    'use strict';

    const PERIOD_MS = 18000;     // jedna otacka
    const TILT_DEG = 18;         // naklon osi voci divakovi
    const TEX_W = 1024;          // sirka equirectangular textury
    const TEX_H = 512;
    const MARGIN_PX = 4;         // odsadenie gule od okraja platna

    // Paleta gule. Zamerne mimo --kw-* tokenov: zemegula je obrazovy prvok (modra/zelena),
    // nie sucast koralovej UI palety. Farby su [R, G, B].
    const OCEAN = [58, 122, 152];
    const OCEAN_LIGHT = [96, 158, 184];   // vlnky/viry na hladine
    const LAND_WET = [104, 160, 68];      // vlhka zelen
    const LAND_DRY = [190, 189, 108];     // piesocne oblasti (Sahara, Arabia, vnutrozemie)
    const LAND_RIM = [156, 199, 106];     // svetly lem pobrezia — efekt vyrezanej vrstvy
    const ICE = [226, 233, 233];          // polarne ciapky

    const RAD = Math.PI / 180;

    /** Deterministicka permutacna tabulka — rovnaka textura pri kazdom spusteni. */
    function buildPermutation(seed) {
        const table = new Uint8Array(256);
        for (let i = 0; i < 256; i++) {
            table[i] = i;
        }
        let state = seed >>> 0;
        for (let i = 255; i > 0; i--) {
            state = (state * 1664525 + 1013904223) >>> 0;
            const j = (state / 4294967296) * (i + 1) | 0;
            const tmp = table[i];
            table[i] = table[j];
            table[j] = tmp;
        }
        return table;
    }

    const PERM = buildPermutation(20260727);

    /**
     * Value noise periodicka v osi x. Periodicita je nutna — textura sa na guli ovija dokola,
     * bez nej by na 180. poludniku vznikol viditelny sev.
     */
    function noise2d(x, y, periodX) {
        const x0 = Math.floor(x);
        const y0 = Math.floor(y);
        const fx = x - x0;
        const fy = y - y0;
        const ux = fx * fx * (3 - 2 * fx);
        const uy = fy * fy * (3 - 2 * fy);

        const wrap = (xi) => ((xi % periodX) + periodX) % periodX;
        const at = (xi, yi) => PERM[(PERM[wrap(xi) & 255] + (yi & 255)) & 255] / 255;

        const n00 = at(x0, y0);
        const n10 = at(x0 + 1, y0);
        const n01 = at(x0, y0 + 1);
        const n11 = at(x0 + 1, y0 + 1);

        return (n00 * (1 - ux) + n10 * ux) * (1 - uy) + (n01 * (1 - ux) + n11 * ux) * uy;
    }

    /** Fraktalny sucet oktav — u, v su v rozsahu 0..1. */
    function fbm(u, v, baseFreq, octaves) {
        let sum = 0;
        let amp = 1;
        let norm = 0;
        let freq = baseFreq;
        for (let o = 0; o < octaves; o++) {
            sum += amp * noise2d(u * freq, v * freq, freq);
            norm += amp;
            amp *= 0.5;
            freq *= 2;
        }
        return sum / norm;
    }

    function smoothstep(edge0, edge1, x) {
        const t = Math.min(1, Math.max(0, (x - edge0) / (edge1 - edge0)));
        return t * t * (3 - 2 * t);
    }

    /** Equirectangular textura sveta — kresli sa raz, potom sa z nej len vzorkuje. */
    /** Pomocne platno s maskou (biele na ciernom) — vracia cerveny kanal ako Uint8. */
    function renderMask(paint) {
        const canvas = document.createElement('canvas');
        canvas.width = TEX_W;
        canvas.height = TEX_H;
        const ctx = canvas.getContext('2d', { willReadFrequently: true });
        ctx.fillStyle = '#000';
        ctx.fillRect(0, 0, TEX_W, TEX_H);
        ctx.fillStyle = '#fff';
        ctx.strokeStyle = '#fff';
        ctx.lineJoin = 'round';
        paint(ctx);
        return ctx.getImageData(0, 0, TEX_W, TEX_H).data;
    }

    /**
     * Equirectangular textura sveta. Kresli sa raz pri starte a potom sa z nej len vzorkuje.
     * Styl je "vyrezana vrstva": machova zelen s piesocnymi oblastami, svetly lem pobrezia,
     * tien pod pevninou a zvirena hladina oceanu — vsetko proceduralne, ziadny bitmapovy asset.
     */
    function buildTexture() {
        const shapes = window.kwCoastlines || [];
        const landPath = new Path2D();
        for (let i = 0; i < shapes.length; i++) {
            const shape = shapes[i];
            for (let j = 0; j < shape.length; j++) {
                const x = ((shape[j][0] + 180) / 360) * TEX_W;
                const y = ((90 - shape[j][1]) / 180) * TEX_H;
                if (j === 0) {
                    landPath.moveTo(x, y);
                } else {
                    landPath.lineTo(x, y);
                }
            }
            landPath.closePath();
        }

        const land = renderMask((ctx) => ctx.fill(landPath));
        const rim = renderMask((ctx) => {
            ctx.lineWidth = 7;
            ctx.stroke(landPath);
        });
        const drop = renderMask((ctx) => {
            ctx.translate(0, 5);
            ctx.fill(landPath);
        });

        const out = new Uint8ClampedArray(TEX_W * TEX_H * 4);

        for (let py = 0; py < TEX_H; py++) {
            const v = (py + 0.5) / TEX_H;
            const lat = 90 - v * 180;
            const absLat = Math.abs(lat);

            // Piesocne pasma okolo obratnikov; sum ich rozbije, aby nevznikol pravidelny pruh.
            const aridBand = Math.exp(-Math.pow((absLat - 24) / 13, 2));
            const polar = smoothstep(72, 88, absLat) * 0.92;

            for (let px = 0; px < TEX_W; px++) {
                const i = py * TEX_W + px;
                const u = (px + 0.5) / TEX_W;

                const landAmount = land[i * 4] / 255;
                let r;
                let g;
                let b;

                if (landAmount > 0.02) {
                    // Machovy povrch: hruba mozaika + jemne vlakna.
                    const patch = fbm(u, v, 8, 4);
                    const fiber = fbm(u, v, 64, 2);
                    const arid = Math.min(1, aridBand * (0.45 + 0.9 * fbm(u, v, 6, 3)) * 1.6);

                    r = LAND_WET[0] + (LAND_DRY[0] - LAND_WET[0]) * arid;
                    g = LAND_WET[1] + (LAND_DRY[1] - LAND_WET[1]) * arid;
                    b = LAND_WET[2] + (LAND_DRY[2] - LAND_WET[2]) * arid;

                    const tone = 0.82 + 0.36 * patch + 0.12 * (fiber - 0.5);
                    r *= tone;
                    g *= tone;
                    b *= tone;

                    // Svetly lem tesne pri pobrezi — pevnina potom vyzera ako vyrezana vrstva.
                    const rimAmount = (rim[i * 4] / 255) * landAmount;
                    if (rimAmount > 0.02) {
                        r += (LAND_RIM[0] - r) * rimAmount * 0.72;
                        g += (LAND_RIM[1] - g) * rimAmount * 0.72;
                        b += (LAND_RIM[2] - b) * rimAmount * 0.72;
                    }
                } else {
                    // Hladina: vrstevnicove viry z toho isteho sumu (efekt "odtlacku prsta").
                    const swell = fbm(u, v, 5, 4);
                    const rings = Math.abs(((swell * 15) % 1) - 0.5) * 2;
                    const lineAmount = (1 - smoothstep(0.5, 0.92, rings)) * 0.45;

                    r = OCEAN[0] + (OCEAN_LIGHT[0] - OCEAN[0]) * lineAmount;
                    g = OCEAN[1] + (OCEAN_LIGHT[1] - OCEAN[1]) * lineAmount;
                    b = OCEAN[2] + (OCEAN_LIGHT[2] - OCEAN[2]) * lineAmount;

                    // Vrhnuty tien pod pevninou (maska posunuta nadol) — pocit vysky.
                    const shadow = (drop[i * 4] / 255) * (1 - landAmount);
                    if (shadow > 0.02) {
                        const k = 1 - 0.32 * shadow;
                        r *= k;
                        g *= k;
                        b *= k;
                    }
                }

                // Polarne ciapky — plynuly prechod do ladu.
                if (polar > 0) {
                    r += (ICE[0] - r) * polar;
                    g += (ICE[1] - g) * polar;
                    b += (ICE[2] - b) * polar;
                }

                const p = i * 4;
                out[p] = r;
                out[p + 1] = g;
                out[p + 2] = b;
                out[p + 3] = 255;
            }
        }

        return out;
    }

    let texture = null;

    /**
     * Predpocita pre kazdy pixel disku riadok textury (sirka), posun v stlpci (dlzka)
     * a tienovanie. Zavisi len od velkosti platna, nie od uhla otocenia.
     */
    function precompute(size) {
        const cx = size / 2;
        const cy = size / 2;
        const radius = size / 2 - MARGIN_PX;
        const tilt = TILT_DEG * RAD;
        const sinTilt = Math.sin(tilt);
        const cosTilt = Math.cos(tilt);

        const count = size * size;
        const rowOffset = new Int32Array(count);   // index riadku textury * TEX_W
        const lonFrac = new Float32Array(count);   // podiel dlzky v texture (0..1) bez rotacie
        const shade = new Float32Array(count);
        const alpha = new Float32Array(count);

        // Svetlo zlava zhora, mierne spredu.
        const lightLen = Math.sqrt(0.55 * 0.55 + 0.5 * 0.5 + 0.67 * 0.67);
        const lx = -0.55 / lightLen;
        const ly = 0.5 / lightLen;
        const lz = 0.67 / lightLen;

        for (let py = 0; py < size; py++) {
            for (let px = 0; px < size; px++) {
                const index = py * size + px;
                const x = (px + 0.5 - cx) / radius;
                const y = (py + 0.5 - cy) / radius;
                const rho2 = x * x + y * y;

                if (rho2 >= 1) {
                    alpha[index] = 0;
                    continue;
                }

                // Mekky okraj — utlmi zubatost na obvode.
                const rho = Math.sqrt(rho2);
                alpha[index] = Math.min(1, (1 - rho) * radius);

                const z = Math.sqrt(1 - rho2);       // normala smerom k divakovi
                const sinC = rho;
                const cosC = z;

                // Inverzna ortograficka projekcia (stred v [0, TILT]).
                const lat = rho === 0
                    ? tilt
                    : Math.asin(cosC * sinTilt + (y * -1 * sinC * cosTilt) / rho);
                const lon = Math.atan2(
                    x * sinC,
                    rho * cosC * cosTilt + y * sinC * sinTilt,
                );

                rowOffset[index] = Math.min(
                    TEX_H - 1,
                    Math.max(0, Math.floor(((90 - lat / RAD) / 180) * TEX_H)),
                ) * TEX_W;

                let frac = (lon / RAD + 180) / 360;
                frac -= Math.floor(frac);
                lonFrac[index] = frac;

                // Lambert + vysoky ambient: gula ma mat objem, ale ostat svetla ako predloha
                // (nie dramaticky terminator s cielou tmavou polovicou).
                const diffuse = x * lx + (-y) * ly + z * lz;
                shade[index] = 0.62 + 0.42 * Math.max(0, diffuse);
            }
        }

        return { size, rowOffset, lonFrac, shade, alpha };
    }

    function render(ctx, cache, image, lon0Frac) {
        const { size, rowOffset, lonFrac, shade, alpha } = cache;
        const pixels = image.data;

        for (let i = 0, p = 0; i < alpha.length; i++, p += 4) {
            const a = alpha[i];
            if (a === 0) {
                pixels[p + 3] = 0;
                continue;
            }

            let frac = lonFrac[i] + lon0Frac;
            if (frac >= 1) {
                frac -= 1;
            }

            const t = (rowOffset[i] + ((frac * TEX_W) | 0)) * 4;
            const s = shade[i];

            pixels[p] = texture[t] * s;
            pixels[p + 1] = texture[t + 1] * s;
            pixels[p + 2] = texture[t + 2] * s;
            pixels[p + 3] = a * 255;
        }

        ctx.putImageData(image, 0, 0);
    }

    const started = new WeakSet();

    function start(canvas) {
        if (started.has(canvas)) {
            return;
        }
        started.add(canvas);

        const ctx = canvas.getContext('2d');
        if (!ctx) {
            return;
        }

        if (texture === null) {
            texture = buildTexture();
        }

        let cache = null;
        let image = null;

        const frame = (lon0Frac) => {
            const dpr = window.devicePixelRatio || 1;
            const size = Math.round((canvas.clientWidth || 200) * dpr);
            if (size <= 0) {
                return;
            }

            if (cache === null || cache.size !== size) {
                canvas.width = size;
                canvas.height = size;
                cache = precompute(size);
                image = ctx.createImageData(size, size);
            }

            render(ctx, cache, image, lon0Frac);
        };

        if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
            frame(0);
            return;
        }

        const begin = performance.now();
        const tick = (now) => {
            // Odpojene platno (Blazor vymenil splash za komponent) — slucku ukoncime.
            if (!canvas.isConnected) {
                started.delete(canvas);
                return;
            }
            const elapsed = (now - begin) % PERIOD_MS;
            frame(elapsed / PERIOD_MS);
            requestAnimationFrame(tick);
        };
        requestAnimationFrame(tick);
    }

    function scan() {
        document.querySelectorAll('canvas.kw-globe').forEach(start);
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', scan);
    } else {
        scan();
    }

    new MutationObserver(scan).observe(document.documentElement, { childList: true, subtree: true });
})();
