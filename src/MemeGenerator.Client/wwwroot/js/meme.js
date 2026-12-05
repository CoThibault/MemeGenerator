/* Browser-only image rendering. Generated images never leave this device. */
window.meme = (() => {
    let state, image, imageUrl, revision = 0, drag;
    const clamp = (value, min, max) => Math.max(min, Math.min(max, value));
    const safeRead = key => { try { return localStorage.getItem(key); } catch { return null; } };
    function preference(key, value) {
        try { localStorage.setItem(key, value); } catch { /* Private browsing may disable storage. */ }
        if (key === 'theme') document.documentElement.dataset.theme = value;
        if (key === 'language') document.documentElement.lang = value;
    }
    function initialize() {
        const language = safeRead('language') || (navigator.language.startsWith('fr') ? 'fr' : 'en');
        const theme = safeRead('theme') || (matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light');
        preference('language', language); preference('theme', theme);
        const context = document.createElement('canvas').getContext('2d');
        const sample = 'MWI0123456789';
        context.font = '40px monospace'; const mono = context.measureText(sample).width;
        context.font = '40px serif'; const serif = context.measureText(sample).width;
        context.font = '40px Impact, monospace'; const impactMono = context.measureText(sample).width;
        context.font = '40px Impact, serif'; const impactSerif = context.measureText(sample).width;
        return [language, theme, String(impactMono !== mono || impactSerif !== serif)];
    }
    function wrap(context, text, width) {
        const result = [];
        for (const paragraph of text.split('\n')) {
            if (!paragraph) { result.push(''); continue; }
            let line = '';
            for (const word of paragraph.trim().split(/\s+/u)) {
                const candidate = line ? `${line} ${word}` : word;
                if (context.measureText(candidate).width <= width) { line = candidate; continue; }
                if (line) { result.push(line); line = ''; }
                for (const character of Array.from(word)) {
                    if (line && context.measureText(line + character).width > width) { result.push(line); line = ''; }
                    line += character;
                }
            }
            result.push(line);
        }
        return result;
    }
    function draw() {
        const canvas = document.getElementById('stageCanvas');
        if (!canvas || !image || !state) return;
        const ctx = canvas.getContext('2d');
        ctx.clearRect(0, 0, canvas.width, canvas.height);
        ctx.drawImage(image, 0, 0, canvas.width, canvas.height);
        state.zones.forEach((zone, index) => {
            const x = zone.x * canvas.width, y = zone.y * canvas.height;
            const width = zone.width * canvas.width, height = zone.height * canvas.height;
            ctx.save();
            if (state.editing) {
                ctx.fillStyle = index === state.selected ? '#c6f56b50' : '#ffffff30';
                ctx.fillRect(x, y, width, height);
                ctx.lineWidth = 2; ctx.strokeStyle = index === state.selected ? '#a3e635' : '#fff';
                ctx.strokeRect(x, y, width, height);
                ctx.fillStyle = '#162019'; ctx.fillRect(x, y, Math.min(width, 26), 24);
                ctx.fillStyle = '#fff'; ctx.font = 'bold 14px sans-serif'; ctx.textAlign = 'center';
                ctx.fillText(String(index + 1), x + 13, y + 17);
                ctx.fillStyle = '#a3e635'; ctx.fillRect(x + width - 10, y + height - 10, 10, 10);
            } else if (zone.text?.trim()) {
                const text = zone.text.toUpperCase();
                let size = Math.min(54, height * 0.8), lines;
                const padding = Math.min(4, width / 10, height / 10);
                do {
                    ctx.font = `900 ${size}px Impact, "Arial Narrow", sans-serif`;
                    lines = wrap(ctx, text, Math.max(1, width - 2 * padding));
                    if (lines.length * size * 1.12 <= height - padding * 2) break;
                    size -= 0.5;
                } while (size > 1);
                ctx.beginPath(); ctx.rect(x, y, width, height); ctx.clip();
                ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; ctx.lineJoin = 'round';
                ctx.strokeStyle = '#000'; ctx.fillStyle = '#fff'; ctx.lineWidth = Math.max(0.8, size / 13);
                const top = y + (height - lines.length * size * 1.12) / 2 + size * 0.56;
                lines.forEach((line, lineIndex) => {
                    const baseline = top + lineIndex * size * 1.12;
                    ctx.strokeText(line, x + width / 2, baseline); ctx.fillText(line, x + width / 2, baseline);
                });
            }
            ctx.restore();
        });
    }
    function bind(canvas) {
        const point = event => { const r = canvas.getBoundingClientRect(); return { x: (event.clientX - r.left) / r.width, y: (event.clientY - r.top) / r.height }; };
        canvas.onpointerdown = event => {
            if (!state.editing) return;
            const p = point(event);
            const index = state.zones.findLastIndex(z => p.x >= z.x && p.x <= z.x + z.width && p.y >= z.y && p.y <= z.y + z.height);
            if (index < 0) return;
            const zone = state.zones[index];
            drag = { index, start: p, zone: { ...zone }, resize: p.x > zone.x + zone.width - 0.04 && p.y > zone.y + zone.height - 0.04 };
            state.selected = index; canvas.setPointerCapture(event.pointerId); draw();
        };
        canvas.onpointermove = event => {
            if (!drag) return;
            const p = point(event), zone = state.zones[drag.index], original = drag.zone;
            if (drag.resize) { zone.width = clamp(original.width + p.x - drag.start.x, 0.02, 1 - zone.x); zone.height = clamp(original.height + p.y - drag.start.y, 0.02, 1 - zone.y); }
            else { zone.x = clamp(original.x + p.x - drag.start.x, 0, 1 - zone.width); zone.y = clamp(original.y + p.y - drag.start.y, 0, 1 - zone.height); }
            draw();
        };
        canvas.onpointerup = async () => {
            if (!drag) return;
            const index = drag.index, zone = state.zones[index]; drag = null;
            await state.callback.invokeMethodAsync('SetZone', index, zone.x, zone.y, zone.width, zone.height);
        };
        canvas.onpointercancel = () => { if (drag) { state.zones[drag.index] = drag.zone; drag = null; draw(); } };
    }
    async function render(url, zones, editing, selected, callback) {
        const current = ++revision;
        if (url !== imageUrl) {
            const loaded = new Image();
            loaded.src = url;
            await loaded.decode();
            if (current !== revision) return;
            image = loaded; imageUrl = url;
        }
        const canvas = document.getElementById('stageCanvas');
        if (!canvas) return;
        const scale = Math.min(1, 500 / Math.max(image.naturalWidth, image.naturalHeight));
        canvas.width = Math.max(1, Math.round(image.naturalWidth * scale));
        canvas.height = Math.max(1, Math.round(image.naturalHeight * scale));
        state = { zones, editing, selected, callback }; bind(canvas); draw();
    }
    async function copy() {
        if (!navigator.clipboard?.write || !window.ClipboardItem) return false;
        try {
            const png = new Promise(resolve => document.getElementById('stageCanvas').toBlob(resolve, 'image/png'));
            await navigator.clipboard.write([new ClipboardItem({ 'image/png': png })]);
            return true;
        } catch { return false; }
    }
    async function download() {
        const blob = await new Promise(resolve => document.getElementById('stageCanvas').toBlob(resolve, 'image/png'));
        const url = URL.createObjectURL(blob), link = document.createElement('a');
        link.href = url; link.download = 'meme.png'; link.click(); setTimeout(() => URL.revokeObjectURL(url), 1000);
        return true;
    }
    async function normalizeUpload(bytes) {
        if (!bytes.length || bytes.length > 10 * 1024 * 1024) return {error:'image_size'};
        const view = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength);
        const tag = offset => String.fromCharCode(...bytes.slice(offset, offset + 4));
        let mime;
        if (bytes[0] === 137 && tag(1) === 'PNG\r') {
            mime = 'image/png';
            for (let offset = 8; offset + 12 <= bytes.length;) {
                const length = view.getUint32(offset);
                if (length > bytes.length - offset - 12) return {error:'image_format'};
                if (tag(offset + 4) === 'acTL') return {error:'image_animated'};
                offset += length + 12;
            }
        } else if (bytes[0] === 255 && bytes[1] === 216 && bytes[2] === 255) mime = 'image/jpeg';
        else if (tag(0) === 'RIFF' && tag(8) === 'WEBP') {
            mime = 'image/webp';
            for (let offset = 12; offset + 8 <= bytes.length;) {
                const length = view.getUint32(offset + 4, true);
                if (length > bytes.length - offset - 8) return {error:'image_format'};
                if (tag(offset) === 'ANIM' || (tag(offset) === 'VP8X' && (bytes[offset + 8] & 2))) return {error:'image_animated'};
                offset += 8 + length + (length % 2);
            }
        } else return {error:'image_format'};
        const url = URL.createObjectURL(new Blob([bytes], {type:mime}));
        try {
            const input = new Image(); input.src = url; await input.decode();
            if (input.naturalWidth * input.naturalHeight > 20_000_000) return {error:'image_size'};
            const scale = Math.min(1, 500 / Math.max(input.naturalWidth, input.naturalHeight));
            const canvas = document.createElement('canvas');
            canvas.width = Math.max(1, Math.round(input.naturalWidth * scale));
            canvas.height = Math.max(1, Math.round(input.naturalHeight * scale));
            const context = canvas.getContext('2d');
            context.imageSmoothingQuality = 'high';
            context.drawImage(input, 0, 0, canvas.width, canvas.height);
            return {dataUrl:canvas.toDataURL('image/png')};
        } catch { return {error:'image_format'}; }
        finally { URL.revokeObjectURL(url); }
    }
    return { initialize, preference, render, copy, download, normalizeUpload };
})();
