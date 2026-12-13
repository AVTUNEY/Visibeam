import { frames } from './left-out';
import type { Attributes, Moment, Node as Recorded } from './types';

const elementNode = 2;
const snapshotMoment = 2;
const changeMoment = 3;
const placeMoment = 4;
const keptMoments = [0, 1, snapshotMoment, changeMoment, placeMoment];
const mutation = 0;
const input = 5;
const keptChanges = [mutation, 1, 2, 3, 4, input, 6, 8, 13, 15];
const filler = '••••••';

const shapes = new Set(
  (
    'class id style type dir lang width height colspan rowspan cols rows size align valign open hidden disabled multiple media role popover span ' +
    '_csstext viewbox d fill fill-rule fill-opacity clip-rule clip-path stroke stroke-width stroke-linecap stroke-linejoin stroke-dasharray stroke-opacity points ' +
    'x y cx cy r rx ry x1 y1 x2 y2 dx dy transform preserveaspectratio opacity offset stop-color gradientunits gradienttransform text-anchor xmlns version'
  ).split(' '),
);
const words = new Set('placeholder title alt label aria-label'.split(' '));
const states = /^(|true|false|open|closed|on|off|dark|light|active|inactive|visible|hidden|horizontal|vertical|top|bottom|left|right|small|medium|large)$/;
const choices = /check|select|value|press/;
const address = /url\((?!['"]?(data:image|#))[^)]*\)/gi;
const picture = /url\((?!['"]?#)[^)]*\)/gi;
const boxes = 'img video audio canvas picture'.split(' ');
const buttons = /^(submit|button|reset)$/;

export const hide = (text: string) => text.replace(/\S/g, '*');
export const fill = (text: string) => (text ? filler : '');

const isKept = (name: string, value: unknown, tag: string, all: Attributes, isStrict: boolean) => {
  const lower = name.toLowerCase();
  if (shapes.has(lower) || lower.startsWith('rr_scroll') || lower.startsWith('rr_open')) {
    return true;
  }
  if (lower === 'href' || lower === 'xlink:href') {
    return String(value).startsWith('#') && tag !== 'a';
  }
  if (/^(aria|data)-/.test(lower) && !choices.test(lower) && states.test(String(value))) {
    return true;
  }
  return !isStrict && (words.has(lower) || (lower === 'value' && tag === 'input' && buttons.test(String(all.type))));
};

const withoutAddresses = (style: unknown, left: RegExp): unknown => {
  if (typeof style === 'string') {
    return style.replace(left, 'none');
  }
  return style && typeof style === 'object' && !Array.isArray(style)
    ? Object.fromEntries(Object.entries(style).map(([name, value]) => [name, Array.isArray(value) ? value.map(item => withoutAddresses(item, left)) : withoutAddresses(value, left)]))
    : style;
};

export const createCleaner = (isStrict: boolean, leftOut: string, elementOf: (id: number) => Node | null) => {
  const boxOf = (id: number, tag: string): Attributes => {
    const element = elementOf(id) as Element | null;
    if (!element?.getBoundingClientRect || (tag === 'input' && getComputedStyle(element).getPropertyValue('field-sizing') === 'content')) {
      return {};
    }
    const { width, height } = element.getBoundingClientRect();
    return width && height ? { rr_width: `${Math.round(width)}px`, rr_height: `${Math.round(height)}px` } : {};
  };

  const attributesOf = (all: Attributes, tag: string): Attributes => {
    const kept: Attributes = {};
    for (const [name, value] of Object.entries(all)) {
      if (value === null || isKept(name, value, tag, all, isStrict)) {
        kept[name] = name === 'style' ? withoutAddresses(value, isStrict ? picture : address) : value;
      }
    }
    if ((tag === 'input' || tag === 'textarea' || tag === 'select') && all.value && !kept.value) {
      kept.value = filler;
    }
    return kept;
  };

  const clean = (node: Recorded, parent: string) => {
    const tag = node.tagName?.toLowerCase() ?? '';
    if (node.type === elementNode) {
      const all = node.attributes ?? {};
      if (all.rr_width !== undefined) {
        node.attributes = { 'data-left-out': '', ...(tag === 'input' || frames.includes(tag) ? boxOf(node.id, tag) : {}) };
        node.childNodes = [];
        return;
      }
      node.attributes = { ...attributesOf(all, tag), ...(boxes.includes(tag) ? boxOf(node.id, tag) : {}) };
      if (tag === 'textarea') {
        node.childNodes = [];
      }
    } else if (node.textContent && parent !== 'style') {
      node.textContent = isStrict || parent === 'option' ? hide(node.textContent) : node.textContent;
    }
    node.childNodes?.forEach(child => clean(child, tag));
  };

  const tagOf = (id: number) => (elementOf(id) as Element | null)?.tagName?.toLowerCase() ?? '';

  const isLeftOut = (id: number) => {
    let node = elementOf(id);
    while (node) {
      const element = node.nodeType === Node.ELEMENT_NODE ? (node as Element) : node.parentElement;
      if (element?.closest(leftOut)) {
        return true;
      }
      node = (node.getRootNode() as ShadowRoot).host ?? null;
    }
    return false;
  };

  const cleanMutation = (data: any) => {
    data.adds = data.adds.filter((change: any) => !isLeftOut(change.parentId));
    data.texts = data.texts.filter((change: any) => !isLeftOut(change.id));
    data.attributes = data.attributes.filter((change: any) => !isLeftOut(change.id));
    for (const { parentId, node } of data.adds) {
      clean(node, tagOf(parentId));
    }
    for (const change of data.texts) {
      const parent = elementOf(change.id)?.parentElement?.tagName.toLowerCase();
      if (change.value && parent !== 'style' && (isStrict || parent === 'option' || parent === 'textarea')) {
        change.value = hide(change.value);
      }
    }
    for (const change of data.attributes) {
      change.attributes = attributesOf(change.attributes, tagOf(change.id));
    }
  };

  return (moment: Moment): Moment | undefined => {
    const { type, data } = moment;
    if (!keptMoments.includes(type) || (type === changeMoment && !keptChanges.includes(data.source))) {
      return undefined;
    }
    if (type === placeMoment) {
      data.href = data.href.split(/[?#]/)[0];
    } else if (type === snapshotMoment) {
      clean(data.node, '');
    } else if (type === changeMoment && data.source === mutation) {
      cleanMutation(data);
    } else if (type === changeMoment && data.source === input) {
      if (isLeftOut(data.id)) {
        return undefined;
      }
      data.text = fill(data.text);
      data.isChecked = false;
    }
    return moment;
  };
};
