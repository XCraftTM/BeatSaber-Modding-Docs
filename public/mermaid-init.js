const MERMAID_CDN = 'https://cdn.jsdelivr.net/npm/mermaid@11/dist/mermaid.esm.min.mjs';

async function renderMermaidBlocks() {
  const codeBlocks = document.querySelectorAll('pre[data-language="mermaid"]');
  if (codeBlocks.length === 0) return;

  const containers = [];
  codeBlocks.forEach((pre, idx) => {
    const lines = Array.from(pre.querySelectorAll('.ec-line')).map((el) => el.textContent ?? '');
    const source = (lines.length > 0 ? lines.join('\n') : (pre.textContent ?? '')).trim();
    if (!source) return;

    const host = pre.closest('.expressive-code') ?? pre;
    const figure = pre.closest('figure') ?? pre;
    const wrapper = document.createElement('div');
    wrapper.className = 'mermaid-diagram not-content';
    wrapper.dataset.mermaidSource = source;
    wrapper.dataset.mermaidIndex = String(idx);

    host.after(wrapper);
    figure.remove();

    // Expressive Code injects its stylesheet (<link>) and copy-button script (<script>)
    // inside the FIRST .expressive-code block on a page. Keep them intact in the DOM!
    if (host.querySelector('link, script')) {
      host.style.display = 'none';
    } else {
      host.remove();
    }
    containers.push(wrapper);
  });

  if (containers.length === 0) return;

  try {
    const { default: mermaid } = await import(MERMAID_CDN);

    const drawAll = async () => {
      const isDark = document.documentElement.dataset.theme !== 'light';
      mermaid.initialize({
        startOnLoad: false,
        securityLevel: 'loose',
        theme: isDark ? 'dark' : 'default',
      });

      for (const el of containers) {
        const source = el.dataset.mermaidSource ?? '';
        const id = `bs-mermaid-${el.dataset.mermaidIndex}-${Date.now()}`;
        try {
          const { svg } = await mermaid.render(id, source);
          el.innerHTML = svg;
        } catch (err) {
          el.textContent = source;
          console.error('[Mermaid] Render failed:', err);
        }
      }
    };

    await drawAll();

    const observer = new MutationObserver((mutations) => {
      if (mutations.some((m) => m.attributeName === 'data-theme')) {
        void drawAll();
      }
    });
    observer.observe(document.documentElement, { attributes: true, attributeFilter: ['data-theme'] });
  } catch (err) {
    console.warn('[Mermaid] Failed to load Mermaid ESM:', err);
    containers.forEach((el) => {
      const pre = document.createElement('pre');
      pre.textContent = el.dataset.mermaidSource ?? '';
      el.replaceChildren(pre);
    });
  }
}

if (document.readyState === 'loading') {
  document.addEventListener('DOMContentLoaded', () => void renderMermaidBlocks());
} else {
  void renderMermaidBlocks();
}
