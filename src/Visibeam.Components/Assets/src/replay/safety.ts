import type { Moment } from './types';

const snapshotMoment = 2;
const changeMoment = 3;
const placeMoment = 4;
const mutation = 0;
const styleRule = 8;
const styleDeclaration = 13;
const adoptedStyle = 15;
const keptMoments = [0, 1, snapshotMoment, changeMoment, placeMoment];
const keptChanges = [mutation, 1, 2, 3, 4, 5, 6, styleRule, styleDeclaration, adoptedStyle];
const longestRecording = 24 * 60 * 60 * 1000;
const largestSide = 10_000;
const usualSide = 800;

const forbiddenTags = new Set('script noscript object embed applet meta base iframe frame frameset portal link template'.split(' '));
const addressAttributes = /^(on|src|href|action|formaction|ping|background|poster|data$|cite|longdesc|codebase|classid|archive|manifest|usemap|http-equiv|content$|srcdoc|sandbox|allow|nonce|integrity|is$|rr_src|rr_dataurl|rr_captured|rr_media.*|autofocus|autoplay|target|download|rel$|name$)/i;
const isAddress = (name: string) => addressAttributes.test(name.split(':').pop() ?? '');
const safeName = /^[a-z_][\w:.-]*$/i;
const viewportUnits = /(-?\d*\.?\d+)(?:[sdl]?vh|vmin|vmax)\b/gi;

const styleText = (text: string, viewport: number | undefined) => {
  const still = text
    .replace(/@import[^;]*;?/gi, '')
    .replace(/url\(\s*(?!['"]?\s*(?:data:|#))(?:"[^"]*"|'[^']*'|[^)]*)\s*\)/gi, 'none')
    .replace(/(?:image-set|cross-fade|src)\(/gi, 'none(');
  return viewport ? still.replace(viewportUnits, (_, size) => `${(Number(size) * viewport) / 100}px`) : still;
};

const isSafeImage = (tag: string, name: string, value: unknown) =>
  tag === 'img' && name.toLowerCase() === 'src' && typeof value === 'string' && /^data:image\/(png|jpeg|gif|webp);/i.test(value);

const isOwnReference = (tag: string, name: string, value: unknown) => /^(xlink:)?href$/i.test(name) && tag !== 'a' && typeof value === 'string' && value.startsWith('#');

const attributes = (all: unknown, tag: string, viewport: number | undefined) => {
  const kept: Record<string, unknown> = {};
  for (const [name, value] of Object.entries((all ?? {}) as Record<string, unknown>)) {
    if (!safeName.test(name) || name === '__proto__') {
      continue;
    }
    if (name === 'style' && value && typeof value === 'object') {
      kept.style = Object.fromEntries(
        Object.entries(value).map(([rule, set]) => [rule, typeof set === 'string' ? styleText(set, viewport) : Array.isArray(set) ? set.map(part => styleText(String(part), viewport)) : set]),
      );
    } else if (value === null || ['string', 'number', 'boolean'].includes(typeof value)) {
      const isStyle = name === 'style' || name === '_cssText';
      if (isStyle || isSafeImage(tag, name, value) || isOwnReference(tag, name, value) || !isAddress(name)) {
        kept[name] = isStyle && typeof value === 'string' ? styleText(value, viewport) : value;
      }
    }
  }
  return kept;
};

const node = (found: any, parent: string, viewport: number | undefined): any => {
  const tag = typeof found?.tagName === 'string' ? found.tagName.toLowerCase() : '';
  if (!found || typeof found !== 'object' || (found.type === 2 && !safeName.test(tag))) {
    return { type: 3, id: Number(found?.id) || -1, textContent: '' };
  }
  const isStyleLink = tag === 'link' && typeof found.attributes?._cssText === 'string';
  const isForbidden = forbiddenTags.has(tag) && !isStyleLink;
  return {
    type: found.type,
    id: found.id,
    rootId: found.rootId,
    isSVG: found.isSVG,
    isShadow: found.isShadow,
    isShadowHost: found.isShadowHost,
    isStyle: found.isStyle,
    compatMode: found.compatMode,
    ...(found.type === 1 ? { name: 'html', publicId: '', systemId: '' } : {}),
    ...(found.type === 2
      ? {
          tagName: isForbidden ? 'div' : found.tagName,
          attributes: { ...attributes(found.attributes, tag, viewport), ...(isForbidden && tag !== 'iframe' ? { hidden: '' } : {}) },
        }
      : {}),
    ...(found.type > 2 ? { textContent: parent === 'style' ? styleText(String(found.textContent ?? ''), viewport) : String(found.textContent ?? '') } : {}),
    ...(Array.isArray(found.childNodes) ? { childNodes: isForbidden ? [] : found.childNodes.map((child: any) => node(child, tag, viewport)) } : {}),
  };
};

const change = (data: any, viewport: number | undefined): any => {
  switch (data.source) {
    case mutation:
      return {
        source: mutation,
        removes: data.removes ?? [],
        texts: (data.texts ?? []).map((text: any) => ({ id: text.id, value: text.value === null ? null : styleText(String(text.value), undefined) })),
        attributes: (data.attributes ?? []).map((item: any) => ({ id: item.id, attributes: attributes(item.attributes, '', viewport) })),
        adds: (data.adds ?? []).filter((item: any) => item?.node?.type !== 0).map((item: any) => ({ parentId: item.parentId, nextId: item.nextId, previousId: item.previousId, node: node(item.node, '', viewport) })),
      };
    case styleRule:
      return {
        ...data,
        adds: data.adds?.map((rule: any) => ({ ...rule, rule: styleText(String(rule.rule), viewport) })),
        replace: data.replace === undefined ? undefined : styleText(String(data.replace), viewport),
        replaceSync: data.replaceSync === undefined ? undefined : styleText(String(data.replaceSync), viewport),
      };
    case styleDeclaration:
      return { ...data, set: data.set && { ...data.set, value: data.set.value === null ? null : styleText(String(data.set.value), viewport) } };
    case adoptedStyle:
      return {
        ...data,
        styles: data.styles?.map((sheet: any) => ({ ...sheet, rules: sheet.rules?.map((rule: any) => ({ ...rule, rule: styleText(String(rule.rule), viewport) })) })),
      };
    default:
      return data;
  }
};

const side = (value: unknown) => (typeof value === 'number' && value > 0 ? Math.min(value, largestSide) : usualSide);

export const makeSafe = (moments: Moment[], keepsViewport = false): Moment[] => {
  const known = moments.filter(
    moment => moment && keptMoments.includes(moment.type) && Number.isFinite(moment.timestamp) && (moment.type !== changeMoment || keptChanges.includes(moment.data?.source)),
  );
  const first = known[0]?.timestamp ?? 0;
  const place = known.find(moment => moment.type === placeMoment);
  const viewport = keepsViewport && place ? side(place.data?.height) : undefined;
  return known
    .filter(moment => moment.timestamp >= first && moment.timestamp - first < longestRecording)
    .map(({ type, timestamp, data }) => {
      switch (type) {
        case snapshotMoment:
          return { type, timestamp, data: { node: node(data?.node, '', viewport), initialOffset: { left: Number(data?.initialOffset?.left) || 0, top: Number(data?.initialOffset?.top) || 0 } } };
        case placeMoment:
          return { type, timestamp, data: { href: 'about:blank', width: side(data?.width), height: side(data?.height) } };
        case changeMoment:
          return { type, timestamp, data: change(data, viewport) };
        default:
          return { type, timestamp, data: {} };
      }
    });
};
