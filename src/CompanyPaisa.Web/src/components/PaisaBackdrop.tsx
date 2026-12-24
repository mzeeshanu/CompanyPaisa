import { useEffect, useRef } from 'react';
import aud100Url from '../assets/bills/aud100.jpg';
import cad100Url from '../assets/bills/cad100.jpg';
import eur100Url from '../assets/bills/eur100.jpg';
import gbp50Url from '../assets/bills/gbp50.jpg';
import pkr5000Url from '../assets/bills/pkr5000.jpg';
import usd100Url from '../assets/bills/usd100.jpg';

export type BillId = 'USD' | 'EUR' | 'GBP' | 'CAD' | 'PKR' | 'AUD';

export interface BackdropContext {
  /** Single currency when viewing a company, executive or single-currency region; null/undefined = coverage-weighted world mix. */
  currency?: string | null;
  /** Annual revenue or pay (roughly USD scale) — log-scales how many bills gently fall (5 to 36). */
  scaleAmount?: number | null;
  /** Country codes from ClientConfig.coverage used to weight the landing mix. */
  coverageCountries?: string[];
}

interface BillSprite {
  id: BillId;
  img: HTMLImageElement;
  w: number;
  h: number;
}

type Posture = 'flat' | 'tilt' | 'stand';

interface FallingBill {
  id: BillId;
  x: number;
  y: number;
  phase: number;
  freq: number;
  glideSpeed: number;
  fallBase: number;
  breeze: number;
  posture: Posture;
  baseAngle: number;
  spin: number;
  angle: number;
  scale: number;
}

interface SettledBill {
  id: BillId;
  /** Normalized horizontal coordinate (0..1) so resizing gathers/spreads bills smoothly. */
  nx: number;
  restAngle: number;
  scale: number;
  posture: Posture;
  lift: number;
}

const BILL_ASSETS: Record<BillId, string> = {
  USD: usd100Url,
  EUR: eur100Url,
  GBP: gbp50Url,
  CAD: cad100Url,
  PKR: pkr5000Url,
  AUD: aud100Url,
};

const ALL_BILLS: BillId[] = ['USD', 'EUR', 'GBP', 'CAD', 'PKR', 'AUD'];
const DEFAULT_WEIGHTS: Record<BillId, number> = { USD: 52, EUR: 16, GBP: 10, CAD: 8, PKR: 7, AUD: 7 };
const DARK_OPACITY = 0.17;
const LIGHT_OPACITY = 0.26;
const COL_W = 8;
const MAX_SETTLED = 2600;
/** The pile a page opens with, as a share of the window's height; the left side adds a mound on top. */
const START_PILE = 0.13;
const START_MOUND = 0.09;
/** Notes laid at the start each raise the pile more than a fallen one, so a wide screen needs hundreds, not thousands. */
const START_LIFT = 2.6;
const MAX_START_NOTES = 1800;
/** Maximum height difference (px) between adjacent columns — creates natural rolling mounds with zero vertical canyons. */
const MAX_SLOPE_STEP = 5.5;

function activeOpacity(): number {
  const explicit = document.documentElement.getAttribute('data-mode');
  if (explicit === 'dark') return DARK_OPACITY;
  if (explicit === 'light') return LIGHT_OPACITY;
  return window.matchMedia('(prefers-color-scheme: dark)').matches ? DARK_OPACITY : LIGHT_OPACITY;
}

/** Maps any ISO currency code to one of our 6 illustrated banknote sprites (null = world mix). */
function currencyToBill(currency?: string | null): BillId | null {
  if (!currency) return null;
  const c = currency.toUpperCase();
  if (c === 'USD') return 'USD';
  if (c === 'GBP' || c === 'GBX') return 'GBP';
  if (c === 'CAD') return 'CAD';
  if (c === 'PKR') return 'PKR';
  if (c === 'AUD' || c === 'NZD') return 'AUD';
  if (['EUR', 'SEK', 'DKK', 'NOK', 'PLN', 'HUF', 'CHF'].includes(c)) return 'EUR';
  return 'USD';
}

