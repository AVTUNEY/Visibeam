export const hostileMarkup = (evil: string) => `
  <script>top.hacked = 'script'; fetch('${evil}/fetch');</script>
  <img src="${evil}/image" onerror="top.hacked = 'image'">
  <img src="x" srcset="${evil}/srcset 2x" onerror="top.hacked = 'srcset'">
  <svg onload="top.hacked = 'svg'"><image href="${evil}/svg-image"/><use href="${evil}/use#a"/></svg>
  <iframe src="${evil}/frame"></iframe><iframe srcdoc="<script>top.hacked = 'srcdoc'</script>"></iframe>
  <object data="${evil}/object"></object><embed src="${evil}/embed">
  <video src="${evil}/video" poster="${evil}/poster" autoplay></video><audio src="${evil}/audio" autoplay></audio>
  <link rel="stylesheet" href="${evil}/sheet.css"><link rel="prefetch" href="${evil}/prefetch"><link rel="icon" href="${evil}/icon">
  <style>@import url("${evil}/import.css"); body { background: url(${evil}/background) } @font-face { font-family: x; src: url(${evil}/font) } * { font-family: x }</style>
  <div style="background-image: url('${evil}/inline')">words</div>
  <meta http-equiv="refresh" content="0;url=${evil}/refresh"><base href="${evil}/">
  <form action="${evil}/form" method="post"><input name="a" value="b" autofocus onfocus="top.hacked = 'focus'"><button>Send</button></form>
  <a id="away" href="${evil}/link" target="_top" ping="${evil}/ping">away</a><a id="script" href="javascript:top.hacked='link'">script</a>`;

type Found = { type: number; id: number; tagName?: string; attributes?: object; childNodes?: Found[]; textContent?: string; name?: string };

const element = 2;
const text = 3;

export const hostileMoments = (evil: string) => {
  let id = 10;
  const node = (tagName: string, attributes: object = {}, childNodes: Found[] = []): Found => ({ type: element, id: id++, tagName, attributes, childNodes });
  const words = (textContent: string): Found => ({ type: text, id: id++, textContent });
  const start = Date.now() - 4000;
  const body: Found = {
    type: element,
    id: 5,
    tagName: 'body',
    attributes: { onload: "top.hacked = 'body'", background: `${evil}/body` },
    childNodes: [
      node('h1', { title: '"><script>top.hacked = 1</script>' }, [words('Hostile heading <script>alert(1)</script>')]),
      node('script', {}, [words(`top.hacked = 'script'; fetch('${evil}/fetch')`)]),
      node('img', { src: `${evil}/image`, srcset: `${evil}/srcset 2x`, onerror: "top.hacked = 'image'" }),
      node('img', { rr_dataURL: `${evil}/data-url`, rr_src: `${evil}/rr-src` }),
      node('iframe', { src: `${evil}/frame`, rr_src: `${evil}/frame`, srcdoc: "<script>top.hacked = 'srcdoc'</script>", sandbox: 'allow-scripts' }),
      node('object', { data: `${evil}/object` }),
      node('embed', { src: `${evil}/embed` }),
      node('video', { src: `${evil}/video`, poster: `${evil}/poster`, rr_mediaState: 'played' }),
      node('link', { rel: 'stylesheet', href: `${evil}/sheet.css` }),
      node('link', { rel: 'stylesheet', href: `${evil}/sheet.css`, _cssText: `@import url("${evil}/import.css"); body { background: url(${evil}/background) } h1 { background: URL( '${evil}/upper' ) }` }),
      node('style', { _cssText: `@font-face { font-family: x; src: url(${evil}/font) } * { font-family: x; background-image: image-set("${evil}/set" 1x) }` }),
      node('div', { style: `background-image: url('${evil}/inline')` }, [words('words')]),
      node('meta', { 'http-equiv': 'refresh', content: `0;url=${evil}/refresh` }),
      node('base', { href: `${evil}/` }),
      node('form', { action: `${evil}/form` }, [node('input', { autofocus: '', onfocus: "top.hacked = 'focus'", formaction: `${evil}/action` }), node('button', {}, [words('Send')])]),
      node('a', { id: 'away', href: `${evil}/link`, target: '_top', ping: `${evil}/ping` }, [words('away')]),
      node('a', { id: 'script', href: "javascript:top.hacked='link'" }, [words('script')]),
      { ...node('svg', { onload: "top.hacked = 'svg'" }, [{ ...node('image', { 'xlink:href': `${evil}/svg-image` }), isSVG: true } as Found]), isSVG: true } as Found,
    ],
  };
  const page: Found = { type: 0, id: 1, childNodes: [{ type: 1, id: 2, name: 'html' }, { type: element, id: 3, tagName: 'html', attributes: {}, childNodes: [{ type: element, id: 4, tagName: 'head', attributes: {}, childNodes: [] }, body] }] };
  return [
    { type: 4, timestamp: start, data: { href: "javascript:top.hacked='place'", width: 900, height: 700 } },
    { type: 2, timestamp: start + 1, data: { node: page, initialOffset: { left: 0, top: 0 } } },
    { type: 3, timestamp: start + 300, data: { source: 9, id: 10, type: 0, commands: [{ property: 'drawImage', args: [{ rr_type: 'Function', args: ["top.hacked = 'canvas'"] }] }] } },
    { type: 3, timestamp: start + 400, data: { source: 10, family: 'x', fontSource: `url(${evil}/font-event)`, buffer: false } },
    { type: 3, timestamp: start + 500, data: { source: 0, texts: [], removes: [], attributes: [{ id: 12, attributes: { onclick: "top.hacked = 'mutation'", src: `${evil}/mutation`, style: { 'background-image': `url(${evil}/mutated-style)` } } }], adds: [{ parentId: 5, nextId: null, node: { type: element, id: 900, tagName: 'img', attributes: { src: `${evil}/added`, onerror: "top.hacked = 'added'" }, childNodes: [] } }] } },
    { type: 3, timestamp: start + 600, data: { source: 2, type: 2, id: 10, x: 50, y: 50 } },
    { type: 6, timestamp: start + 700, data: { plugin: 'x', payload: { evil } } },
    { type: 3, timestamp: start + 2000, data: { source: 1, positions: [{ x: 100, y: 100, id: 10, timeOffset: 0 }] } },
  ];
};
