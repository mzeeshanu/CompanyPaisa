import { useEffect, useMemo, useRef, useState, type MouseEvent, type PointerEvent } from 'react';
import type { CompanyBubble } from '../api/types';
import { money, pct, trendClass } from '../lib/format';
import { companyPath, navigate } from '../lib/router';

export interface PlacedBubble {
  c: CompanyBubble;
  r: number;
  x: number;
  y: number;
}

interface Props {
  nodes: PlacedBubble[];
  width: number;
  height: number;
  region: boolean;
  highlight: { selected: string | null; hovered: string | null };
  /** True when a new search just arrived (triggers crisp 60fps pop-in animation). */
  animatePop: boolean;
  onOpened: (ticker: string) => void;
}

type TrendKey = 'up' | 'flat' | 'down';

const SPRITE_SIZE = 128;
const CELL = 28;
const POP_MS = 480;

function readToken(name: string, fallback: string): string {
  return getComputedStyle(document.documentElement).getPropertyValue(name).trim() || fallback;
}

function buildSprites(): Record<TrendKey, HTMLCanvasElement> {
  const base = readToken('--bub-base', 'rgba(255,255,255,0.12)');
  const edge = readToken('--bub-edge', 'rgba(255,255,255,0.45)');
  const hi = readToken('--bub-hi', 'rgba(255,255,255,0.9)');
  const hi2 = readToken('--bub-hi2', 'rgba(255,255,255,0.22)');
  const palettes: Record<TrendKey, { tint: string; soft: string }> = {
    up: { tint: readToken('--tu', 'rgba(61,220,151,0.62)'), soft: readToken('--tus', 'rgba(61,220,151,0.24)') },
    flat: { tint: readToken('--tf', 'rgba(245,185,78,0.62)'), soft: readToken('--tfs', 'rgba(245,185,78,0.24)') },
    down: { tint: readToken('--td', 'rgba(255,107,129,0.60)'), soft: readToken('--tds', 'rgba(255,107,129,0.24)') },
  };

  const out = {} as Record<TrendKey, HTMLCanvasElement>;
  for (const key of ['up', 'flat', 'down'] as TrendKey[]) {
    const off = document.createElement('canvas');
    off.width = SPRITE_SIZE;
    off.height = SPRITE_SIZE;
    const c = off.getContext('2d');
    if (c) {
      const cx = SPRITE_SIZE / 2;
      const r = SPRITE_SIZE / 2 - 3;

      c.beginPath();
      c.arc(cx, cx, r, 0, Math.PI * 2);
      c.fillStyle = base;
      c.fill();

      const gTint = c.createRadialGradient(cx + r * 0.32, cx + r * 0.56, r * 0.04, cx + r * 0.18, cx + r * 0.34, r * 1.15);
      gTint.addColorStop(0, palettes[key].tint);
      gTint.addColorStop(0.65, palettes[key].soft);
      gTint.addColorStop(1, 'rgba(0,0,0,0)');
      c.beginPath();
      c.arc(cx, cx, r, 0, Math.PI * 2);
      c.fillStyle = gTint;
      c.fill();

      const gHi = c.createRadialGradient(cx - r * 0.34, cx - r * 0.42, 1, cx - r * 0.34, cx - r * 0.42, r * 0.52);
      gHi.addColorStop(0, hi);
      gHi.addColorStop(0.38, hi2);
      gHi.addColorStop(1, 'rgba(255,255,255,0)');
      c.beginPath();
      c.arc(cx, cx, r, 0, Math.PI * 2);
      c.fillStyle = gHi;
      c.fill();

      c.beginPath();
      c.arc(cx, cx, r, 0, Math.PI * 2);
      c.strokeStyle = edge;
      c.lineWidth = 2;
      c.stroke();
    }
    out[key] = off;
  }
  return out;
}

/**
 * 60fps Canvas2D renderer for CompanyPaisa's exact `packWide` liquid-glass bubble mosaic.
 * Uses 3 pre-rendered glass sprites and an O(1) spatial grid for hover/click so 4,000+ bubbles never freeze.
 */