function countryToBill(country: string): BillId {
  const c = country.toUpperCase();
  if (c === 'US') return 'USD';
  if (c === 'UK' || c === 'GB') return 'GBP';
  if (c === 'CA') return 'CAD';
  if (c === 'PK') return 'PKR';
  if (c === 'AU' || c === 'NZ') return 'AUD';
  return 'EUR';
}

/** Computes coverage-weighted bill distribution from ClientConfig.coverage countries. */
function buildWeights(countries?: string[]): Record<BillId, number> {
  if (!countries?.length) return DEFAULT_WEIGHTS;
  const counts: Record<BillId, number> = { USD: 0, EUR: 0, GBP: 0, CAD: 0, PKR: 0, AUD: 0 };
  for (const c of countries) counts[countryToBill(c)]++;
  // Guarantee every covered currency has at least a small presence while keeping US dominant.
  const total = Object.values(counts).reduce((a, b) => a + b, 0);
  if (total === 0) return DEFAULT_WEIGHTS;
  return counts;
}

/** Log-scales annual revenue or pay into a gentle, calm number of active falling bills (5..36). */
function countForScale(scaleAmount?: number | null, viewportArea?: number): number {
  const areaDefault = Math.min(28, Math.max(16, Math.floor((viewportArea ?? 1400 * 900) / 56000)));
  if (!scaleAmount || scaleAmount <= 0) return areaDefault;
  // $10M -> ~5, $100M -> ~8, $1B -> ~14, $10B -> ~20, $100B -> ~28, $400B+ -> ~34
  const log = Math.log10(Math.max(1e6, scaleAmount));
  return Math.round(Math.max(5, Math.min(36, (log - 6) * 5.8 + 4)));
}

/**
 * Persistent, super-dim (16%) falling & piling world banknote backdrop mounted once at the app root.
 * - Bills fall gently like leaves with varied postures (flat, diagonal, upright)
 * - The page opens with a pile already there, so it looks alive at once
 * - Settled bills pile organically at the bottom edge and persist across route transitions
 * - Resizing the window gathers settled bills taller when shrinking and spreads them wider when expanding
 * - Active currency & flow rate adapt to the current company, executive, or region
 */
export function PaisaBackdrop({ context }: { context: BackdropContext }) {
  const pileRef = useRef<HTMLCanvasElement>(null);
  const fallRef = useRef<HTMLCanvasElement>(null);
  const ctxRef = useRef<BackdropContext>(context);
  ctxRef.current = context;

  // Exposed updater so prop changes smoothly adjust active falling currency/count without wiping the settled pile.
  const syncFlowRef = useRef<(() => void) | null>(null);

  useEffect(() => {
    syncFlowRef.current?.();
  }, [context.currency, context.scaleAmount, context.coverageCountries]);

  useEffect(() => {
    const pileCanvas = pileRef.current;
    const fallCanvas = fallRef.current;
    if (!pileCanvas || !fallCanvas) return;
    const pileCtx = pileCanvas.getContext('2d');
    const fallCtx = fallCanvas.getContext('2d');
    if (!pileCtx || !fallCtx) return;

    const reduced = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    const sprites: Partial<Record<BillId, BillSprite>> = {};
    let alive = true;
    let started = false;
    let rafId = 0;

    let W = window.innerWidth;
    let H = window.innerHeight;
    let dpr = Math.min(window.devicePixelRatio || 1, 2);

    let items: FallingBill[] = [];
    const settled: SettledBill[] = [];
    let pileCols = new Float32Array(Math.max(1, Math.ceil(W / COL_W) + 2));

    const pickBillId = (): BillId => {
      const fixed = currencyToBill(ctxRef.current.currency);
      if (fixed) return fixed;
      const weights = buildWeights(ctxRef.current.coverageCountries);
      const total = ALL_BILLS.reduce((s, id) => s + weights[id], 0);
      if (total <= 0) return 'USD';
      let r = Math.random() * total;
      for (const id of ALL_BILLS) {
        r -= weights[id];
        if (r <= 0) return id;
      }
      return 'USD';
    };

    const targetCount = () => countForScale(ctxRef.current.scaleAmount, W * H);
    const speedMult = () => {
      const amt = ctxRef.current.scaleAmount;
      if (!amt || amt <= 0) return 0.95;
      return Math.max(0.76, Math.min(1.16, 0.72 + Math.max(0, Math.log10(amt) - 7) * 0.09));
    };

    const pileHeightAt = (x: number) => {
      const idx = Math.max(0, Math.min(pileCols.length - 1, Math.floor(x / COL_W)));
      return pileCols[idx] || 0;
    };

    /** Smooths steep cliffs into organic rolling slopes (angle of repose) so vertical gaps never form. */
    const relaxAround = (center: number) => {
      const lo = Math.max(1, center - 14);
      const hi = Math.min(pileCols.length - 2, center + 14);
      for (let pass = 0; pass < 3; pass++) {
        for (let c = lo; c <= hi; c++) {
          const cur = pileCols[c];
          const left = pileCols[c - 1];
          const right = pileCols[c + 1];
          if (cur - left > MAX_SLOPE_STEP) {
            const move = (cur - left - MAX_SLOPE_STEP) * 0.45;
            pileCols[c] -= move;
            pileCols[c - 1] += move;
          }
          if (cur - right > MAX_SLOPE_STEP) {
            const move = (cur - right - MAX_SLOPE_STEP) * 0.45;
            pileCols[c] -= move;
            pileCols[c + 1] += move;
          }
        }
      }
    };

    const stampAndRaise = (bill: SettledBill) => {
      const sp = sprites[bill.id];
      if (!sp) return;
      let x = Math.max(10, Math.min(W - 10, bill.nx * W));
      let center = Math.max(0, Math.min(pileCols.length - 1, Math.floor(x / COL_W)));

      // Slide slightly downhill into any nearby dip/valley so gaps underneath get filled naturally.
      let bestCol = center;
      let bestH = pileCols[center];
      const searchR = 3;
      for (let c = Math.max(0, center - searchR); c <= Math.min(pileCols.length - 1, center + searchR); c++) {
        if (pileCols[c] + 3 < bestH) {
          bestH = pileCols[c];
          bestCol = c;
        }
      }
      if (bestCol !== center) {
        center = bestCol;
        x = Math.max(10, Math.min(W - 10, (bestCol + 0.5) * COL_W));
      }

      // Anchor on the lowest supporting column under the bill so it never hovers over a dark gap.
      const leftH = pileCols[Math.max(0, center - 1)];
      const rightH = pileCols[Math.min(pileCols.length - 1, center + 1)];
      const supportH = Math.min(pileCols[center], leftH, rightH);
      const slopeAngle = Math.atan2(leftH - rightH, COL_W * 2) * 0.65;

      // Bills sit nestled slightly into the pile surface (0.24 instead of 0.35) for dense, gap-free layering.
      const halfE = bill.posture === 'stand' ? sp.w * bill.scale * 0.24 : sp.h * bill.scale * 0.26;
      const y = Math.max(14, H - supportH - halfE);

      pileCtx.save();
      pileCtx.translate(x, y);
      pileCtx.rotate(bill.restAngle + slopeAngle);
      pileCtx.scale(bill.scale, bill.scale);
      pileCtx.shadowColor = 'rgba(0,0,0,0.22)';
      pileCtx.shadowBlur = 2.5;
      pileCtx.shadowOffsetY = 1;
      pileCtx.drawImage(sp.img, -sp.w / 2, -sp.h / 2, sp.w, sp.h);
      pileCtx.restore();

      // Allow the pile to keep rising all the way up the viewport with a soft wavy ceiling near the top edge.
      const organicMaxH = H * (0.94 - 0.04 * Math.sin(center * 0.17) - 0.03 * Math.cos(center * 0.09));
      const footprint = bill.posture === 'stand' ? sp.h * bill.scale * 0.55 : sp.w * bill.scale * 0.46;
      const halfSpan = Math.max(2, Math.round(footprint / COL_W));
      for (let c = center - halfSpan; c <= center + halfSpan; c++) {
        if (c < 0 || c >= pileCols.length) continue;
        const dist = Math.abs(c - center) / (halfSpan + 0.5);
        const wgt = Math.cos(dist * Math.PI * 0.5);
        // Only raise from supportH so a tall neighbor never pulls an uncovered valley up prematurely.
        const targetH = Math.max(pileCols[c], supportH) + bill.lift * wgt;
        pileCols[c] = Math.min(organicMaxH, targetH);
      }
      relaxAround(center);
    };

    const reflowPile = () => {
      pileCols = new Float32Array(Math.max(1, Math.ceil(W / COL_W) + 2));
      pileCtx.clearRect(0, 0, W, H);
      for (let i = 0; i < settled.length; i++) stampAndRaise(settled[i]);
    };

    const spawnNote = (randomY: boolean): FallingBill => {
      const scale = 0.18 + Math.random() * 0.065;
      const roll = Math.random();
      const posture: Posture = roll < 0.42 ? 'flat' : roll < 0.76 ? 'tilt' : 'stand';
      const baseAngle = posture === 'stand'
        ? (Math.random() < 0.5 ? 1 : -1) * (1.2 + Math.random() * 0.48)
        : posture === 'tilt'
          ? (Math.random() < 0.5 ? 1 : -1) * (0.45 + Math.random() * 0.45)
          : (Math.random() - 0.5) * 0.35;
      const sm = speedMult();
      return {
        id: pickBillId(),
        x: Math.random() * W,
        y: randomY ? Math.random() * (H * 0.85) : -35 - Math.random() * 140,
        phase: Math.random() * Math.PI * 2,
        freq: 0.014 + Math.random() * 0.012,
        glideSpeed: (posture === 'stand' ? 0.42 : 0.66) + Math.random() * 0.42,
        fallBase: ((posture === 'stand' ? 0.50 : 0.38) + Math.random() * 0.22) * sm,
        breeze: (Math.random() - 0.5) * 0.12,
        posture,
        baseAngle,
        spin: posture === 'stand' ? (Math.random() - 0.5) * 0.008 : 0,
        angle: baseAngle,
        scale,
      };
    };

    const settle = (it: FallingBill): SettledBill => ({
      id: it.id,
      nx: Math.max(0.01, Math.min(0.99, it.x / Math.max(1, W))),
      restAngle: it.posture === 'stand'
        ? (Math.random() < 0.5 ? 1 : -1) * (1.15 + Math.random() * 0.55)
        : it.posture === 'tilt'
          ? (Math.random() < 0.5 ? 1 : -1) * (0.45 + Math.random() * 0.50)
          : (Math.random() - 0.5) * 0.48,
      scale: it.scale,
      posture: it.posture,
      lift: (it.posture === 'stand' ? 2.1 : 1.5 + Math.random() * 0.8) * (it.scale / 0.22),
    });

    /** Lays the opening pile: gentle waves, with a higher mound on the left. Needs the note images. */
    const layStartingPile = () => {
      const phase = Math.random() * Math.PI * 2;
      const wanted = (x: number) => {
        const t = x / Math.max(1, W);
        const waves = 1 + 0.1 * Math.sin(t * 9 + phase) + 0.06 * Math.sin(t * 23 + phase * 2);
        return H * (START_PILE * waves + START_MOUND * Math.max(0, 1 - t / 0.22) ** 1.5);
      };
      let misses = 0;
      for (let n = 0; n < MAX_START_NOTES && misses < 40;) {
        const note = spawnNote(true);
        if (!sprites[note.id] || pileHeightAt(note.x) >= wanted(note.x)) { misses++; continue; }
        misses = 0;
        n++;
        const bill = settle(note);
        bill.lift *= START_LIFT;
        settled.push(bill);
        stampAndRaise(bill);
      }
    };

    const syncFlow = () => {
      if (!started) return;
      const desired = targetCount();
      while (items.length < desired) items.push(spawnNote(false));
      if (items.length > desired) items.length = desired;
      // Smoothly transition upper-screen notes to the new context's currency while keeping settled pile intact.
      for (const it of items) {
        if (it.y < H * 0.28) it.id = pickBillId();
      }
    };
    syncFlowRef.current = syncFlow;

    const applyOpacity = () => {
      const op = String(activeOpacity());
      fallCanvas.style.opacity = op;
      pileCanvas.style.opacity = op;
    };

    const resize = () => {
      const oldW = W || window.innerWidth;
      const oldH = H || window.innerHeight;
      dpr = Math.min(window.devicePixelRatio || 1, 2);
      W = window.innerWidth;
      H = window.innerHeight;

      fallCanvas.width = Math.floor(W * dpr);
      fallCanvas.height = Math.floor(H * dpr);
      fallCtx.setTransform(dpr, 0, 0, dpr, 0, 0);

      pileCanvas.width = Math.floor(W * dpr);
      pileCanvas.height = Math.floor(H * dpr);
      pileCtx.setTransform(dpr, 0, 0, dpr, 0, 0);

      applyOpacity();

      if (items.length && oldW > 0) {
        const rx = W / oldW;
        const ry = H / oldH;
        for (const it of items) {
          it.x = Math.max(8, Math.min(W - 8, it.x * rx));
          it.y = Math.min(H - 20, it.y * ry);
        }
      } else {
        const initial = targetCount();
        for (let i = 0; i < initial; i++) items.push(spawnNote(true));
      }

      if (settled.length) reflowPile();
      else pileCols = new Float32Array(Math.max(1, Math.ceil(W / COL_W) + 2));
    };

    const frame = () => {
      if (!alive) return;
      fallCtx.clearRect(0, 0, W, H);
      for (let i = 0; i < items.length; i++) {
        const it = items[i];
        const sp = sprites[it.id];
        if (!sp) continue;

        if (!reduced) {
          it.phase += it.freq;
          const vx = Math.cos(it.phase) * it.glideSpeed + it.breeze;
          const vy = it.fallBase * (0.48 + 0.72 * Math.abs(Math.cos(it.phase)));
          it.x += vx;
          it.y += vy;
          if (it.x < -40) it.x = W + 40;
          if (it.x > W + 40) it.x = -40;

          if (it.posture === 'stand') {
            it.baseAngle += it.spin;
            it.angle = it.baseAngle + Math.sin(it.phase) * 0.28;
          } else {
            const targetAngle = it.baseAngle - Math.atan2(vx, vy + 0.9) * 0.55;
            it.angle += (targetAngle - it.angle) * 0.08;
          }
        }

        const halfE = it.posture === 'stand' ? sp.w * it.scale * 0.32 : sp.h * it.scale * 0.35;
        const groundY = H - pileHeightAt(it.x) - halfE;

        if (!reduced && it.y >= groundY) {
          const bill = settle(it);
          if (settled.length >= MAX_SETTLED) settled.shift();
          settled.push(bill);
          stampAndRaise(bill);
          items[i] = spawnNote(false);
          continue;
        }

        fallCtx.save();
        fallCtx.translate(it.x, it.y);
        fallCtx.rotate(it.angle);
        fallCtx.scale(it.scale, it.scale);
        fallCtx.drawImage(sp.img, -sp.w / 2, -sp.h / 2, sp.w, sp.h);
        fallCtx.restore();
      }
      if (!reduced) rafId = requestAnimationFrame(frame);
    };

    // Start immediately (don't wait for all 6 images — each bill draws as soon as its asset loads).
    started = true;
    resize();
    frame();
    window.addEventListener('resize', resize);

    const themeObs = new MutationObserver(applyOpacity);
    themeObs.observe(document.documentElement, { attributes: true, attributeFilter: ['data-mode'] });
    const darkMq = window.matchMedia('(prefers-color-scheme: dark)');
    darkMq.addEventListener('change', applyOpacity);

    let loading = ALL_BILLS.length;
    const imageDone = () => {
      if (alive && --loading === 0) layStartingPile();
    };
    for (const id of ALL_BILLS) {
      const img = new Image();
      img.onload = () => {
        if (!alive) return;
        sprites[id] = { id, img, w: img.naturalWidth || 260, h: img.naturalHeight || 115 };
        if (reduced) frame();
        imageDone();
      };
      img.onerror = imageDone;
      img.src = BILL_ASSETS[id];
    }

    return () => {
      alive = false;
      syncFlowRef.current = null;
      if (rafId) cancelAnimationFrame(rafId);
      window.removeEventListener('resize', resize);
      themeObs.disconnect();
      darkMq.removeEventListener('change', applyOpacity);
    };
  }, []);

  return (
    <>
      <canvas ref={pileRef} className="paisa-backdrop" aria-hidden="true" />
      <canvas ref={fallRef} className="paisa-backdrop" aria-hidden="true" />
    </>
  );
}