export function BubbleCanvas({ nodes, width, height, region, highlight, animatePop, onOpened }: Props) {
  const canvasRef = useRef<HTMLCanvasElement>(null);
  const spritesRef = useRef<Record<TrendKey, HTMLCanvasElement> | null>(null);
  const localHoverRef = useRef<PlacedBubble | null>(null);
  const [tip, setTip] = useState<{ company: CompanyBubble; x: number; y: number } | null>(null);
  const [cursorPointer, setCursorPointer] = useState(false);

  // Build O(1) spatial lookup grid whenever packed nodes change.
  const grid = useMemo(() => {
    const map = new Map<number, PlacedBubble[]>();
    for (let i = 0; i < nodes.length; i++) {
      const n = nodes[i];
      const x0 = Math.floor((n.x - n.r) / CELL);
      const x1 = Math.floor((n.x + n.r) / CELL);
      const y0 = Math.floor((n.y - n.r) / CELL);
      const y1 = Math.floor((n.y + n.r) / CELL);
      for (let gx = x0; gx <= x1; gx++) {
        for (let gy = y0; gy <= y1; gy++) {
          const k = (gx << 16) ^ gy;
          let arr = map.get(k);
          if (!arr) { arr = []; map.set(k, arr); }
          arr.push(n);
        }
      }
    }
    return map;
  }, [nodes]);

  const drawRef = useRef<((now?: number) => void) | null>(null);
  const popStartRef = useRef(0);
  const popActiveRef = useRef(false);

  // Rebuild glass sprites when theme switches (light/dark/auto).
  useEffect(() => {
    const rebuild = () => {
      spritesRef.current = buildSprites();
      drawRef.current?.();
    };
    rebuild();
    const obs = new MutationObserver(rebuild);
    obs.observe(document.documentElement, { attributes: true, attributeFilter: ['data-mode'] });
    const mq = window.matchMedia('(prefers-color-scheme: dark)');
    mq.addEventListener('change', rebuild);
    return () => {
      obs.disconnect();
      mq.removeEventListener('change', rebuild);
    };
  }, []);

  // Main render & optional pop-in animation loop.
  useEffect(() => {
    const canvas = canvasRef.current;
    if (!canvas || width <= 0 || height <= 0) return;
    const ctx = canvas.getContext('2d');
    if (!ctx) return;

    const dpr = Math.min(window.devicePixelRatio || 1, 2);
    canvas.width = Math.floor(width * dpr);
    canvas.height = Math.floor(height * dpr);
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);

    const reduced = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    const popSpread = Math.min(480, 160 + nodes.length * 0.25);
    if (animatePop && !reduced && nodes.length > 0) {
      popStartRef.current = performance.now();
      popActiveRef.current = true;
    } else {
      popActiveRef.current = false;
    }

    let rafId = 0;

    const render = (now = performance.now()) => {
      rafId = 0;
      if (!spritesRef.current) spritesRef.current = buildSprites();
      const sprites = spritesRef.current;
      const ink = readToken('--ink', '#E8ECF8');
      const accent = readToken('--accent', '#8E95FF');
      const edge = readToken('--bub-edge', 'rgba(255,255,255,0.6)');

      ctx.clearRect(0, 0, width, height);

      const elapsed = popActiveRef.current ? now - popStartRef.current : Infinity;
      const totalAnim = popSpread + POP_MS;
      const animating = popActiveRef.current && elapsed < totalAnim;
      const nLen = Math.max(1, nodes.length - 1);

      const activeHoverTicker = localHoverRef.current?.c.ticker ?? highlight.hovered;
      let focusedNode: PlacedBubble | null = null;

      for (let i = 0; i < nodes.length; i++) {
        const n = nodes[i];
        let scale = 1;
        let alpha = 1;
        if (animating) {
          const delay = (i / nLen) * popSpread;
          const t = Math.max(0, Math.min(1, (elapsed - delay) / POP_MS));
          if (t <= 0) continue;
          // Smooth overshoot ease-out
          const inv = 1 - t;
          scale = 1 - inv * inv * inv + Math.sin(t * Math.PI) * 0.08 * (1 - t);
          alpha = Math.min(1, t * 1.8);
        }

        if (n.c.ticker === activeHoverTicker || n.c.ticker === highlight.selected) {
          focusedNode = n;
        }

        const r = n.r * scale;
        const sp = sprites[trendClass(n.c.trend) as TrendKey];
        if (alpha < 1) ctx.globalAlpha = alpha;
        ctx.drawImage(sp, n.x - r, n.y - r, r * 2, r * 2);
        if (alpha < 1) ctx.globalAlpha = 1;

        if (r >= 12) {
          ctx.fillStyle = ink;
          ctx.font = `700 ${Math.max(8, Math.min(16, Math.round(r * 0.38)))}px "JetBrains Mono", ui-monospace, Consolas, monospace`;
          ctx.textAlign = 'center';
          ctx.textBaseline = 'middle';
          ctx.fillText(n.c.ticker, n.x, n.y + 0.5);
        }
      }

      // Draw hovered / selected highlight on top (subtle scale + crisp accent ring)
      if (focusedNode) {
        const n = focusedNode;
        const r = n.r * 1.1;
        const sp = sprites[trendClass(n.c.trend) as TrendKey];
        ctx.save();
        ctx.drawImage(sp, n.x - r, n.y - r, r * 2, r * 2);
        ctx.beginPath();
        ctx.arc(n.x, n.y, r + 2, 0, Math.PI * 2);
        ctx.strokeStyle = edge;
        ctx.lineWidth = 2;
        ctx.stroke();
        ctx.beginPath();
        ctx.arc(n.x, n.y, r + 5, 0, Math.PI * 2);
        ctx.strokeStyle = accent;
        ctx.lineWidth = 2;
        ctx.stroke();
        if (r >= 12) {
          ctx.fillStyle = ink;
          ctx.font = `700 ${Math.max(8, Math.min(16, Math.round(r * 0.38)))}px "JetBrains Mono", ui-monospace, Consolas, monospace`;
          ctx.textAlign = 'center';
          ctx.textBaseline = 'middle';
          ctx.fillText(n.c.ticker, n.x, n.y + 0.5);
        }
        ctx.restore();
      }

      if (animating) {
        rafId = requestAnimationFrame(render);
      } else {
        popActiveRef.current = false;
      }
    };

    drawRef.current = render;
    render();
    return () => {
      if (rafId) cancelAnimationFrame(rafId);
      drawRef.current = null;
    };
  }, [nodes, width, height, highlight.hovered, highlight.selected, animatePop]);

  useEffect(() => {
    const clear = () => setTip(null);
    window.addEventListener('scroll', clear, { passive: true });
    return () => window.removeEventListener('scroll', clear);
  }, []);

  const hitTest = (clientX: number, clientY: number): PlacedBubble | null => {
    const canvas = canvasRef.current;
    if (!canvas) return null;
    const rect = canvas.getBoundingClientRect();
    const mx = clientX - rect.left;
    const my = clientY - rect.top;
    const gx = Math.floor(mx / CELL);
    const gy = Math.floor(my / CELL);
    const bucket = grid.get((gx << 16) ^ gy);
    if (!bucket) return null;
    let best: PlacedBubble | null = null;
    let bestD2 = Infinity;
    for (let i = 0; i < bucket.length; i++) {
      const n = bucket[i];
      const dx = mx - n.x;
      const dy = my - n.y;
      const d2 = dx * dx + dy * dy;
      const hitR = Math.max(n.r, 6);
      if (d2 <= hitR * hitR && d2 < bestD2) {
        best = n;
        bestD2 = d2;
      }
    }
    return best;
  };

  const onPointerMove = (e: PointerEvent<HTMLCanvasElement>) => {
    const hit = hitTest(e.clientX, e.clientY);
    if (hit !== localHoverRef.current) {
      localHoverRef.current = hit;
      setCursorPointer(hit !== null);
      drawRef.current?.();
    }
    if (hit) {
      setTip({
        company: hit.c,
        x: Math.min(window.innerWidth - 260, Math.max(8, e.clientX - 110)),
        y: Math.max(8, e.clientY - 62),
      });
    } else if (tip) {
      setTip(null);
    }
  };

  const onPointerLeave = () => {
    if (localHoverRef.current) {
      localHoverRef.current = null;
      setCursorPointer(false);
      drawRef.current?.();
    }
    setTip(null);
  };

  const onClick = (e: MouseEvent<HTMLCanvasElement>) => {
    const hit = hitTest(e.clientX, e.clientY);
    if (!hit) return;
    const to = companyPath(hit.c.ticker);
    setTip(null);
    onOpened(hit.c.ticker);
    if (e.metaKey || e.ctrlKey || e.shiftKey) {
      window.open(to, '_blank', 'noopener');
    } else {
      navigate(to);
    }
  };

  return (
    <>
      <canvas
        ref={canvasRef}
        className="bubble-canvas"
        style={{ width, height, cursor: cursorPointer ? 'pointer' : 'default' }}
        aria-label={`${nodes.length.toLocaleString()} public companies sized by annual revenue`}
        onPointerMove={onPointerMove}
        onPointerLeave={onPointerLeave}
        onClick={onClick}
      />
      {tip && (
        <div className="tip pane" style={{ left: tip.x, top: tip.y }}>
          <b>{tip.company.name}</b>
          <span>
            {money(tip.company.ttmRevenue || null, tip.company.currency)} revenue · {pct(tip.company.revenueGrowthYoY)}
            {region ? ` · ${tip.company.city}` : ` · ${tip.company.distanceMiles.toFixed(1)} mi`}
          </span>
        </div>
      )}
    </>
  );
}
